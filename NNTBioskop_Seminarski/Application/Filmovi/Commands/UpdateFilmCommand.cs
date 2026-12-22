using Application.Exceptions;
using FluentValidation;
using Application.Common;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Application.Filmovi.Commands
{
    public class UpdateFilmCommand : IRequest
    {
        public int Id { get; set; }
        public string Naziv { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public int TrajanjeMin { get; set; }
        public int GodinaIzdanja { get; set; }
        public int StarosnaGranica { get; set; }
        public bool NaRepertoaru { get; set; }
        public List<int> ZanrIds { get; set; } = [];
    }

    public class UpdateFilmCommandValidator : AbstractValidator<UpdateFilmCommand>
    {
        public UpdateFilmCommandValidator()
        {
            RuleFor(x => x.Naziv).DNazivFilma();
            RuleFor(x => x.Opis).DOpis();
            RuleFor(x => x.TrajanjeMin).DTrajanje();
            RuleFor(x => x.GodinaIzdanja).DGodina();
            RuleFor(x => x.StarosnaGranica).DStarosnaGranica();
            RuleFor(x => x.ZanrIds).BarJedanZanr();
        }
    }

    public class UpdateFilmCommandHandler : IRequestHandler<UpdateFilmCommand>
    {
        private readonly BioskopContext context;
        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;
        private readonly IValidator<UpdateFilmCommand> validator;

        public UpdateFilmCommandHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions, IValidator<UpdateFilmCommand> validator)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
            this.validator = validator;
        }

        public async Task Handle(UpdateFilmCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var film = await context.Filmovi
                .Include(f => f.Zanrovi)
                .SingleOrDefaultAsync(f => f.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException("Film", request.Id);

            var zanrovi = await context.Zanrovi
                .Where(z => request.ZanrIds.Contains(z.Id))
                .ToListAsync(cancellationToken);

            var nepostojeci = request.ZanrIds.Except(zanrovi.Select(z => z.Id)).ToList();
            if (nepostojeci.Count > 0)
            {
                throw new NotFoundException("Zanr", nepostojeci[0]);
            }

            film.Naziv = request.Naziv.Trim();
            film.Opis = request.Opis;
            film.TrajanjeMin = request.TrajanjeMin;
            film.GodinaIzdanja = request.GodinaIzdanja;
            film.StarosnaGranica = request.StarosnaGranica;
            film.NaRepertoaru = request.NaRepertoaru;
            film.DatumIzmene = DateTime.Now;

            film.Zanrovi.RemoveAll(z => !request.ZanrIds.Contains(z.Id));
            foreach (var zanr in zanrovi.Where(z => film.Zanrovi.All(fz => fz.Id != z.Id)))
            {
                film.Zanrovi.Add(zanr);
            }

            await context.SaveChangesAsync(cancellationToken);

            if (cacheOptions.Mode == CacheMode.MemoryInvalidate)
            {
                cache.Remove(CacheKeys.Repertoar);
            }
            else if (cacheOptions.Mode == CacheMode.Hybrid)
            {
                await hybridCache.RemoveAsync(CacheKeys.Repertoar, cancellationToken);
            }
        }
    }
}
