namespace App.Domain.Users;

public enum UserTokenPurpose
{
    EmailVerification,
    PasswordReset,
    AccountReactivation,
}