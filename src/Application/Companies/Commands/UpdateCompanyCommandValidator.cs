using Application.Common.Validation;
using FluentValidation;

namespace Application.Companies.Commands;

public class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEqual(Guid.Empty);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(255)
            .Must(TextValidation.HasNoOuterWhitespaces)
            .WithMessage("Name must not start or end with whitespace.");

        RuleFor(x => x.Website!)
            .MaximumLength(500)
            .Must(UrlValidation.IsAbsoluteHttpUrl)
            .WithMessage("Website must be a valid http or https URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.Website));

        RuleFor(x => x.Notes!)
            .MaximumLength(4000)
            .When(x => x.Notes is not null);
    }
}