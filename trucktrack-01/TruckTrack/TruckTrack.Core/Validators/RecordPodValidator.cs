using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class RecordPodValidator : AbstractValidator<RecordPodRequestDto>
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    public RecordPodValidator()
    {
        RuleFor(x => x.ReceiverName)
            .NotEmpty().WithMessage("Receiver name is required.")
            .MaximumLength(150).WithMessage("Receiver name must not exceed 150 characters.");

        RuleFor(x => x.Photo)
            .NotNull().WithMessage("Proof of delivery photo is required.")
            .Must(file => file is { Length: > 0 })
            .WithMessage("Proof of delivery photo cannot be empty.")
            .Must(file => file is null || file.Length <= MaxFileSizeBytes)
            .WithMessage("Proof of delivery photo must not exceed 5 MB.")
            .Must(file => file is null || AllowedExtensions.Contains(
                Path.GetExtension(file.FileName).ToLowerInvariant()))
            .WithMessage("Only .jpg, .jpeg, .png, and .webp images are allowed.");
    }
}