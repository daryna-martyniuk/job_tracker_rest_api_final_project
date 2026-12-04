using Application.Common.Validation;
using FluentValidation;

namespace Application.Companies.Commands;

public class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(255)
            .Must(TextValidation.HasNoOuterWhitespaces)
            .WithMessage("Title must not start or end with whitespaces");
        
        RuleFor(x => x.Website!)
            .MaximumLength(500)
            .Must(UrlValidation.IsAbsoluteHttpUrl)
            .WithMessage("Website must be a valid http or https URL.")
            .When(x => !string.IsNullOrEmpty(x.Website));
        
        RuleFor(x => x.Notes!)
            .MaximumLength(4000)
            .When(x => x.Notes != null);
    }
}