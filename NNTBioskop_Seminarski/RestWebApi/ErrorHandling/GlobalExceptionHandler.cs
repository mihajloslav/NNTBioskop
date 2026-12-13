using Application.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace RestWebApi.ErrorHandling
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            this.logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            switch (exception)
            {
                case ValidationException valex:
                    var errors = valex.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                    await Results.ValidationProblem(errors, title: "Neispravni podaci")
                        .ExecuteAsync(httpContext);
                    return true;

                case NotFoundException nfex:
                    await Results.Problem(
                        title: "Resurs ne postoji",
                        detail: nfex.Message,
                        statusCode: StatusCodes.Status404NotFound
                    ).ExecuteAsync(httpContext);
                    return true;

                case AuthException:
                    await Results.Problem(
                        title: "Neuspesna prijava",
                        detail: "Pogresno korisnicko ime ili lozinka.",
                        statusCode: StatusCodes.Status401Unauthorized
                    ).ExecuteAsync(httpContext);
                    return true;

                case ConflictException cex:
                    await Results.Problem(
                        title: "Konflikt",
                        detail: cex.Message,
                        statusCode: StatusCodes.Status409Conflict
                    ).ExecuteAsync(httpContext);
                    return true;

                default:
                    logger.LogError(exception, "Neobradjen izuzetak za {Method} {Path}",
                        httpContext.Request.Method, httpContext.Request.Path);
                    await Results.Problem(
                        title: "Greska na serveru",
                        statusCode: StatusCodes.Status500InternalServerError
                    ).ExecuteAsync(httpContext);
                    return true;
            }
        }
    }
}
