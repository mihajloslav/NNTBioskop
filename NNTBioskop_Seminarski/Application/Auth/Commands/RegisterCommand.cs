using Application.Exceptions;
using Domain;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Auth.Commands
{
    public class RegisterCommand : IRequest<string>
    {
        public string Ime { get; set; } = string.Empty;
        public string Prezime { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
    {
        public RegisterCommandValidator()
        {
            RuleFor(x => x.Ime)
                .NotEmpty().WithMessage("Ime je obavezno.")
                .MaximumLength(50).WithMessage("Ime moze imati najvise 50 znakova.");

            RuleFor(x => x.Prezime)
                .NotEmpty().WithMessage("Prezime je obavezno.")
                .MaximumLength(50).WithMessage("Prezime moze imati najvise 50 znakova.");

            RuleFor(x => x.UserName)
                .NotEmpty().WithMessage("Korisnicko ime je obavezno.")
                .Length(3, 50).WithMessage("Korisnicko ime mora imati izmedju 3 i 50 znakova.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email je obavezan.")
                .EmailAddress().WithMessage("Email nije u ispravnom formatu.")
                .MaximumLength(256).WithMessage("Email moze imati najvise 256 znakova.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Lozinka je obavezna.");
        }
    }

    public class RegisterCommandHandler : IRequestHandler<RegisterCommand, string>
    {
        private readonly UserManager<Korisnik> userManager;
        private readonly IValidator<RegisterCommand> validator;

        public RegisterCommandHandler(UserManager<Korisnik> userManager, IValidator<RegisterCommand> validator)
        {
            this.userManager = userManager;
            this.validator = validator;
        }

        public async Task<string> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var korisnik = new Korisnik
            {
                Ime = request.Ime.Trim(),
                Prezime = request.Prezime.Trim(),
                UserName = request.UserName.Trim(),
                Email = request.Email.Trim()
            };

            var rezultat = await userManager.CreateAsync(korisnik, request.Password);

            if (!rezultat.Succeeded)
            {
                if (rezultat.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateUserName)
                                                   or nameof(IdentityErrorDescriber.DuplicateEmail)))
                {
                    throw new ConflictException("Korisnik sa tim korisnickim imenom ili emailom vec postoji.");
                }

                throw new ValidationException(rezultat.Errors.Select(e =>
                    new ValidationFailure(PoljeZaGresku(e.Code), e.Description)));
            }

            await userManager.AddToRoleAsync(korisnik, "Korisnik");

            return korisnik.Id;
        }

        private static string PoljeZaGresku(string kod)
        {
            if (kod.StartsWith("Password"))
            {
                return nameof(RegisterCommand.Password);
            }

            return kod switch
            {
                nameof(IdentityErrorDescriber.InvalidUserName) => nameof(RegisterCommand.UserName),
                nameof(IdentityErrorDescriber.InvalidEmail) => nameof(RegisterCommand.Email),
                _ => string.Empty
            };
        }
    }
}
