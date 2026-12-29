using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class CreateTripValidator : AbstractValidator<CreateTripRequestDto>
{
    public CreateTripValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty().WithMessage("Trip reference is required.")
            .MaximumLength(50).WithMessage("Trip reference must not exceed 50 characters.");

        RuleFor(x => x.CustomerId)
            .GreaterThan(0).WithMessage("A valid CustomerId is required.");

        RuleFor(x => x.CustomerEmail)
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail))
            .WithMessage("Invalid customer email format.");

        RuleFor(x => x.PlannedStart)
            .NotEmpty().WithMessage("Planned start time is required.");

        RuleFor(x => x.ExpectedArrival)
            .GreaterThan(x => x.PlannedStart)
            .WithMessage("Expected arrival time must be after the planned start time.");

        RuleFor(x => x.Stops)
            .NotEmpty().WithMessage("At least one stop is required.");

        RuleFor(x => x.Stops)
            .Must(stops => stops.Select(s => s.Sequence).Distinct().Count() == stops.Count)
            .When(x => x.Stops != null && x.Stops.Any())
            .WithMessage("Stop sequences must be unique.");

        RuleForEach(x => x.Stops).ChildRules(stop =>
        {
            stop.RuleFor(s => s.ZoneId).GreaterThan(0).WithMessage("Invalid ZoneId.");
            stop.RuleFor(s => s.Sequence).GreaterThan(0).WithMessage("Stop sequence must be greater than 0.");
        });
    }
}