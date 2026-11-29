using Application.Common.Interfaces.Repositories;
using Application.Companies.Exceptions;
using Domain.Companies;
using LanguageExt;
using MediatR;

namespace Application.Companies.Commands;

public record CreateCompanyCommand : IRequest<Either<CompanyException, Company>>
{
    public required string Name { get; init; }
    public string? Website { get; init; }
    public string? Notes {  get; init; }
}
public class CreateCompanyCommandHandler(ICompanyRepository companyRepository)
    : IRequestHandler<CreateCompanyCommand, Either<CompanyException, Company>>
{
    public async Task<Either<CompanyException, Company>> Handle(
        CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        var existingCompany = await companyRepository.GetByName(request.Name, cancellationToken);
        
        return await existingCompany.MatchAsync(
            c => new CompanyAlreadyExistsException(c.Id),
            () => CreateEntity(request, cancellationToken));
    }

    private async Task<Either<CompanyException, Company>> CreateEntity(
        CreateCompanyCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var company = Company.New(CompanyId.New(), request.Name, request.Website, request.Notes);

            return await companyRepository.Add(company, cancellationToken);
        }
        catch (Exception exception)
        {
            return new CompanyUnhandledException(CompanyId.Empty(), exception);
        }
    }
}