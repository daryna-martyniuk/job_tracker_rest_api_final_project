using FluentValidation;

namespace Application.Skills.Commands;

public class CreateSkillCommandValidator : AbstractValidator<CreateSkillCommand>
{
    public CreateSkillCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(255);
    }
}