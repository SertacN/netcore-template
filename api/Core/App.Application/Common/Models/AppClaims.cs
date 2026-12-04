namespace App.Application.Common.Models;

/// The claim names inside our JWTs. One place, so issuer and reader never disagree.
public static class AppClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string TokenType = "token_type";
    public const string TokenId = "jti";
    public const string Guest = "guest"; // "true" in a guest's access token; absent otherwise
}