using App.Application.Common.Abstractions;
using App.Application.Common.Languages;
using App.Application.Common.Messaging;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Settings.Commands;

/// PUT semantics: the whole settings form, every time. null = "not chosen" (clears a previous choice).
public sealed record UpdateSettingsCommand(Guid UserId, string? TimeZone, string? Language, bool EmailNotifications)
    : IRequest<UserSettingsDto>;

internal sealed class UpdateSettingsValidator : AbstractValidator<UpdateSettingsCommand>
{
    public UpdateSettingsValidator()
    {
        // IANA ids ("Europe/Istanbul"): .NET knows them on Linux, macOS and Windows alike.
        RuleFor(x => x.TimeZone)
            .MaximumLength(UserSettings.TimeZoneMaxLength)
            .Must(tz => TimeZoneInfo.TryFindSystemTimeZoneById(tz!, out _))
            .When(x => x.TimeZone is not null);
        // WHICH languages are offered is the frontend's decision; here we only refuse what is not a language.
        RuleFor(x => x.Language)
            .NotEmpty().MaximumLength(UserSettings.LanguageMaxLength).Must(LanguageTags.IsValid)
            .When(x => x.Language is not null);
    }
}

internal sealed class UpdateSettingsHandler(IUserSettingsRepository settings, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSettingsCommand, UserSettingsDto>
{
    public async Task<UserSettingsDto> Handle(UpdateSettingsCommand request, CancellationToken ct)
    {
        // Created on the first save. The unique index on UserId keeps it one row per user.
        var row = await settings.GetByUserIdAsync(request.UserId, ct);
        if (row is null)
        {
            row = new UserSettings { UserId = request.UserId };
            settings.Add(row);
        }

        row.TimeZone = request.TimeZone;
        // Canonical casing: "EN-gb" is stored as "en-GB", "TR" as "tr".
        row.Language = request.Language is null ? null : LanguageTags.Normalize(request.Language);
        row.EmailNotifications = request.EmailNotifications;

        await unitOfWork.SaveChangesAsync(ct);
        return UserSettingsDto.From(row);
    }
}