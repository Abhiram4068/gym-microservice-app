using System.Collections.Generic;
using Billing.Application.DTOs.Plans;
using FluentValidation;

namespace Billing.Application.Validators;

internal static class PlanValidationRules
{
    public static void ApplyPerksRules<T>(IRuleBuilderInitial<T, List<string>?> ruleBuilder)
    {
        ruleBuilder
            .Must(perks => perks == null || perks.Count <= 15)
            .WithMessage("A plan can have at most 15 perks.");
    }

    public static void ApplyPerkItemRules<T>(IRuleBuilderInitialCollection<T, string> ruleBuilder)
    {
        ruleBuilder
            .MaximumLength(160).WithMessage("Each perk must not exceed 160 characters.");
    }
}

public class CreateMembershipPlanRequestValidator : AbstractValidator<CreateMembershipPlanRequestDto>
{
    public CreateMembershipPlanRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Plan name is required.")
            .MaximumLength(120).WithMessage("Plan name must not exceed 120 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        PlanValidationRules.ApplyPerksRules(RuleFor(x => x.Perks));
        RuleForEach(x => x.Perks).MaximumLength(160)
            .WithMessage("Each perk must not exceed 160 characters.")
            .When(x => x.Perks != null);

        RuleFor(x => x.DurationValue)
            .GreaterThan(0).WithMessage("Duration value must be greater than 0.")
            .LessThanOrEqualTo(3650).WithMessage("Duration value is out of range.");

        RuleFor(x => x.DurationUnit)
            .IsInEnum().WithMessage("A valid duration unit (Days, Months, or Years) is required.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0.")
            .LessThanOrEqualTo(10000000m).WithMessage("Price exceeds the allowed maximum.");
    }
}

public class UpdateMembershipPlanRequestValidator : AbstractValidator<UpdateMembershipPlanRequestDto>
{
    public UpdateMembershipPlanRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Plan name is required.")
            .MaximumLength(120).WithMessage("Plan name must not exceed 120 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));

        PlanValidationRules.ApplyPerksRules(RuleFor(x => x.Perks));
        RuleForEach(x => x.Perks).MaximumLength(160)
            .WithMessage("Each perk must not exceed 160 characters.")
            .When(x => x.Perks != null);

        RuleFor(x => x.DurationValue)
            .GreaterThan(0).WithMessage("Duration value must be greater than 0.")
            .LessThanOrEqualTo(3650).WithMessage("Duration value is out of range.");

        RuleFor(x => x.DurationUnit)
            .IsInEnum().WithMessage("A valid duration unit (Days, Months, or Years) is required.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0.")
            .LessThanOrEqualTo(10000000m).WithMessage("Price exceeds the allowed maximum.");
    }
}
