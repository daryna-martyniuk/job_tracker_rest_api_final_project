using Api.Dtos;
using Api.Modules.Errors;
using Application.Common.Interfaces.Queries;
using Application.JobApplications.Commands;
using Domain.Applications;
using LanguageExt;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[Route("applications")]
[ApiController]
public class JobApplicationsController(
    ISender sender,
    IJobApplicationQueries applicationQueries) : ControllerBase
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
            Description = request.Description,
            AppliedAt = request.AppliedAt,
            WorkFormat = request.WorkFormat,
            EmploymentType = request.EmploymentType,
            Attributes = request.Attributes is null
                ? null
                : ApplicationAttributesDto.ToDomainModel(request.Attributes),
            SkillIds = request.SkillIds
        };

        var result = await sender.Send(input, cancellationToken);

        return await result.MatchAsync<ActionResult<JobApplicationDto>>(
            a => ToCreatedResult(a, cancellationToken),
            e => e.ToObjectResult());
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
}
