using Domain.Companies;
using LanguageExt;

namespace Application.Common.Interfaces.Repositories;

public interface ICompanyRepository
{
    Task<Option<Company>> GetById(CompanyId id, CancellationToken cancellationToken);
    Task<Option<Company>> GetByName(string name, CancellationToken cancellationToken);
    Task<Company> Add(Company company, CancellationToken cancellationToken);
    Task<Company> Update(Company company, CancellationToken cancellationToken);
}