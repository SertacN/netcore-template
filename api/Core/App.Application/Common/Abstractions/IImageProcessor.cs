namespace App.Application.Common.Abstractions;

public interface IImageProcessor
{
    /// Decodes, fixes the orientation, downsizes and re-encodes as WebP.
    /// Throws BadRequestException("invalid_image") when the bytes are not an image.
    Task<byte[]> ToWebpAsync(Stream input, CancellationToken ct);
}