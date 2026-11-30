using Api.Dtos;
using Application.Companies.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class CompanyErrorFactory
{
    public static ObjectResult ToObjectResult(this CompanyException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                CompanyAlreadyExistsException => StatusCodes.Status409Conflict,
                CompanyNotFoundException => StatusCodes.Status404NotFound,
                CompanyUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new ArgumentOutOfRangeException(nameof(error), error, null)
            }
        };
    }
}