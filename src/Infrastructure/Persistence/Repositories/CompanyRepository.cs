using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Domain.Companies;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class CompanyRepository(ApplicationDbContext context) : ICompanyRepository, ICompanyQueries
{
    public async Task<IReadOnlyList<Company>> GetAll(CancellationToken cancellationToken)
    {
        return await context.Companies
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Option<Company>> GetById(CompanyId id, CancellationToken cancellationToken)
    {
        var entity = await context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity ?? Option<Company>.None;
    }

    public async Task<Option<Company>> GetByName(string name, CancellationToken cancellationToken)
    {
        var entity = await context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

        return entity ?? Option<Company>.None;
    }

    public async Task<Company> Add(Company company, CancellationToken cancellationToken)
    {
        await context.Companies.AddAsync(company, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return company;
    }
    
    public async Task<Company> Update(Company company, CancellationToken cancellationToken)
    {
        context.Companies.Update(company);
        await context.SaveChangesAsync(cancellationToken);

        return company;
    }
}