using System.Text.Json.Serialization;
using Api.Common.Extensions;
using Domain.Applications;

namespace Api.Dtos;

public record ApplicationAttributesDto
(
    int? SalaryMin,
    int? SalaryMax,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] Currency? Currency,
    string? Location,
    string? Source,
    string? VacancyUrl,
    int? Priority,
    DateOnly? ResponseDeadline)
{
    public static ApplicationAttributesDto FromDomainModel(ApplicationAttributes attributes)
        => new (
            attributes.SalaryMin,
            attributes.SalaryMax,
            attributes.Currency,
            attributes.Location,
            attributes.Source,
            attributes.VacancyUrl,
            attributes.Priority,
            attributes.ResponseDeadline);
            
    public static ApplicationAttributes ToDomainModel(ApplicationAttributesDto attributes)
        => ApplicationAttributes.New(
            attributes.SalaryMin,
            attributes.SalaryMax,
            attributes.Currency,
            attributes.Location.NullIfWhiteSpace(),
            attributes.Source.NullIfWhiteSpace(),
            attributes.VacancyUrl.NullIfWhiteSpace(),
            attributes.Priority,
            attributes.ResponseDeadline);
}

public record ApplicationDocumentDto(
    Guid Id,
    string OriginalName,
    string ContentType,
    long SizeBytes,
    DateTime UploadedAt)
{
    public static ApplicationDocumentDto FromDomainModel(ApplicationDocument document)
        => new(document.Id.Value, document.OriginalName, document.ContentType, document.SizeBytes, document.UploadedAt);
}

public record StatusHistoryDto(
    Guid Id,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ApplicationStatus Status,
    DateTime ChangedAt,
    string? Comment)
{
    public static StatusHistoryDto FromDomainModel(ApplicationStatusHistory history)
        => new(history.Id.Value, history.Status, history.ChangedAt, history.Comment);
}

public record JobApplicationDto(
    Guid Id,
    Guid CompanyId,
    string? CompanyName,
    string Title,
    string? Description,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ApplicationStatus Status,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] WorkFormat? WorkFormat,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] EmploymentType? EmploymentType,
    DateOnly AppliedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    ApplicationAttributesDto Attributes,
    IReadOnlyList<SkillDto> Skills,
    IReadOnlyList<ApplicationDocumentDto> Documents,
    IReadOnlyList<StatusHistoryDto> StatusHistory)
{
    public static JobApplicationDto FromDomainModel(JobApplication application)
        => new(
            application.Id.Value,
            application.CompanyId.Value,
            application.Company?.Name,
            application.Title,
            application.Description,
            application.Status,
            application.WorkFormat,
            application.EmploymentType,
            application.AppliedAt,
            application.CreatedAt,
            application.UpdatedAt,
            ApplicationAttributesDto.FromDomainModel(application.Attributes),
            application.ApplicationSkills?
                .Where(x => x.Skill is not null)
                .Select(x => SkillDto.FromDomainModel(x.Skill!))
                .OrderBy(x => x.Name)
                .ToList() ?? [],
            application.Documents?
                .Select(ApplicationDocumentDto.FromDomainModel)
                .ToList() ?? [],
            application.StatusHistory?
                .OrderBy(x => x.ChangedAt)
                .Select(StatusHistoryDto.FromDomainModel)
                .ToList() ?? []);
}

public record CreateJobApplicationDto(
    Guid CompanyId,
    string Title,
    string? Description,
    DateOnly AppliedAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] WorkFormat? WorkFormat,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] EmploymentType? EmploymentType,
    ApplicationAttributesDto? Attributes,
    List<Guid> SkillIds);

public record UpdateJobApplicationDto(
    string Title,
    string? Description,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] WorkFormat? WorkFormat,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] EmploymentType? EmploymentType,
    ApplicationAttributesDto? Attributes,
    List<Guid> SkillIds);

public record ChangeApplicationStatusDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ApplicationStatus Status,
    string? Comment);
    
public record SearchJobApplicationDto(
    string? Title,
    string? Description,
    Guid? CompanyId,
    Guid? SkillId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] ApplicationStatus? Status,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] WorkFormat? WorkFormat,
    [property: JsonConverter(typeof(JsonStringEnumConverter))] EmploymentType? EmploymentType,
    DateOnly? AppliedAtFrom,
    DateOnly? AppliedAtTo,
    DateTime? CreatedAtFrom,
    DateTime? CreatedAtTo);    