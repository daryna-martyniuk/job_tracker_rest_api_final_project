using Application.Common.Validation;
using Application.JobApplications.Commands;
using Application.JobApplications.Validators;
using Domain.Applications;
using FluentValidation;

namespace Application.JobApplications.Validators;

public class UpdateJobApplicationCommandValidator : AbstractValidator<UpdateJobApplicationCommand>
{
    public UpdateJobApplicationCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);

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

        RuleFor(x => x.WorkFormat)
            .Must(WorkFormat.IsValid)
            .When(x => x.WorkFormat is not null)
            .WithMessage("Work format must be Remote, Hybrid, or Office.");
        RuleFor(x => x.EmploymentType)
            .Must(EmploymentType.IsValid)
            .When(x => x.EmploymentType is not null)
            .WithMessage("Employment type must be FullTime, PartTime, Internship, Freelance, or Contract.");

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