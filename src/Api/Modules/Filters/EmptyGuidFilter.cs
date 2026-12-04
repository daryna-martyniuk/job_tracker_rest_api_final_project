using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Api.Modules.Filters;

public class EmptyGuidFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var errors = context.ActionArguments
            .Where(x => x.Value is Guid guid && guid == Guid.Empty)
            .ToDictionary(x => x.Key, x => new[] {$"'{x.Value}'must not be empty."});

        if (errors.Count == 0)
        {
             return;
        }
        context.Result = new BadRequestObjectResult(new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest
        });
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        
    }
}