using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Sale.Commands
{
    public class CreateSalaCommand : IRequest<int>
    {
        public string Naziv { get; set; } = string.Empty;
        public int BrojRedova { get; set; }
        public int BrojSedistaPoRedu { get; set; }
    }

    public class CreateSalaCommandValidator : AbstractValidator<CreateSalaCommand>
    {
        public CreateSalaCommandValidator()
        {
            RuleFor(x => x.Naziv)
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 50)
                .WithMessage("Naziv sale mora imati izmedju 1 i 50 znakova.");
            RuleFor(x => x.BrojRedova)
                .InclusiveBetween(1, 30)
                .WithMessage("Broj redova mora biti izmedju 1 i 30.");
            RuleFor(x => x.BrojSedistaPoRedu)
                .InclusiveBetween(1, 50)
                .WithMessage("Broj sedista po redu mora biti izmedju 1 i 50.");
        }
    }

    public class CreateSalaCommandHandler : IRequestHandler<CreateSalaCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IValidator<CreateSalaCommand> validator;

        public CreateSalaCommandHandler(BioskopContext context, IValidator<CreateSalaCommand> validator)
        {
            this.context = context;
            this.validator = validator;
        }

        public async Task<int> Handle(CreateSalaCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var naziv = request.Naziv.Trim();

            var postoji = await context.Sale.AnyAsync(s => s.Naziv == naziv, cancellationToken);
            if (postoji)
            {
                throw new ConflictException($"Sala '{naziv}' vec postoji.");
            }

            var sala = new Sala { Naziv = naziv };
            for (var red = 1; red <= request.BrojRedova; red++)
            {
                for (var broj = 1; broj <= request.BrojSedistaPoRedu; broj++)
                {
                    sala.Sedista.Add(new Sediste { Red = red, Broj = broj });
                }
            }

            context.Sale.Add(sala);
            await context.SaveChangesAsync(cancellationToken);

            return sala.Id;
        }
    }
}
