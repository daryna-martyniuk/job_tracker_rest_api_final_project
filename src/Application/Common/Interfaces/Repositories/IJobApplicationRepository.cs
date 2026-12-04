using Domain.Applications;
using Domain.Skills;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface IJobApplicationRepository
{
    Task<Option<JobApplication>> GetById(JobApplicationId id, CancellationToken cancellationToken);
    Task<Option<JobApplication>> GetByTitle(string title, CancellationToken cancellationToken);
    
    Task<JobApplication> Add(JobApplication jobApplication,
        IReadOnlyCollection<SkillId> skillIds, 
        ApplicationStatusHistory firstStatus,
        CancellationToken cancellationToken);
    
    Task<JobApplication> Update(JobApplication jobApplication,
        IReadOnlyCollection<SkillId> skillIds,
        CancellationToken cancellationToken);
    
    Task<JobApplication> UpdateStatus(
        JobApplication application,
        ApplicationStatusHistory history,
        CancellationToken cancellationToken);

    Task<ApplicationDocument> AddDocument(ApplicationDocument document, CancellationToken cancellationToken);
    
    Task<Option<ApplicationDocument>> GetDocument(
        JobApplicationId applicationId,
        ApplicationDocumentId documentId,
        CancellationToken cancellationToken);

    Task DeleteDocument(ApplicationDocument document, CancellationToken cancellationToken);
    
    Task Delete(JobApplication application, CancellationToken cancellationToken);
    
    Task<Option<ApplicationDocument>> GetDocumentByHash(
        JobApplicationId applicationId, string contentHash, CancellationToken cancellationToken);
}