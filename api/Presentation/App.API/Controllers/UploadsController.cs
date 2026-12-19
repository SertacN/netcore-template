using App.API.Common;
using App.Application.Features.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace App.API.Controllers;

[Authorize]
[Route("api/v1/uploads")]
public sealed class UploadsController : ApiControllerBase
{
    /// The returned URL is not tied to any row yet: the client saves it into a field
    /// (e.g. Reminder.ImageUrl). Files never referenced stay on disk; add a cleanup job if that matters.
    [HttpPost("image")]
    [EnableRateLimiting(RateLimitPolicies.Uploads)] // megabytes + CPU per call: tighter than the default
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(UploadLimits.MaxImageBytes + 64 * 1024)] // the file + the multipart envelope
    [ProducesResponseType<UploadResult>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UploadResult>> UploadImage(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var result = await Sender.Send(new UploadImageCommand(CurrentUserId, stream, file.Length), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}