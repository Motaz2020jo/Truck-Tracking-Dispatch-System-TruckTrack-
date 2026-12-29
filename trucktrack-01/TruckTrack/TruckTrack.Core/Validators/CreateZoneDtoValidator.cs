using FluentValidation;
using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Validators.Zones
{
    // Validate zone creation payload and enforce customer association rules by zone type
    public class CreateZoneDtoValidator : AbstractValidator<CreateZoneDto>
    {
        public CreateZoneDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Zone name is required.")
                .MaximumLength(150).WithMessage("Zone name must not exceed 150 characters.");

            RuleFor(x => x.Type)
                .IsInEnum().WithMessage("Invalid zone type value.");

            // Delivery zones require a customer, while non-delivery zones must not have one
            RuleFor(x => x.CustomerId)
                .NotNull().WithMessage("CustomerId is required for Delivery zones.")
                .When(x => x.Type == ZoneType.Delivery);

            RuleFor(x => x.CustomerId)
                .Null().WithMessage("CustomerId must be null for non-Delivery zones.")
                .When(x => x.Type != ZoneType.Delivery);

            RuleFor(x => x.Latitude)
                .InclusiveBetween(-90, 90).WithMessage("Latitude must be between -90 and 90.");

            RuleFor(x => x.Longitude)
                .InclusiveBetween(-180, 180).WithMessage("Longitude must be between -180 and 180.");

            RuleFor(x => x.RadiusMeters)
                .GreaterThan(0).WithMessage("Radius must be greater than 0 meters.");
            RuleFor(x => x.CustomerId)
                .NotNull()
                .GreaterThan(0)
                .When(x => x.Type == ZoneType.Delivery)
                .WithMessage("CustomerId is required and must be greater than zero when zone type is Delivery.");

            RuleFor(x => x.CustomerId)
                .Null()
                .When(x => x.Type != ZoneType.Delivery)
                .WithMessage("CustomerId must be null when zone type is not Delivery.");
        }
    }
}