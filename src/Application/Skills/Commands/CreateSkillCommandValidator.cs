using Application.Common.Validation;
using FluentValidation;

namespace Application.Skills.Commands;

public class CreateSkillCommandValidator : AbstractValidator<CreateSkillCommand>
{
    public CreateSkillCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(255).Must(TextValidation.HasNoOuterWhitespaces)
            .WithMessage("Name must not start or end with whitespaces");;
    }
}