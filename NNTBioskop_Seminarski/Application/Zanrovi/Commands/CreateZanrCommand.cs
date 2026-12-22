using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Zanrovi.Commands
{
    public class CreateZanrCommand : IRequest<int>
    {
        public string Naziv { get; set; } = string.Empty;
    }

    public class CreateZanrCommandValidator : AbstractValidator<CreateZanrCommand>
    {
        public CreateZanrCommandValidator()
        {
            RuleFor(x => x.Naziv)
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 50)
                .WithMessage("Naziv zanra mora imati izmedju 1 i 50 znakova.");
        }
    }

    public class CreateZanrCommandHandler : IRequestHandler<CreateZanrCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IValidator<CreateZanrCommand> validator;

        public CreateZanrCommandHandler(BioskopContext context, IValidator<CreateZanrCommand> validator)
        {
            this.context = context;
            this.validator = validator;
        }

        public async Task<int> Handle(CreateZanrCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var naziv = request.Naziv.Trim();

            var postoji = await context.Zanrovi.AnyAsync(z => z.Naziv == naziv, cancellationToken);
            if (postoji)
            {
                throw new ConflictException($"Zanr '{naziv}' vec postoji.");
            }

            var zanr = new Zanr { Naziv = naziv };
            context.Zanrovi.Add(zanr);
            await context.SaveChangesAsync(cancellationToken);

            return zanr.Id;
        }
    }
}
