using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace App.API.Realtime;

/// One authenticated hub. The server pushes; clients only listen (for now).
[Authorize]
public sealed class AppHub : Hub
{
    public const string Path = "/api/hubs/app";
}