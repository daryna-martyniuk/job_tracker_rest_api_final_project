using System.Data;
using Application.Skills.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class SkillErrorFactory
{
    public static ObjectResult ToObjectResult(this SkillException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                SkillAlreadyExistsException => StatusCodes.Status409Conflict,
                SkillNotFoundException => StatusCodes.Status404NotFound,
                SkillUnhendledException => StatusCodes.Status500InternalServerError,
                _ => throw new NoNullAllowedException("Company error handler is not implemented.")
            }
        };
    }
}