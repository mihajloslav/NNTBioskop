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

namespace Application.Projekcije.Commands
{
    public class CreateProjekcijaCommand : IRequest<int>
    {
        public int FilmId { get; set; }
        public int SalaId { get; set; }
        public DateTime Pocetak { get; set; }
        public decimal CenaKarte { get; set; }
    }

    public class CreateProjekcijaCommandValidator : AbstractValidator<CreateProjekcijaCommand>
    {
        public CreateProjekcijaCommandValidator()
        {
            RuleFor(x => x.FilmId).GreaterThan(0).WithMessage("FilmId mora biti pozitivan broj.");
            RuleFor(x => x.SalaId).GreaterThan(0).WithMessage("SalaId mora biti pozitivan broj.");
            RuleFor(x => x.Pocetak)
                .Must(p => p > DateTime.Now)
                .WithMessage("Pocetak projekcije mora biti u buducnosti.");
            RuleFor(x => x.CenaKarte)
                .GreaterThan(0).WithMessage("Cena karte mora biti veca od 0.")
                .LessThanOrEqualTo(100000).WithMessage("Cena karte ne sme biti veca od 100000.");
        }
    }

    public class CreateProjekcijaCommandHandler : IRequestHandler<CreateProjekcijaCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IMemoryCache cache;
        private readonly HybridCache hybridCache;
        private readonly CacheOptions cacheOptions;
        private readonly IValidator<CreateProjekcijaCommand> validator;

        public CreateProjekcijaCommandHandler(BioskopContext context, IMemoryCache cache, HybridCache hybridCache, IOptions<CacheOptions> cacheOptions, IValidator<CreateProjekcijaCommand> validator)
        {
            this.context = context;
            this.cache = cache;
            this.hybridCache = hybridCache;
            this.cacheOptions = cacheOptions.Value;
            this.validator = validator;
        }

        public async Task<int> Handle(CreateProjekcijaCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var film = await context.Filmovi
                .AsNoTracking()
                .Where(f => f.Id == request.FilmId)
                .Select(f => new { f.TrajanjeMin })
                .FirstOrDefaultAsync(cancellationToken);
            if (film is null)
            {
                throw new NotFoundException("Film", request.FilmId);
            }

            if (!await context.Sale.AnyAsync(s => s.Id == request.SalaId, cancellationToken))
            {
                throw new NotFoundException("Sala", request.SalaId);
            }

            var pocetak = request.Pocetak;
            var kraj = pocetak.AddMinutes(film.TrajanjeMin);

            var preklapanje = await context.Projekcije.AnyAsync(p =>
                p.SalaId == request.SalaId
                && p.Pocetak < kraj
                && p.Pocetak.AddMinutes(p.Film.TrajanjeMin) > pocetak,
                cancellationToken);
            if (preklapanje)
            {
                throw new ConflictException("U ovoj sali vec postoji projekcija koja se preklapa sa izabranim terminom.");
            }

            var projekcija = new Projekcija
            {
                FilmId = request.FilmId,
                SalaId = request.SalaId,
                Pocetak = pocetak,
                CenaKarte = request.CenaKarte
            };
            context.Projekcije.Add(projekcija);
            await context.SaveChangesAsync(cancellationToken);

            if (cacheOptions.Mode == CacheMode.MemoryInvalidate)
            {
                cache.Remove(CacheKeys.Repertoar);
            }
            else if (cacheOptions.Mode == CacheMode.Hybrid)
            {
                await hybridCache.RemoveAsync(CacheKeys.Repertoar, cancellationToken);
            }

            return projekcija.Id;
        }
    }
}
