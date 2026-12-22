using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Application.Karte.Commands
{
    public class KupiKartuCommand : IRequest<int>
    {
        public int ProjekcijaId { get; set; }
        public int SedisteId { get; set; }
        public string KorisnikId { get; set; } = string.Empty;
    }

    public class KupiKartuCommandValidator : AbstractValidator<KupiKartuCommand>
    {
        public KupiKartuCommandValidator()
        {
            RuleFor(x => x.ProjekcijaId).GreaterThan(0).WithMessage("ProjekcijaId mora biti pozitivan broj.");
            RuleFor(x => x.SedisteId).GreaterThan(0).WithMessage("SedisteId mora biti pozitivan broj.");
            RuleFor(x => x.KorisnikId).NotEmpty().WithMessage("Korisnik nije poznat.");
        }
    }

    public class KupiKartuCommandHandler : IRequestHandler<KupiKartuCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IValidator<KupiKartuCommand> validator;

        public KupiKartuCommandHandler(BioskopContext context, IValidator<KupiKartuCommand> validator)
        {
            this.context = context;
            this.validator = validator;
        }

        public async Task<int> Handle(KupiKartuCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var projekcija = await context.Projekcije
                .AsNoTracking()
                .Where(p => p.Id == request.ProjekcijaId)
                .Select(p => new { p.SalaId, p.Pocetak, p.CenaKarte })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Projekcija", request.ProjekcijaId);

            if (projekcija.Pocetak <= DateTime.Now)
            {
                throw new ConflictException("Projekcija je vec pocela, karte se vise ne prodaju.");
            }

            var sedisteUSali = await context.Sedista
                .AnyAsync(s => s.Id == request.SedisteId && s.SalaId == projekcija.SalaId, cancellationToken);
            if (!sedisteUSali)
            {
                throw new NotFoundException("Sediste u sali projekcije", request.SedisteId);
            }

            var zauzeto = await context.Karte
                .AnyAsync(k => k.ProjekcijaId == request.ProjekcijaId && k.SedisteId == request.SedisteId, cancellationToken);
            if (zauzeto)
            {
                throw new ConflictException("Sediste je vec zauzeto za ovu projekciju.");
            }

            var karta = new Karta
            {
                ProjekcijaId = request.ProjekcijaId,
                SedisteId = request.SedisteId,
                KorisnikId = request.KorisnikId,
                Cena = projekcija.CenaKarte,
                DatumKupovine = DateTime.Now
            };
            context.Karte.Add(karta);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException("Sediste je vec zauzeto za ovu projekciju.");
            }

            return karta.Id;
        }
    }
}
