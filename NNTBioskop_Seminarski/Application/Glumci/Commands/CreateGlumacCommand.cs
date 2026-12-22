using Domain;
using FluentValidation;
using Infrastructure;
using MediatR;

namespace Application.Glumci.Commands
{
    public class CreateGlumacCommand : IRequest<int>
    {
        public string Ime { get; set; } = string.Empty;
        public string Prezime { get; set; } = string.Empty;
    }

    public class CreateGlumacCommandValidator : AbstractValidator<CreateGlumacCommand>
    {
        public CreateGlumacCommandValidator()
        {
            RuleFor(x => x.Ime)
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 50)
                .WithMessage("Ime mora imati izmedju 1 i 50 znakova.");
            RuleFor(x => x.Prezime)
                .Must(n => n is not null && n.Trim().Length is >= 1 and <= 50)
                .WithMessage("Prezime mora imati izmedju 1 i 50 znakova.");
        }
    }

    public class CreateGlumacCommandHandler : IRequestHandler<CreateGlumacCommand, int>
    {
        private readonly BioskopContext context;
        private readonly IValidator<CreateGlumacCommand> validator;

        public CreateGlumacCommandHandler(BioskopContext context, IValidator<CreateGlumacCommand> validator)
        {
            this.context = context;
            this.validator = validator;
        }

        public async Task<int> Handle(CreateGlumacCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var glumac = new Glumac
            {
                Ime = request.Ime.Trim(),
                Prezime = request.Prezime.Trim()
            };

            context.Glumci.Add(glumac);
            await context.SaveChangesAsync(cancellationToken);

            return glumac.Id;
        }
    }
}
