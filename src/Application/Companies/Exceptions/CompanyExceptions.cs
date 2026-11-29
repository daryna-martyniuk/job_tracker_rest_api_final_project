using Domain.Companies;

namespace Application.Companies.Exceptions;

public abstract class CompanyException(CompanyId companyId, string message, Exception? innerException = null) 
    : Exception(message, innerException)
{
    public CompanyId CompanyId { get; } = companyId;
}

public class CompanyAlreadyExistsException(CompanyId companyId)
    : CompanyException(companyId, $"Company already exists under id {companyId}");

public class CompanyNotFoundException(CompanyId companyId)
    : CompanyException(companyId, $"Company not found under id {companyId}");

public class CompanyUnhandledException(CompanyId companyId, Exception? innerException = null)
    : CompanyException(companyId, $"Unhandled exception under id {companyId}", innerException);