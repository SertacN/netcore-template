namespace App.Application.Common.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    /// Takes the same time whether or not a hash is given, so a login for an
    /// unknown e-mail cannot be told apart from a wrong password by timing.
    bool Verify(string password, string? hash);
}