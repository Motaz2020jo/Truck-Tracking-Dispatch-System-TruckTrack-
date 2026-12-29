using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class CancelTripValidator : AbstractValidator<CancelTripRequestDto>
{
    public CancelTripValidator()
    {
        RuleFor(x => x.CancelReason)
            .NotEmpty().WithMessage("Cancel reason is required.")
            .MaximumLength(500).WithMessage("Cancel reason must not exceed 500 characters.");
    }
}