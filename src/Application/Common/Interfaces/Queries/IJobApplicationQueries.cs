using Domain.Applications;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface IJobApplicationQueries
{
    Task<IReadOnlyList<JobApplication>> GetAll(CancellationToken cancellationToken);
    Task<Option<JobApplication>>  GetById(JobApplicationId id, CancellationToken cancellationToken);
}