using FluentValidation;
using TruckTrack.Core.DTOs.Auth;

namespace TruckTrack.Core.Validators.Auth;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequestDto>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.")
            .MaximumLength(256).WithMessage("Reset token is invalid.");

        RuleFor(x => x.NewPassword)
            .ApplyStrongPasswordRules("New password");
    }
}