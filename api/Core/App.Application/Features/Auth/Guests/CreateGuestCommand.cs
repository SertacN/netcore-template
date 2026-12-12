using App.Application.Common.Messaging;
using App.Domain.Users;

namespace App.Application.Features.Auth.Guests;

public sealed record CreateGuestCommand : IRequest<AuthSession>;

/// First launch: an account with no identity, so the user can start at once.
internal sealed class CreateGuestHandler(IUserRepository users, SessionIssuer sessions)
    : IRequestHandler<CreateGuestCommand, AuthSession>
{
    public async Task<AuthSession> Handle(CreateGuestCommand request, CancellationToken ct)
    {
        var guest = new User { IsGuest = true };
        users.Add(guest);
        return await sessions.IssueAsync(guest, Guid.CreateVersion7(), ct); // also saves the guest
    }
}