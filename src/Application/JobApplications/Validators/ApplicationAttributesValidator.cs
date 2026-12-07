using Application.Common.Validation;
using Application.JobApplications.Commands;
using Domain.Applications;
using FluentValidation;

namespace Application.JobApplications.Validators;

public class ApplicationAttributesValidator : AbstractValidator<ApplicationAttributesCommandModel>
{
    public ApplicationAttributesValidator()
    {
        RuleFor(x => x.SalaryMin).GreaterThanOrEqualTo(0).When(x => x.SalaryMin.HasValue);
        RuleFor(x => x.SalaryMax).GreaterThanOrEqualTo(0).When(x => x.SalaryMax.HasValue);
        
        RuleFor(x => x)
            .Must(x => x.SalaryMax >= x.SalaryMin)
            .WithMessage("Maximum salary must be greater than or equal to minimum salary.")
            .When(x => x.SalaryMax.HasValue && x.SalaryMin.HasValue);
        
        RuleFor(x => x.Currency)
            .NotNull()
            .WithMessage("Currency is required when salary is specified.")
            .When(x => x.SalaryMin.HasValue || x.SalaryMax.HasValue);
        
        RuleFor(x => x.Currency)
            .Must(Currency.IsValid)
            .When(x => x.Currency is not null)
            .WithMessage("Currency must be USD, EUR, or UAH.");

        RuleFor(x => x.Location).MaximumLength(255);
        RuleFor(x => x.Source).MaximumLength(100);
        
        RuleFor(x => x.VacancyUrl!)
            .MaximumLength(1000)
            .Must(UrlValidation.IsAbsoluteHttpUrl)
            .WithMessage("Vacancy URL must be a valid http or https URL.")
            .When(x => !string.IsNullOrEmpty(x.VacancyUrl));
        
        RuleFor(x => x.Priority).InclusiveBetween(1, 5).When(x => x.Priority.HasValue);
    }
}