using App.Application.Common.Models;
using Microsoft.AspNetCore.SignalR;

namespace App.API.Realtime;

/// Tells SignalR which user a connection belongs to, so Clients.User(id) reaches all their tabs.
internal sealed class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirst(AppClaims.Subject)?.Value;
}