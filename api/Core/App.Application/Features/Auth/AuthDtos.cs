using App.Domain.Users;

namespace App.Application.Features.Auth;

/// The only shape a user leaves the API in: the password hash cannot escape through it.
/// HasPassword only says whether one exists: the app shows "set a password" or "change password".
/// IsGuest: the app shows "sign in to keep your data" instead of a profile.
public sealed record UserDto(
    Guid Id,
    string? Email,
    string? Name,
    string? Surname,
    string? Phone,
    string Role,
    bool IsGuest,
    bool EmailVerified,
    bool HasPassword,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static UserDto From(User user) =>
        new(user.Id, user.Email, user.Name, user.Surname, user.Phone, user.Role.ToClaimValue(), user.IsGuest,
            user.EmailVerifiedAt is not null, user.PasswordHash is not null, user.CreatedAt, user.UpdatedAt);
}

public sealed record AuthSession(UserDto User, string AccessToken, string RefreshToken);