using Application.Exceptions;
using Domain;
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
    public class DodajUloguCommand : IRequest
    {
        public int FilmId { get; set; }
        public int GlumacId { get; set; }
        public string NazivLika { get; set; } = string.Empty;
        public bool GlavnaUloga { get; set; }
    }

    public class DodajUloguCommandValidator : AbstractValidator<DodajUloguCommand>
    {
        public DodajUloguCommandValidator()
        {
            RuleFor(x => x.GlumacId).GreaterThan(0).WithMessage("GlumacId mora biti pozitivan broj.");
            RuleFor(x => x.NazivLika)
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 100)
                .WithMessage("Naziv lika mora imati izmedju 1 i 100 znakova.");
        }
    }

    public class DodajUloguCommandHandler : IRequestHandler<DodajUloguCommand>
    {
        private readonly BioskopContext context;
        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;
        private readonly IValidator<DodajUloguCommand> validator;

        public DodajUloguCommandHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions, IValidator<DodajUloguCommand> validator)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
            this.validator = validator;
        }

        public async Task Handle(DodajUloguCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            if (!await context.Filmovi.AnyAsync(f => f.Id == request.FilmId, cancellationToken))
            {
                throw new NotFoundException("Film", request.FilmId);
            }

            if (!await context.Glumci.AnyAsync(g => g.Id == request.GlumacId, cancellationToken))
            {
                throw new NotFoundException("Glumac", request.GlumacId);
            }

            var postoji = await context.Uloge
                .AnyAsync(u => u.FilmId == request.FilmId && u.GlumacId == request.GlumacId, cancellationToken);
            if (postoji)
            {
                throw new ConflictException("Glumac vec ima ulogu u ovom filmu.");
            }

            context.Uloge.Add(new Uloga
            {
                FilmId = request.FilmId,
                GlumacId = request.GlumacId,
                NazivLika = request.NazivLika.Trim(),
                GlavnaUloga = request.GlavnaUloga
            });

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
