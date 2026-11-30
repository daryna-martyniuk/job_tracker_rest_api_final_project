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
}