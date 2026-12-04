using System.Security.Cryptography;
using Application.JobApplications.Exceptions;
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
    public static readonly string[] AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg", ".docx", ".txt"];

    public UploadApplicationDocumentCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(x => x.OriginalName)
            .Cascade(CascadeMode.Stop) // щоб must не виконувався для порожнього імені
            .NotEmpty()
            .MaximumLength(255)
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            .WithMessage("File type is not allowed.");
        RuleFor(x => x.ContentType).NotNull().MaximumLength(100);
        RuleFor(x => x.SizeBytes).InclusiveBetween(1, MaxSizeByte);
        RuleFor(x => x.Content)
            .NotNull()
            .Must(stream => stream is {CanSeek: true})
            .WithMessage("File stream must support seeking.");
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
            a => CheckDuplicates(a.Id, request, cancellationToken)
                .BindAsync(contentHash => SaveDocument(a, request, contentHash, cancellationToken)),
            () => new JobApplicationNotFoundException(applicationId));
    }

    private async Task<Either<JobApplicationException, string>> CheckDuplicates(
        JobApplicationId applicationId,
        UploadApplicationDocumentCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            var contentHash = await ComputeHash(request.Content, cancellationToken);
            var existing = await applicationRepository.GetDocumentByHash(applicationId, contentHash, cancellationToken);

            return existing.Match<Either<JobApplicationException, string>>(
                d => new JobApplicationDocumentAlreadyExistsException(applicationId, d.Id),
                () => contentHash);
        }
        catch (Exception exception)
        {
            return new JobApplicationUnhandledException(applicationId, exception);
        }
    }

    private async Task<Either<JobApplicationException, ApplicationDocument>> SaveDocument(
        JobApplication application,
        UploadApplicationDocumentCommand request,
        string contentHash,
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
                request.SizeBytes,
                contentHash);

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

    private static async Task<string> ComputeHash(Stream content, CancellationToken cancellationToken)
    {
        var hash = await SHA256.HashDataAsync(content, cancellationToken);
        content.Seek(0, SeekOrigin.Begin);

        return Convert.ToHexString(hash);
    }
}