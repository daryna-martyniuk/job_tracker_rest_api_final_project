using Application.Common.Interfaces.Repositories;
using Application.Common.Validation;
using Application.Companies.Exceptions;
using Domain.Companies;
using FluentValidation;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.Companies.Commands;

public record UpdateCompanyCommand : IRequest<Either<CompanyException, Company>>
{
    public required Guid CompanyId { get; init; }
    public required string Name { get; init; }
    public string? Website { get; init; }
    public string? Notes { get; init; }
}

public class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEqual(Guid.Empty);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(255)
            .Must(TextValidation.HasNoOuterWhitespaces)
            .WithMessage("Name must not start or end with whitespace.");

        RuleFor(x => x.Website!)
            .MaximumLength(500)
            .Must(UrlValidation.IsAbsoluteHttpUrl)
            .WithMessage("Website must be a valid http or https URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.Website));

        RuleFor(x => x.Notes!)
            .MaximumLength(4000)
            .When(x => x.Notes is not null);
    }
}

public class UpdateCompanyCommandHandler(ICompanyRepository companyRepository)
    : IRequestHandler<UpdateCompanyCommand, Either<CompanyException, Company>>
{
    public async Task<Either<CompanyException, Company>> Handle(
        UpdateCompanyCommand request,
        CancellationToken cancellationToken)
    {
        var companyId = new CompanyId(request.CompanyId);
        var company = await companyRepository.GetById(companyId, cancellationToken);

        return await company.MatchAsync(
            c => CheckDuplicates(c.Id, request.Name, cancellationToken)
                .BindAsync(_ => UpdateEntity(c, request, cancellationToken)),
            () => new CompanyNotFoundException(companyId));
    }

    private async Task<Either<CompanyException, Unit>> CheckDuplicates(
        CompanyId currentCompanyId,
        string name,
        CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByName(name, cancellationToken);

        return company.Match<Either<CompanyException, Unit>>(
            c => c.Id == currentCompanyId ? Unit.Default : new CompanyAlreadyExistsException(c.Id),
            () => Unit.Default);
    }

    private async Task<Either<CompanyException, Company>> UpdateEntity(
        Company company,
        UpdateCompanyCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            company.UpdateDetails(request.Name, request.Website, request.Notes);

            return await companyRepository.Update(company, cancellationToken);
        }
        catch (Exception exception)
        {
            return new CompanyUnhandledException(company.Id, exception);
        }
    }
}