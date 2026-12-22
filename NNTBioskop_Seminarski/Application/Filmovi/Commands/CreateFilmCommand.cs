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
    public class CreateFilmCommand : IRequest<int>
    {
        public string Naziv { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public int TrajanjeMin { get; set; }
        public int GodinaIzdanja { get; set; }
        public int StarosnaGranica { get; set; }
        public bool NaRepertoaru { get; set; }
        public List<int> ZanrIds { get; set; } = [];
    }

    public class CreateFilmCommandValidator : AbstractValidator<CreateFilmCommand>
    {
        public CreateFilmCommandValidator()
        {
            RuleFor(x => x.Naziv).DNazivFilma();
            RuleFor(x => x.Opis).DOpis();
            RuleFor(x => x.TrajanjeMin).DTrajanje();
            RuleFor(x => x.GodinaIzdanja).DGodina();
            RuleFor(x => x.StarosnaGranica).DStarosnaGranica();
            RuleFor(x => x.ZanrIds).BarJedanZanr();
        }
    }

    public class CreateFilmCommandHandler : IRequestHandler<CreateFilmCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;
        private readonly IValidator<CreateFilmCommand> validator;

        public CreateFilmCommandHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions, IValidator<CreateFilmCommand> validator)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
            this.validator = validator;
        }

        public async Task<int> Handle(CreateFilmCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var zanrovi = await context.Zanrovi
                .Where(z => request.ZanrIds.Contains(z.Id))
                .ToListAsync(cancellationToken);

            var nepostojeci = request.ZanrIds.Except(zanrovi.Select(z => z.Id)).ToList();
            if (nepostojeci.Count > 0)
            {
                throw new NotFoundException("Zanr", nepostojeci[0]);
            }

            var film = new Film
            {
                Naziv = request.Naziv.Trim(),
                Opis = request.Opis,
                TrajanjeMin = request.TrajanjeMin,
                GodinaIzdanja = request.GodinaIzdanja,
                StarosnaGranica = request.StarosnaGranica,
                NaRepertoaru = request.NaRepertoaru,
                DatumIzmene = DateTime.Now,
                Zanrovi = zanrovi
            };

            context.Filmovi.Add(film);
            await context.SaveChangesAsync(cancellationToken);

            if (cacheOptions.Mode == CacheMode.MemoryInvalidate)
            {
                cache.Remove(CacheKeys.Repertoar);
            }
            else if (cacheOptions.Mode == CacheMode.Hybrid)
            {
                await hybridCache.RemoveAsync(CacheKeys.Repertoar, cancellationToken);
            }

            return film.Id;
        }
    }
}
