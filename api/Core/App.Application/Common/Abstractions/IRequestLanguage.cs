namespace App.Application.Common.Abstractions;

/// The language the client asked for in this request (its Accept-Language header), normalized.
/// Null outside a request, or when the header names no real language.
public interface IRequestLanguage
{
    string? Current { get; }
}