using Domain.Applications;

namespace Application.JobApplications.Commands;

public record ApplicationAttributesCommandModel(
    int? SalaryMin,
    int? SalaryMax,
    string? Currency,
    string? Location,
    string? Source,
    string? VacancyUrl,
    int? Priority,
    DateOnly? ResponseDeadline)
{
    public ApplicationAttributes ToDomainModel()
        => ApplicationAttributes.New(
            SalaryMin,
            SalaryMax,
            Currency is null ? null : Domain.Applications.Currency.From(Currency),
            Location,
            Source,
            VacancyUrl,
            Priority,
            ResponseDeadline);
}