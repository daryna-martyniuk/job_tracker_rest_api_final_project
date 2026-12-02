using Application.Common.Interfaces.Repositories;
using Application.JobApplications.Exceptions;
using Domain.Applications;
using FluentValidation;
using LanguageExt;
using MediatR;

namespace Application.JobApplications.Commands;

public record DeleteJobApplicationCommand : IRequest<Either<JobApplicationException, JobApplication>>
{
    public required Guid JobApplicationId { get; init; }
}

public class DeleteJobApplicationCommandValidator : AbstractValidator<DeleteJobApplicationCommand>
{
    public DeleteJobApplicationCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);
    }
}

public class DeleteJobApplicationCommandHandler(IJobApplicationRepository applicationRepository, IFileStorage fileStorage)
    : IRequestHandler<DeleteJobApplicationCommand, Either<JobApplicationException, JobApplication>>
{
    public async Task<Either<JobApplicationException, JobApplication>> Handle(
        DeleteJobApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = new JobApplicationId(request.JobApplicationId);
        var application = await applicationRepository.GetById(applicationId, cancellationToken);

        return await application.MatchAsync(
            a => DeleteEntity(a, cancellationToken),
            () => new JobApplicationNotFoundException(applicationId));
    }

    private async Task<Either<JobApplicationException, JobApplication>> DeleteEntity(
        JobApplication application,
        CancellationToken cancellationToken)
    {
        try
        {
            await applicationRepository.Delete(application, cancellationToken);
            await fileStorage.DeleteDirectory(application.Id.ToString(), cancellationToken);
            return application;
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(application.Id, exception);
        }
    }
}