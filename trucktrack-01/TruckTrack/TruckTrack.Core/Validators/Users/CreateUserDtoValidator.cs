using FluentValidation;
using TruckTrack.Core.DTOs.Users;

namespace TruckTrack.Core.Validators.Users;

public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(150).WithMessage("Full name must not exceed 150 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(30).WithMessage("Phone number must not exceed 30 characters.");

        RuleFor(x => x.RoleId)
            .GreaterThan(0).WithMessage("A valid role is required.");

        RuleFor(x => x.TemporaryPassword)
            .ApplyStrongPasswordRules("Temporary password");

        When(x => !string.IsNullOrWhiteSpace(x.LicenceNumber), () =>
        {
            RuleFor(x => x.LicenceNumber)
                .MaximumLength(50).WithMessage("Licence number must not exceed 50 characters.");
        });

        When(x => x.LicenceExpiry.HasValue, () =>
        {
            RuleFor(x => x.LicenceExpiry)
                .Must(expiry => expiry!.Value.ToUniversalTime() > DateTime.UtcNow)
                .WithMessage("Licence expiry date must be in the future.");
        });
    }
}