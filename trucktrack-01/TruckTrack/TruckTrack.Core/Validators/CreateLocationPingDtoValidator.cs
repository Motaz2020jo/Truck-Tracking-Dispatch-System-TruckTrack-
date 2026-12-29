using FluentValidation;
using TruckTrack.Core.DTOs.LocationPings;

namespace TruckTrack.Core.Validators
{
    public class CreateLocationPingDtoValidator : AbstractValidator<CreateLocationPingDto>
    {
        public CreateLocationPingDtoValidator()
        {
            RuleFor(x => x.Latitude)
                .InclusiveBetween(-90, 90)
                .WithMessage("Latitude must be between -90 and 90.");

            RuleFor(x => x.Longitude)
                .InclusiveBetween(-180, 180)
                .WithMessage("Longitude must be between -180 and 180.");

            RuleFor(x => x.SpeedKmh)
                .GreaterThanOrEqualTo(0)
                .WithMessage("Speed cannot be negative.");

            RuleFor(x => x)
                .Must(x => double.IsFinite(x.Latitude) && double.IsFinite(x.Longitude) && double.IsFinite(x.SpeedKmh))
                .WithMessage("GPS values must be valid finite numbers.");
        }
    }
}
