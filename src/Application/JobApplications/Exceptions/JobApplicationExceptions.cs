using Domain.Applications;
using Domain.Companies;
using Domain.Skills;

namespace Application.JobApplications.Exceptions;

public abstract class JobApplicationException(
    JobApplicationId jobApplicationId, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public JobApplicationId JobApplicationId { get; } = jobApplicationId;
}

public class JobApplicationAlreadyExistsException(JobApplicationId jobApplicationId)
    : JobApplicationException(jobApplicationId, $"Job application already exists under id {jobApplicationId}");

public class JobApplicationNotFoundException(JobApplicationId jobApplicationId)
    : JobApplicationException(jobApplicationId, $"Job application not found under id {jobApplicationId}");

public class JobApplicationSkillsNotFoundException(
    JobApplicationId jobApplicationId,
    IReadOnlyCollection<SkillId> skillIds)
    : JobApplicationException(jobApplicationId, $"Skills not found: {string.Join(", ", skillIds)}")
{
    public IReadOnlyCollection<SkillId> SkillIds { get; } = skillIds;
}

public class JobApplicationCompanyNotFoundException(JobApplicationId jobApplicationId, CompanyId companyId)
    : JobApplicationException(jobApplicationId, $"Company not found under id {companyId}")
{
    public CompanyId CompanyId { get; } = companyId;
}

public class JobApplicationUnhandledException(JobApplicationId jobApplicationId, Exception? innerException = null)
    : JobApplicationException(jobApplicationId, $"Unhandled exception under id {jobApplicationId}", innerException);

public class JobApplicationDocumentAlreadyExistsException(
    JobApplicationId jobApplicationId,
    ApplicationDocumentId documentId)
    : JobApplicationException(
        jobApplicationId,
        $"Document with the same content already exists under id {documentId}")
{
    public ApplicationDocumentId DocumentId { get; } = documentId;
}
public class JobApplicationDocumentNotFoundException(
    JobApplicationId jobApplicationId,
    ApplicationDocumentId documentId)
    : JobApplicationException(
        jobApplicationId,
        $"Document not found under id {documentId}")
{
    public ApplicationDocumentId DocumentId { get; } = documentId;
}