using App.Application.Common.Abstractions;
using App.Application.Common.Languages;

namespace App.API.Common;

internal sealed class HttpRequestLanguage(IHttpContextAccessor accessor) : IRequestLanguage
{
    public string? Current
    {
        get
        {
            var request = accessor.HttpContext?.Request;
            if (request is null)
                return null;

            // "tr-TR,tr;q=0.9,en;q=0.8": the most preferred tag that is a real language wins ("*" is not).
            var tag = request.GetTypedHeaders().AcceptLanguage
                .OrderByDescending(l => l.Quality ?? 1)
                .Select(l => l.Value.Value)
                .FirstOrDefault(LanguageTags.IsValid);
            return tag is null ? null : LanguageTags.Normalize(tag);
        }
    }
}