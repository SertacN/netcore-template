using System.Security.Claims;
using App.Application.Common.Exceptions;
using App.Application.Common.Models;

namespace App.API.Common;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst(AppClaims.Subject)?.Value, out var id)
            ? id
            : throw new UnauthorizedException("unauthorized");
}