using FluentValidation;

namespace TruckTrack.Core.Validators;

public static class PasswordRuleExtensions
{
    public static IRuleBuilderOptions<T, string> ApplyStrongPasswordRules<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string fieldLabel = "Password")
    {
        return ruleBuilder
            .NotEmpty().WithMessage($"{fieldLabel} is required.")
            .MinimumLength(8).WithMessage($"{fieldLabel} must be at least 8 characters.")
            .Matches("[A-Z]").WithMessage($"{fieldLabel} must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage($"{fieldLabel} must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage($"{fieldLabel} must contain at least one number.")
            .Matches("[^a-zA-Z0-9]").WithMessage($"{fieldLabel} must contain at least one special character.");
    }
}