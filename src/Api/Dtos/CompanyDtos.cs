using Domain.Companies;

namespace Api.Dtos;

public record CompanyDto(
    Guid Id,
    string Name,
    string? Website,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static CompanyDto FromDomainModel(Company company)
        => new(company.Id.Value, company.Name, company.Website, company.Notes, company.CreatedAt, company.UpdatedAt);
}

public record CreateCompanyDto(string Name, string? Website, string? Notes);

public record UpdateCompanyDto(string Name, string? Website, string? Notes);