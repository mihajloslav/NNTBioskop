using Application.Exceptions;
using Application.Common;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Application.Filmovi.Commands
{
    public class DeleteFilmCommand : IRequest
    {
        public int Id { get; set; }
    }

    public class DeleteFilmCommandHandler : IRequestHandler<DeleteFilmCommand>
    {
        private readonly BioskopContext context;
        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;

        public DeleteFilmCommandHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
        }

        public async Task Handle(DeleteFilmCommand request, CancellationToken cancellationToken)
        {
            var film = await context.Filmovi
                .SingleOrDefaultAsync(f => f.Id == request.Id, cancellationToken)
                ?? throw new NotFoundException("Film", request.Id);

            var imaProjekcije = await context.Projekcije
                .AnyAsync(p => p.FilmId == request.Id, cancellationToken);
            if (imaProjekcije)
            {
                throw new ConflictException("Film ima projekcije i ne moze se obrisati.");
            }

            context.Filmovi.Remove(film);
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
