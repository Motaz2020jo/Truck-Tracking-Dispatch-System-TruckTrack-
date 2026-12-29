using FluentValidation;
using TruckTrack.Core.DTOs.Trips;

namespace TruckTrack.Core.Validators;

public class RequestPodReuploadValidator : AbstractValidator<RequestPodReuploadDto>
{
    public RequestPodReuploadValidator()
    {
        RuleFor(x => x.Note)
            .MaximumLength(500)
            .WithMessage("Re-upload note cannot exceed 500 characters.");
    }
}