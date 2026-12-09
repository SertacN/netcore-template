using FluentValidation;

namespace App.Application.Features.Auth;

/// The password policy for every place a NEW password is chosen. Login does not use it:
/// a password set under an older, looser policy must still be able to sign in.
internal static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128; // hashing is slow on purpose: a megabyte-long "password" would cost CPU

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(MinLength).MaximumLength(MaxLength);
}