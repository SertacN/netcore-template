using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Auth.Profile;

public sealed record GetMeQuery(Guid UserId) : IRequest<UserDto>;

internal sealed class GetMeHandler(IUserRepository users) : IRequestHandler<GetMeQuery, UserDto>
{
    public async Task<UserDto> Handle(GetMeQuery request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UnauthorizedException("unauthorized");
        return UserDto.From(user);
    }
}