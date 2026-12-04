namespace App.Application.Common.Abstractions;

/// Links into the client app. A mailed link opens the frontend, which then calls the API.
public interface IFrontendLinks
{
    string VerifyEmail(string token);
    string ResetPassword(string token);
    string ReactivateAccount(string token);
}