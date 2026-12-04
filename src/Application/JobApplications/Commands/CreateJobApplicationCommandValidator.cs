using Application.Common.Validation;
using Application.JobApplications.Validators;
using FluentValidation;

namespace Application.JobApplications.Commands;

public class CreateJobApplicationCommandValidator : AbstractValidator<CreateJobApplicationCommand>
{
    public CreateJobApplicationCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEqual(Guid.Empty);

        RuleFor(x => x.Title)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(255)
            .Must(TextValidation.HasNoOuterWhitespaces)
            .WithMessage("Title must not start or end with whitespaces");;

        RuleFor(x => x.Description!)
            .MinimumLength(3)
            .MaximumLength(500)
            .When(x => x.Description is not null);

        RuleFor(x => x.AppliedAt)
            .NotEmpty()
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage("Applied date cannot be in the future.");

        RuleFor(x => x.WorkFormat).IsInEnum().When(x => x.WorkFormat.HasValue);
        RuleFor(x => x.EmploymentType).IsInEnum().When(x => x.EmploymentType.HasValue);

        RuleFor(x => x.Attributes!)
            .SetValidator(new ApplicationAttributesValidator())
            .When(x => x.Attributes is not null);

        RuleFor(x => x.SkillIds)
            .NotEmpty()
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Skill ids must not contain duplicates.");

        RuleForEach(x => x.SkillIds).NotEqual(Guid.Empty);
    }
}

