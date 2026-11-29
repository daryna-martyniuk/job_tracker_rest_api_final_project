using Domain.Companies;
using LanguageExt;

namespace Application.Common.Interfaces.Queries;

public interface ICompanyQueries
{
    Task<IReadOnlyList<Company>> GetAll(CancellationToken cancellationToken);
    Task<Option<Company>> GetById(CompanyId id, CancellationToken cancellationToken);
}