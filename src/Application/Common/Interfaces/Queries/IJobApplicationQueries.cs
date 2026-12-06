using Domain.Applications;
using Domain.Companies;
using Domain.Skills;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IJobApplicationQueries
{
    Task<IReadOnlyList<JobApplication>> GetAll(CancellationToken cancellationToken);
    Task<Option<JobApplication>>  GetById(JobApplicationId id, CancellationToken cancellationToken);
    Task<Option<ApplicationDocument>> GetDocument(
        JobApplicationId applicationId,
        ApplicationDocumentId documentId,
        CancellationToken cancellationToken);
    
    Task<IReadOnlyList<JobApplication>> Filter(
        string? title,
        string? description,
        CompanyId? companyId,
        SkillId? skillId,
        ApplicationStatus? status,
        WorkFormat? workFormat,
        EmploymentType? employmentType,
        DateOnly? appliedAtFrom,
        DateOnly? appliedAtTo,
        DateTime? createdAtFrom,
        DateTime? createdAtTo,
        CancellationToken cancellationToken);
}