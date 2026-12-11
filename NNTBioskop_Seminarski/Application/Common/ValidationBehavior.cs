using FluentValidation;
using MediatR;

namespace Application.Common
{
    public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>> validators;

        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            this.validators = validators;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (validators.Any())
            {
                var context = new ValidationContext<TRequest>(request);

                var rezultati = await Task.WhenAll(
                    validators.Select(v => v.ValidateAsync(context, cancellationToken)));

                var greske = rezultati
                    .SelectMany(r => r.Errors)
                    .Where(g => g is not null)
                    .ToList();

                if (greske.Count != 0)
                {
                    throw new ValidationException(greske);
                }
            }

            return await next(cancellationToken);
        }
    }
}
