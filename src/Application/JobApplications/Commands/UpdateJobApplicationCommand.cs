using Application.Common.Extensions;
using Application.Common.Interfaces.Common;
using Application.Common.Interfaces.Repositories;
using Application.JobApplications.Exceptions;
using Domain.Applications;
using Domain.Skills;
using LanguageExt;
using MediatR;
using Unit = LanguageExt.Unit;

namespace Application.JobApplications.Commands;

public record UpdateJobApplicationCommand : IRequest<Either<JobApplicationException, JobApplication>>
{
    public required Guid JobApplicationId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? WorkFormat { get; init; }
    public string? EmploymentType { get; init; }
    public ApplicationAttributesCommandModel? Attributes { get; init; }
    public required IReadOnlyCollection<Guid> SkillIds { get; init; }
}

public class UpdateJobApplicationCommandHandler(
    IJobApplicationRepository applicationRepository,
    ISkillRepository skillRepository,
    ITransactionProvider transactionProvider)
    : IRequestHandler<UpdateJobApplicationCommand, Either<JobApplicationException, JobApplication>>
{
    public async Task<Either<JobApplicationException, JobApplication>> Handle(
        UpdateJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await transactionProvider.Begin(cancellationToken);

        try
        {
            var result = await Process(request, cancellationToken);

            if (result.IsRight)
            {
                await transaction.Commit(cancellationToken);
            }
            else
            {
                await transaction.Rollback(cancellationToken);
            }

            return result;
        }
        catch (Exception exception) // помилка поза Process
        {
            await transaction.TryRollback(cancellationToken);

            return new JobApplicationUnhandledException(new JobApplicationId(request.JobApplicationId), exception);
        }
    }

    private async Task<Either<JobApplicationException, JobApplication>> Process(
        UpdateJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = new JobApplicationId(request.JobApplicationId);
        var application = await applicationRepository.GetById(applicationId, cancellationToken);

        return await application.MatchAsync(
            a => CheckDuplicates(a.Id, request.Title, cancellationToken)
                .BindAsync(_ => CheckSkills(a.Id, request.SkillIds, cancellationToken))
                .BindAsync(_ => UpdateEntity(a, request, cancellationToken)),
            () => new JobApplicationNotFoundException(applicationId));
    }

    private async Task<Either<JobApplicationException, Unit>> CheckDuplicates(
        JobApplicationId currentApplicationId,
        string title,
        CancellationToken cancellationToken)
    {
        var application = await applicationRepository.GetByTitle(title, cancellationToken);

        return application.Match<Either<JobApplicationException, Unit>>(
            a => a.Id == currentApplicationId ? Unit.Default : new JobApplicationAlreadyExistsException(a.Id),
            () => Unit.Default);
    }

    private async Task<Either<JobApplicationException, Unit>> CheckSkills(
        JobApplicationId applicationId,
        IReadOnlyCollection<Guid> skillGuids,
        CancellationToken cancellationToken)
    {
        var skillIds = skillGuids.Select(x => new SkillId(x)).ToList();
        var missingIds = await skillRepository.FindMissingIds(skillIds, cancellationToken);

        return missingIds.Count == 0
            ? Unit.Default
            : new JobApplicationSkillsNotFoundException(applicationId, missingIds);
    }

    private async Task<Either<JobApplicationException, JobApplication>> UpdateEntity(
        JobApplication application,
        UpdateJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            application.UpdateDetails(
                request.Title,
                request.Description,
                request.WorkFormat is null ? null : WorkFormat.From(request.WorkFormat),
                request.EmploymentType is null ? null : EmploymentType.From(request.EmploymentType),
                request.Attributes?.ToDomainModel());

            var skillIds = request.SkillIds.Select(x => new SkillId(x)).ToList();

            return await applicationRepository.Update(application, skillIds, cancellationToken);
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(application.Id, exception);
        }
    }
}