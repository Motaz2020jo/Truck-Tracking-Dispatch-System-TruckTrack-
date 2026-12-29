using FluentValidation;
using TruckTrack.Core.DTOs.Trucks;

namespace TruckTrack.Core.Validators.Trucks
{
    public class CreateTruckDtoValidator : AbstractValidator<CreateTruckDto>
    {
        public CreateTruckDtoValidator()
        {
            RuleFor(x => x.PlateNumber)
                .NotEmpty().WithMessage("Plate number is required.")
                .MaximumLength(30).WithMessage("Plate number must not exceed 30 characters.");

            RuleFor(x => x.Model)
                .NotEmpty().WithMessage("Truck model is required.")
                .MaximumLength(100).WithMessage("Truck model must not exceed 100 characters.");

            RuleFor(x => x.CapacityTons)
                .GreaterThan(0).WithMessage("Capacity must be greater than 0 tons.")
                .LessThanOrEqualTo(200).WithMessage("Capacity must not exceed 200 tons.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Invalid truck status value.");
        }
    }
}