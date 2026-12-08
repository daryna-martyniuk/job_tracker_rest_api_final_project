using Application.JobApplications.Commands;
using Domain.Applications;
using FluentValidation;

namespace Application.JobApplications.Validators;

public class ChangeApplicationStatusCommandValidator : AbstractValidator<ChangeApplicationStatusCommand>
{
    public ChangeApplicationStatusCommandValidator()
    {
        RuleFor(c => c.JobApplicationId).NotEqual(Guid.Empty);
        RuleFor(c => c.Status)
            .Must(ApplicationStatus.IsValid)
            .WithMessage("Status must be a valid application status.");
        RuleFor(c => c.Comment).MaximumLength(500).When(x => x.Comment != null);
    }
}