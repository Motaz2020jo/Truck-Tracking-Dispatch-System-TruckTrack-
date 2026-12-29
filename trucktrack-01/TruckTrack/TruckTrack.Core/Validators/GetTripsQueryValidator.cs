using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class GetTripsQueryValidator : AbstractValidator<GetTripsQueryDto>
{
    private static readonly string[] AllowedSortFields =
    {
        "reference",
        "customername",
        "plannedstart",
        "expectedarrival",
        "status"
    };

    public GetTripsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("PageNumber must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.Status)
            .IsInEnum()
            .When(x => x.Status.HasValue)
            .WithMessage("Invalid trip status value.");

        RuleFor(x => x.CustomerId)
            .GreaterThan(0)
            .When(x => x.CustomerId.HasValue)
            .WithMessage("CustomerId must be greater than 0.");

        RuleFor(x => x.DriverId)
            .GreaterThan(0)
            .When(x => x.DriverId.HasValue)
            .WithMessage("DriverId must be greater than 0.");

        RuleFor(x => x.TruckId)
            .GreaterThan(0)
            .When(x => x.TruckId.HasValue)
            .WithMessage("TruckId must be greater than 0.");

        RuleFor(x => x.ToDate)
            .GreaterThanOrEqualTo(x => x.FromDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("ToDate must be greater than or equal to FromDate.");

        RuleFor(x => x.SortBy)
            .Must(field => !string.IsNullOrWhiteSpace(field) &&
                           AllowedSortFields.Contains(field.Trim().ToLowerInvariant()))
            .WithMessage($"SortBy must be one of: {string.Join(", ", AllowedSortFields)}.");

        RuleFor(x => x.SortDirection)
            .Must(dir => !string.IsNullOrWhiteSpace(dir) &&
                         (dir.Equals("asc", StringComparison.OrdinalIgnoreCase) ||
                          dir.Equals("desc", StringComparison.OrdinalIgnoreCase)))
            .WithMessage("SortDirection must be either 'asc' or 'desc'.");
    }
}