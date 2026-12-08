using Application.JobApplications.Commands;
using FluentValidation;

namespace Application.JobApplications.Validators;

public class DeleteJobApplicationCommandValidator : AbstractValidator<DeleteJobApplicationCommand>
{
    public DeleteJobApplicationCommandValidator()
    {
        RuleFor(x => x.JobApplicationId).NotEqual(Guid.Empty);
    }
}