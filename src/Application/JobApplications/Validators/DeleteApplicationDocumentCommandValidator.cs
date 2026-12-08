using Application.JobApplications.Commands;
using FluentValidation;

namespace Application.JobApplications.Validators;

public class DeleteApplicationDocumentCommandValidator : AbstractValidator<DeleteApplicationDocumentCommand>
{
    public DeleteApplicationDocumentCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(x => x.DocumentId).NotEqual(Guid.Empty);
    }
}