using FluentValidation;
using TruckTrack.Core.DTOs.Alerts;

namespace TruckTrack.Core.Validators
{
    public class ResolveAlertRequestValidator : AbstractValidator<ResolveAlertRequestDto>
    {
        public ResolveAlertRequestValidator()
        {
            RuleFor(a => a.Note).NotEmpty()
                .WithMessage("Resolution note is required.")
                .Must(note => !string.IsNullOrWhiteSpace(note))
                .WithMessage("Resolution note cannot contain only whitespace.")
                .MaximumLength(500)
                .WithMessage("Resolution note must not exceed 500 characters.");
        }
    }
}
