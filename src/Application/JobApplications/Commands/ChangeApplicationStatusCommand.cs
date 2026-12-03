using Application.Common.Interfaces.Repositories;
using Application.JobApplications.Exceptions;
using Domain.Applications;
using FluentValidation;
using LanguageExt;
using MediatR;

namespace Application.JobApplications.Commands;

public record ChangeApplicationStatusCommand : IRequest<Either<JobApplicationException, JobApplication>>
{
    public required Guid JobApplicationId { get; init; }
    public required ApplicationStatus Status { get; init; }
    public string? Comment { get; init; }
}

public class ChangeApplicationStatusCommandValidator : AbstractValidator<ChangeApplicationStatusCommand>
{
    public ChangeApplicationStatusCommandValidator()
    {
        RuleFor(c => c.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(c => c.Status).IsInEnum();
        RuleFor(c => c.Comment).MaximumLength(500).When(x => x.Comment != null);
    }
}

public class ChangeApplicationStatusCommandHandler(IJobApplicationRepository applicationRepository)
    : IRequestHandler<ChangeApplicationStatusCommand, Either<JobApplicationException, JobApplication>>
{
    public async Task<Either<JobApplicationException, JobApplication>> Handle(ChangeApplicationStatusCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = new JobApplicationId(request.JobApplicationId);
        var application = await applicationRepository.GetById(applicationId, cancellationToken);

        return await application.MatchAsync(
            a => ChanceStatus(a, request, cancellationToken),
            () => new JobApplicationNotFoundException(applicationId));
    }

    private async Task<Either<JobApplicationException, JobApplication>> ChanceStatus(JobApplication application,
        ChangeApplicationStatusCommand request, CancellationToken cancellationToken)
    {
        if (application.Status == request.Status)
        {
            return application;
        }

        try
        {
            application.ChangeStatus(request.Status);

            var history = ApplicationStatusHistory.New(
                ApplicationStatusHistoryId.New(),
                application.Id,
                request.Status,
                request.Comment);

            return await applicationRepository.UpdateStatus(application, history, cancellationToken);
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(application.Id, exception);
        }
    }
}