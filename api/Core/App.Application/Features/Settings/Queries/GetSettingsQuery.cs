using App.Application.Common.Messaging;
using App.Domain.Users;

namespace App.Application.Features.Settings.Queries;

public sealed record GetSettingsQuery(Guid UserId) : IRequest<UserSettingsDto>;

/// A user who never saved settings has no row yet: they get the empty defaults, and no row is created.
internal sealed class GetSettingsHandler(IUserSettingsRepository settings)
    : IRequestHandler<GetSettingsQuery, UserSettingsDto>
{
    public async Task<UserSettingsDto> Handle(GetSettingsQuery request, CancellationToken ct)
    {
        var row = await settings.GetByUserIdAsync(request.UserId, ct) ?? new UserSettings { UserId = request.UserId };
        return UserSettingsDto.From(row);
    }
}