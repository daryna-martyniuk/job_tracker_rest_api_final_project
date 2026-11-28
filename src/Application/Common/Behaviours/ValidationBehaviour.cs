using FluentValidation;
using MediatR;

namespace Application.Common.Behaviours;

public class ValidationBehaviour<TRequest, Tresponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest,Tresponse> where TRequest : IRequest<Tresponse>
{
    public async Task<Tresponse> Handle
    (TRequest request,
        RequestHandlerDelegate<Tresponse> next,
        CancellationToken cancellationToken)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var validatorResults =
                await Task.WhenAll(
                    validators.Select(x => x.ValidateAsync(context, cancellationToken)));
            
            var failures = validatorResults
                .Where(x => x.Errors.Any())
                .SelectMany(x => x.Errors)
                .ToList();
            if (failures.Any())
            {
                throw new ValidationException(failures);
            }
        }
        return await next();
    }
}