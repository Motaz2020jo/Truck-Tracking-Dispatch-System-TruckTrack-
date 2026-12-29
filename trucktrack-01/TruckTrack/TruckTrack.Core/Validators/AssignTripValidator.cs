using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class AssignTripValidator : AbstractValidator<AssignTripRequestDto>
{
    public AssignTripValidator()
    {
        RuleFor(x => x.TruckId)
            .GreaterThan(0).WithMessage("A valid TruckId is required.");

        RuleFor(x => x.DriverId)
            .GreaterThan(0).WithMessage("A valid DriverId is required.");
    }
}