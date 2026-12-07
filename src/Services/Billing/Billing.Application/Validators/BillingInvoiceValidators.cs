using Billing.Application.DTOs.Invoices;
using FluentValidation;

namespace Billing.Application.Validators;

public class CreateOrResendPaymentLinkRequestValidator : AbstractValidator<CreateOrResendPaymentLinkRequestDto>
{
    public CreateOrResendPaymentLinkRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => x.InvoiceId.HasValue || (x.MemberId.HasValue && x.PlanId.HasValue))
            .WithMessage("Either InvoiceId or both MemberId and PlanId must be provided.");
    }
}
