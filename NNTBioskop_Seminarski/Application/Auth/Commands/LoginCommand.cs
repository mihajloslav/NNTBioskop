using Application.Exceptions;
using Domain;
using FluentValidation;
using Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Auth.Commands
{
    public class LoginCommand : IRequest<string>
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(x => x.UserName).NotEmpty().WithMessage("Korisnicko ime je obavezno.");
            RuleFor(x => x.Password).NotEmpty().WithMessage("Lozinka je obavezna.");
        }
    }

    public class LoginCommandHandler : IRequestHandler<LoginCommand, string>
    {
        private readonly UserManager<Korisnik> userManager;
        private readonly IJwtService jwtService;
        private readonly IValidator<LoginCommand> validator;

        public LoginCommandHandler(UserManager<Korisnik> userManager, IJwtService jwtService, IValidator<LoginCommand> validator)
        {
            this.userManager = userManager;
            this.jwtService = jwtService;
            this.validator = validator;
        }

        public async Task<string> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(request, cancellationToken);

            var korisnik = await userManager.FindByNameAsync(request.UserName);
            if (korisnik is null)
            {
                throw new AuthException();
            }

            if (!await userManager.CheckPasswordAsync(korisnik, request.Password))
            {
                throw new AuthException();
            }

            var uloge = await userManager.GetRolesAsync(korisnik);

            return jwtService.GenerateToken(korisnik.Id, korisnik.UserName!, uloge);
        }
    }
}
