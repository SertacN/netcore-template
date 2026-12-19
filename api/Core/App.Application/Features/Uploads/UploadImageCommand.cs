using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using FluentValidation;

namespace App.Application.Features.Uploads;

public static class UploadLimits
{
    public const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB
}

public sealed record UploadImageCommand(Guid UserId, Stream Content, long Length) : IRequest<UploadResult>;

public sealed record UploadResult(string Url);

internal sealed class UploadImageValidator : AbstractValidator<UploadImageCommand>
{
    public UploadImageValidator() =>
        RuleFor(x => x.Length).GreaterThan(0).LessThanOrEqualTo(UploadLimits.MaxImageBytes);
}

internal sealed class UploadImageHandler(IImageProcessor images, IFileStorage storage)
    : IRequestHandler<UploadImageCommand, UploadResult>
{
    public async Task<UploadResult> Handle(UploadImageCommand request, CancellationToken ct)
    {
        var webp = await images.ToWebpAsync(request.Content, ct);

        // The user's id is the folder: a user can only ever delete files under their own id.
        var url = await storage.SaveAsync(request.UserId.ToString(), "image", "webp", webp, ct);
        return new UploadResult(url);
    }
}