using Application.JobApplications.Exceptions;
using Application.Common.Interfaces.Repositories;
using Domain.Applications;
using FluentValidation;
using LanguageExt;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.JobApplications.Commands;

public record DeleteApplicationDocumentCommand : IRequest<Either<JobApplicationException, ApplicationDocument>>
{
    public required Guid JobApplicationId { get; init; }
    public required Guid DocumentId { get; init; }
}

public class DeleteApplicationDocumentCommandValidator : AbstractValidator<DeleteApplicationDocumentCommand>
{
    public DeleteApplicationDocumentCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(x => x.DocumentId).NotEqual(Guid.Empty);
    }
}

public class DeleteApplicationDocumentCommandHandler(
    IJobApplicationRepository applicationRepository,
    IFileStorage fileStorage,
    ILogger<DeleteApplicationDocumentCommandHandler> logger)
    : IRequestHandler<DeleteApplicationDocumentCommand, Either<JobApplicationException, ApplicationDocument>>
{
    public async Task<Either<JobApplicationException, ApplicationDocument>> Handle(
        DeleteApplicationDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = new JobApplicationId(request.JobApplicationId);
        var documentId = new ApplicationDocumentId(request.DocumentId);

        var document = await applicationRepository.GetDocument(applicationId, documentId, cancellationToken);

        return await document.MatchAsync(
            d => DeleteEntity(d, cancellationToken),
            () => new JobApplicationDocumentNotFoundException(applicationId, documentId));
    }

    private async Task<Either<JobApplicationException, ApplicationDocument>> DeleteEntity(
        ApplicationDocument document,
        CancellationToken cancellationToken)
    {
        try
        {
            await applicationRepository.DeleteDocument(document, cancellationToken);
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(document.JobApplicationId, exception);
        }

        await DeleteFile(document, cancellationToken);

        return document;
    }

    private async Task DeleteFile(ApplicationDocument document, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorage.Delete(document.FilePath, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "File of document {DocumentId} was not deleted", document.Id);
        }
    }
}