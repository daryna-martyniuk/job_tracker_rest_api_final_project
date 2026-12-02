using Application.Common.Interfaces.Common;
using Application.Common.Interfaces.Repositories;
using Application.JobApplications.Exceptions;
using Domain.Applications;
using FluentValidation;
using LanguageExt;
using MediatR;

namespace Application.JobApplications.Commands;

public record UploadApplicationDocumentCommand : IRequest<Either<JobApplicationException, ApplicationDocument>>
{
    public required Guid JobApplicationId { get; init; }
    public required string OriginalName { get; init; }
    public required string ContentType { get; init; }
    public required long SizeBytes { get; init; }
    public required Stream Content { get; init; }
}

public class UploadApplicationDocumentCommandValidator : AbstractValidator<UploadApplicationDocumentCommand>
{
    public const long MaxSizeByte = 10*1024*1024;

    public UploadApplicationDocumentCommandValidator()
    {
        RuleFor(c => c.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(c => c.OriginalName).NotNull().MaximumLength(255);
        RuleFor(c => c.ContentType).NotNull().MaximumLength(100);
        RuleFor(x => x.SizeBytes).InclusiveBetween(1, MaxSizeByte);
        RuleFor(x => x.Content).NotNull();
    } 
}

public class UploadApplicationDocumentCommandHandler(
    IJobApplicationRepository applicationRepository,
    IFileStorage fileStorage,
    ITransactionProvider transactionProvider)
    : IRequestHandler<UploadApplicationDocumentCommand, Either<JobApplicationException, ApplicationDocument>>
{
    public async Task<Either<JobApplicationException, ApplicationDocument>> Handle(
        UploadApplicationDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var applicationId = new JobApplicationId(request.JobApplicationId);
        var application = await applicationRepository.GetById(applicationId, cancellationToken);

        return await application.MatchAsync(
            a => SaveDocument(a, request, cancellationToken),
            () => new JobApplicationNotFoundException(applicationId));
    }

    private async Task<Either<JobApplicationException, ApplicationDocument>> SaveDocument(
        JobApplication application,
        UploadApplicationDocumentCommand request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await transactionProvider.Begin(cancellationToken);

        try
        {
            var document = ApplicationDocument.New(
                ApplicationDocumentId.New(),
                application.Id,
                request.OriginalName,
                request.ContentType,
                request.SizeBytes);

            await applicationRepository.AddDocument(document, cancellationToken);
            await fileStorage.Save(document.FilePath, request.Content, cancellationToken);

            await transaction.Commit(cancellationToken);
            return document;
        }
        catch (Exception exception)
        {
            await transaction.Rollback(cancellationToken);
            return new JobApplicationUnhandledException(application.Id, exception);
        }
    }
}