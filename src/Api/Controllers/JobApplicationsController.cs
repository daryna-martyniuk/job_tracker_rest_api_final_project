using Api.Common.Extensions;
using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.Common.Interfaces.Repositories;
using Application.JobApplications.Commands;
using Domain.Applications;
using Domain.Companies;
using Domain.Skills;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("applications")]
[ApiController]
public class JobApplicationsController(
    ISender sender,
    IJobApplicationQueries applicationQueries,
    IFileStorage fileStorage) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JobApplicationDto>>> GetApplications(
        CancellationToken cancellationToken)
    {
        var applications = await applicationQueries.GetAll(cancellationToken);

        return applications.Select(JobApplicationDto.FromDomainModel).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobApplicationDto>> GetApplication(Guid id, CancellationToken cancellationToken)
    {
        var application = await applicationQueries.GetById(new JobApplicationId(id), cancellationToken);

        return application.Match<ActionResult<JobApplicationDto>>(
            a => JobApplicationDto.FromDomainModel(a),
            () => NotFound());
    }

    [HttpPost]
    public async Task<ActionResult<JobApplicationDto>> CreateApplication(
        [FromBody] CreateJobApplicationDto request,
        CancellationToken cancellationToken)
    {
        var input = new CreateJobApplicationCommand
        {
            CompanyId = request.CompanyId,
            Title = request.Title,
            Description = request.Description.NullIfWhiteSpace(),
            AppliedAt = request.AppliedAt,
            WorkFormat = request.WorkFormat,
            EmploymentType = request.EmploymentType,
            Attributes = request.Attributes is null
                ? null
                : ApplicationAttributesDto.ToCommandModel(request.Attributes),
            SkillIds = request.SkillIds
        };

        var result = await sender.Send(input, cancellationToken);

        return await result.MatchAsync<ActionResult<JobApplicationDto>>(
            a => ToCreatedResult(a, cancellationToken),
            e => e.ToObjectResult());
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<JobApplicationDto>> UpdateApplication(
        Guid id,
        [FromBody] UpdateJobApplicationDto request,
        CancellationToken cancellationToken)
    {
        var input = new UpdateJobApplicationCommand
        {
            JobApplicationId = id,
            Title = request.Title,
            Description = request.Description.NullIfWhiteSpace(),
            WorkFormat = request.WorkFormat,
            EmploymentType = request.EmploymentType,
            Attributes = request.Attributes is null
                ? null
                : ApplicationAttributesDto.ToCommandModel(request.Attributes),
            SkillIds = request.SkillIds
        };
        var result = await sender.Send(input, cancellationToken);
        return await result.MatchAsync<ActionResult<JobApplicationDto>>(
            a => ToOkResult(a, cancellationToken),
            e => e.ToObjectResult());

    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteApplication(Guid id, CancellationToken cancellationToken)
    {
        var input = new DeleteJobApplicationCommand
        {
            JobApplicationId = id
        };
        var result = await sender.Send(input, cancellationToken);
        return result.Match<IActionResult>(
            _ => NoContent(),
            e => e.ToObjectResult());
    }
    
    [HttpPost("{id:guid}/images")]
    [HttpPost("{id:guid}/documents")]
    [Consumes("multipart/form-data")]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = long.MaxValue)]
    public async Task<ActionResult<ApplicationDocumentDto>> UploadFile(
        Guid id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var input = new UploadApplicationDocumentCommand
        {
            JobApplicationId = id,
            OriginalName = Path.GetFileName(file.FileName),
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            Content = stream
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<ActionResult<ApplicationDocumentDto>>(
            d => StatusCode(StatusCodes.Status201Created, ApplicationDocumentDto.FromDomainModel(d)),
            e => e.ToObjectResult());
    }
    
    [HttpGet("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> DownloadDocument(
        Guid id,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await applicationQueries.GetDocument(
            new JobApplicationId(id),
            new ApplicationDocumentId(documentId),
            cancellationToken);

        return await document.MatchAsync<ApplicationDocument, IActionResult>(
            async d =>
            {
                var stream = await fileStorage.Open(d.FilePath, cancellationToken);

                return stream.Match<IActionResult>(
                    s => File(s, d.ContentType, d.OriginalName),
                    () => NotFound());
            },
            () => NotFound());
    }

    [HttpDelete("{id:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> DeleteDocument(
        Guid id,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var input = new DeleteApplicationDocumentCommand
        {
            JobApplicationId = id,
            DocumentId = documentId
        };

        var result = await sender.Send(input, cancellationToken);

        return result.Match<IActionResult>(
            _ => NoContent(),
            e => e.ToObjectResult());
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<JobApplicationDto>> ChangeStatus(
        Guid id,
        [FromBody] ChangeApplicationStatusDto request,
        CancellationToken cancellationToken)
    {
        var input = new ChangeApplicationStatusCommand
        {
            JobApplicationId = id,
            Status = request.Status,
            Comment = request.Comment
        };
        
        var result = await sender.Send(input, cancellationToken);
        return await result.MatchAsync<ActionResult<JobApplicationDto>>(
            a => ToOkResult(a, cancellationToken),
            e => e.ToObjectResult());
    }
    
    [HttpPost("filter")]
    public async Task<ActionResult<IReadOnlyList<JobApplicationDto>>> FilterApplications(
        [FromBody] SearchJobApplicationDto request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Status is not null && !ApplicationStatus.IsValid(request.Status))
        {
            errors[nameof(request.Status)] = ["Status must be a valid application status."];
        }

        if (request.WorkFormat is not null && !WorkFormat.IsValid(request.WorkFormat))
        {
            errors[nameof(request.WorkFormat)] = ["Work format must be Remote, Hybrid, or Office."];
        }

        if (request.EmploymentType is not null && !EmploymentType.IsValid(request.EmploymentType))
        {
            errors[nameof(request.EmploymentType)] =
                ["Employment type must be FullTime, PartTime, Internship, Freelance, or Contract."];
        }

        if (errors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest
            });
        }

        var applications = await applicationQueries.Filter(
            title: request.Title,
            description: request.Description,
            companyId: request.CompanyId is null ? null : new CompanyId(request.CompanyId.Value),
            skillId: request.SkillId is null ? null : new SkillId(request.SkillId.Value),
            status: request.Status is null ? null : ApplicationStatus.From(request.Status),
            workFormat: request.WorkFormat is null ? null : WorkFormat.From(request.WorkFormat),
            employmentType: request.EmploymentType is null ? null : EmploymentType.From(request.EmploymentType),
            appliedAtFrom: request.AppliedAtFrom,
            appliedAtTo: request.AppliedAtTo,
            createdAtFrom: request.CreatedAtFrom.AsUtc(),
            createdAtTo: request.CreatedAtTo.AsUtc(),
            cancellationToken: cancellationToken);

        return applications.Select(JobApplicationDto.FromDomainModel).ToList();
    }

    private async Task<Option<JobApplicationDto>> LoadDto(
        JobApplicationId id,
        CancellationToken cancellationToken)
    {
        var application = await applicationQueries.GetById(id, cancellationToken);

        return application.Map(JobApplicationDto.FromDomainModel);
    }

    private async Task<ActionResult<JobApplicationDto>> ToCreatedResult(
        JobApplication application,
        CancellationToken cancellationToken)
    {
        var dto = await LoadDto(application.Id, cancellationToken);

        return dto.Match<ActionResult<JobApplicationDto>>(
            d => CreatedAtAction(nameof(GetApplication), new { id = d.Id }, d),
            () => NotFound());
    }
    
    private async Task<ActionResult<JobApplicationDto>> ToOkResult(
        JobApplication application,
        CancellationToken cancellationToken)
    {
        var dto = await LoadDto(application.Id, cancellationToken);

        return dto.Match<ActionResult<JobApplicationDto>>(
            d => d,
            () => NotFound());
    }
}
