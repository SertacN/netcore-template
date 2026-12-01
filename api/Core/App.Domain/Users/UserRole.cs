namespace App.Domain.Users;

public enum UserRole
{
    User,
    Admin,
}

/// Role names as they appear in the JWT and in [Authorize(Roles = ...)].
public static class Roles
{
    public const string Admin = "ADMIN";
    public const string User = "USER";

    public static string ToClaimValue(this UserRole role) => role switch
    {
        UserRole.Admin => Admin,
        _ => User,
    };
}
