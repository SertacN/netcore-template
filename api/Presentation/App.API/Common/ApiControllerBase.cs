using App.Application.Common.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Common;

/// Every controller inherits this: it gets the mediator and the caller's id.
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    private ISender? _sender;

    protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    protected Guid CurrentUserId => User.GetUserId();
}