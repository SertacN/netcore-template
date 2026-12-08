using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using SkiaSharp;

namespace App.Infrastructure.Images;

internal sealed class SkiaImageProcessor : IImageProcessor
{
    private const int MaxDimension = 2048;
    private const long MaxPixels = 40_000_000; // guards against "decompression bomb" files
    private const int Quality = 80;

    public async Task<byte[]> ToWebpAsync(Stream input, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        // If Skia cannot decode it, it is not an image, whatever its file name claims.
        using var codec = SKCodec.Create(buffer) ?? throw new BadRequestException("invalid_image");
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
            throw new BadRequestException("image_too_large");

        var decoded = SKBitmap.Decode(codec) ?? throw new BadRequestException("invalid_image");
        using var bitmap = Downscale(ApplyOrientation(decoded, codec.EncodedOrigin));

        // Re-encoding drops EXIF metadata, including the GPS location of a phone photo.
        using var data = bitmap.Encode(SKEncodedImageFormat.Webp, Quality)
                         ?? throw new BadRequestException("invalid_image");
        return data.ToArray();
    }

    // Phones save photos sideways and record the rotation in EXIF. Apply it before
    // re-encoding, or the WebP comes out rotated. (Mirrored orientations are rare and skipped.)
    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        var (width, height, degrees) = origin switch
        {
            SKEncodedOrigin.BottomRight => (source.Width, source.Height, 180),
            SKEncodedOrigin.RightTop => (source.Height, source.Width, 90),
            SKEncodedOrigin.LeftBottom => (source.Height, source.Width, 270),
            _ => (0, 0, 0),
        };
        if (degrees == 0)
            return source;

        var rotated = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(rotated))
        {
            canvas.Translate(width / 2f, height / 2f);
            canvas.RotateDegrees(degrees);
            canvas.Translate(-source.Width / 2f, -source.Height / 2f);
            // A quarter turn maps pixels one to one: no smoothing needed.
            canvas.DrawBitmap(source, 0, 0, SKSamplingOptions.Default);
        }

        source.Dispose();
        return rotated;
    }

    private static SKBitmap Downscale(SKBitmap source)
    {
        var scale = (double)MaxDimension / Math.Max(source.Width, source.Height);
        if (scale >= 1)
            return source;

        var info = new SKImageInfo((int)(source.Width * scale), (int)(source.Height * scale));
        var resized = source.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                      ?? throw new BadRequestException("invalid_image");

        source.Dispose();
        return resized;
    }
}