using Application.Common;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Application.Filmovi.Queries
{
    public class GetRepertoarQuery : IRequest<List<FilmRepertoarDto>>
    {
    }

    public class GetRepertoarQueryHandler : IRequestHandler<GetRepertoarQuery, List<FilmRepertoarDto>>
    {
        private readonly BioskopContext context;

        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;

        public GetRepertoarQueryHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
        }

        public async Task<List<FilmRepertoarDto>> Handle(GetRepertoarQuery request, CancellationToken cancellationToken)
        {
            if (cacheOptions.Mode is CacheMode.Memory or CacheMode.MemoryInvalidate)
            {
                return (await cache.GetOrCreateAsync(CacheKeys.Repertoar, entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60);
                    return UcitajIzBaze(cancellationToken);
                }))!;
            }

            if (cacheOptions.Mode == CacheMode.Hybrid)
            {
                return await hybridCache.GetOrCreateAsync(
                    CacheKeys.Repertoar,
                    async ct => await UcitajIzBaze(ct),
                    new HybridCacheEntryOptions { Expiration = TimeSpan.FromSeconds(60) },
                    cancellationToken: cancellationToken);
            }

            return await UcitajIzBaze(cancellationToken);
        }

        private async Task<List<FilmRepertoarDto>> UcitajIzBaze(CancellationToken cancellationToken)
        {
            var od = DateTime.Now;
            var kraj = od.AddDays(7);

            RepertoarDbHitCounter.Increment();

            return await context.Filmovi
                .AsNoTracking()
                .Where(f => f.NaRepertoaru)
                .OrderBy(f => f.Naziv)
                .Select(f => new FilmRepertoarDto(
                    f.Id,
                    f.Naziv,
                    f.Opis,
                    f.TrajanjeMin,
                    f.GodinaIzdanja,
                    f.StarosnaGranica,
                    f.Zanrovi.Select(z => z.Naziv).OrderBy(n => n).ToList(),
                    f.Uloge.Where(u => u.GlavnaUloga)
                        .Select(u => u.Glumac.Ime + " " + u.Glumac.Prezime)
                        .ToList(),
                    f.Projekcije
                        .Where(p => p.Pocetak >= od && p.Pocetak < kraj)
                        .OrderBy(p => p.Pocetak)
                        .Select(p => new ProjekcijaDto(p.Id, p.Sala.Naziv, p.Pocetak, p.CenaKarte))
                        .ToList()))
                .ToListAsync(cancellationToken);
        }
    }
}
