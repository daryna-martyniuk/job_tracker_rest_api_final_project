using Application.JobApplications.Commands;
using FluentValidation;

namespace Application.JobApplications.Validators;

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
