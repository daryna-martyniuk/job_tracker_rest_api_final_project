using Application.JobApplications.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Api.Modules.Errors;

public static class JobApplicationErrorFactory
{
    public static ObjectResult ToObjectResult(this JobApplicationException error)
    {
        return new ObjectResult(error.Message)
        {
            StatusCode = error switch
            {
                JobApplicationAlreadyExistsException => StatusCodes.Status409Conflict,
                JobApplicationDocumentAlreadyExistsException => StatusCodes.Status409Conflict,
                JobApplicationDocumentNotFoundException => StatusCodes.Status404NotFound,
                JobApplicationNotFoundException => StatusCodes.Status404NotFound,
                JobApplicationSkillsNotFoundException => StatusCodes.Status404NotFound,
                JobApplicationCompanyNotFoundException => StatusCodes.Status404NotFound,
                JobApplicationUnhandledException => StatusCodes.Status500InternalServerError,
                _ => throw new NotImplementedException("Job application error handler is not implemented.")
            }
        };
    }
}