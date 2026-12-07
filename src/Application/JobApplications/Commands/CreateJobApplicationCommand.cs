using Application.JobApplications.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Common;
using Application.Common.Interfaces.Repositories;
using Domain.Applications;
using Domain.Companies;
using Domain.Skills;
using LanguageExt;
using MediatR;
using Microsoft.Extensions.Logging;
using Unit = LanguageExt.Unit;

namespace Application.JobApplications.Commands;

public record CreateJobApplicationCommand : IRequest<Either<JobApplicationException, JobApplication>>
{
    public required Guid CompanyId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required DateOnly AppliedAt { get; init; }
    public string? WorkFormat { get; init; }
    public string? EmploymentType { get; init; }
    public ApplicationAttributesCommandModel? Attributes { get; init; }
    public required IReadOnlyCollection<Guid> SkillIds { get; init; }
}

public class CreateJobApplicationCommandHandler(
    IJobApplicationRepository applicationRepository,
    ICompanyRepository companyRepository,
    ISkillRepository skillRepository,
    IEmailSendingService emailSendingService,
    ILogger<CreateJobApplicationCommandHandler> logger)
    : IRequestHandler<CreateJobApplicationCommand, Either<JobApplicationException, JobApplication>>
{
    public async Task<Either<JobApplicationException, JobApplication>> Handle(
        CreateJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var existingApplication = await applicationRepository.GetByTitle(request.Title, cancellationToken);

        return await existingApplication.MatchAsync(
            a => new JobApplicationAlreadyExistsException(a.Id),
            () => CheckCompany(request.CompanyId, cancellationToken)
                .BindAsync(_ => CheckSkills(request.SkillIds, cancellationToken))
                .BindAsync(_ => CreateEntity(request, cancellationToken)));
    }

    private async Task<Either<JobApplicationException, Unit>> CheckCompany(
        Guid companyGuid,
        CancellationToken cancellationToken)
    {
        var companyId = new CompanyId(companyGuid);
        var company = await companyRepository.GetById(companyId, cancellationToken);

        return company.Match<Either<JobApplicationException, Unit>>(
            _ => Unit.Default,
            () => new JobApplicationCompanyNotFoundException(JobApplicationId.Empty(), companyId));
    }

    private async Task<Either<JobApplicationException, Unit>> CheckSkills(
        IReadOnlyCollection<Guid> skillGuids,
        CancellationToken cancellationToken)
    {
        var skillIds = skillGuids.Select(x => new SkillId(x)).ToList();
        var missingIds = await skillRepository.FindMissingIds(skillIds, cancellationToken);

        return missingIds.Count == 0
            ? Unit.Default
            : new JobApplicationSkillsNotFoundException(JobApplicationId.Empty(), missingIds);
    }

    private async Task<Either<JobApplicationException, JobApplication>> CreateEntity(
        CreateJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = JobApplicationId.New();

        try
        {
            var application = JobApplication.New(
                applicationId,
                new CompanyId(request.CompanyId),
                request.Title,
                request.Description,
                ApplicationStatus.Applied,
                request.WorkFormat is null ? null : WorkFormat.From(request.WorkFormat),
                request.EmploymentType is null ? null : EmploymentType.From(request.EmploymentType),
                request.AppliedAt,
                DateTime.UtcNow,
                request.Attributes?.ToDomainModel());

            var firstStatus = ApplicationStatusHistory.New(
                ApplicationStatusHistoryId.New(),
                applicationId,
                ApplicationStatus.Applied,
                null);

            var skillIds = request.SkillIds.Select(x => new SkillId(x)).ToList();

            await applicationRepository.Add(application, skillIds, firstStatus, cancellationToken);
            await NotifyCreated(application, cancellationToken);

            return application;
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(applicationId, exception);
        }
    }

    private async Task NotifyCreated(JobApplication application, CancellationToken cancellationToken)
    {
        try
        {
            await emailSendingService.SendApplicationCreated(application, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Notification for job application {ApplicationId} failed", application.Id);
        }
    }
}