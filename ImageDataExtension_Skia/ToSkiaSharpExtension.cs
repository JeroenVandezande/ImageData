using System.Runtime.InteropServices;
using SkiaSharp;

namespace DD42.Graphics;

public static class SkiaSharpExtension
{
    extension(ImageData image)
    {
        public SKBitmap ToSkiaSharp()
        {
            switch (image.Format)
            {
                case ImageFormat.Rgb24:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    CopyRgb24ToRgba32(image, bmp);
                    return bmp;
                }

                case ImageFormat.Bgr24:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    CopyBgr24ToBgra32(image, bmp);
                    return bmp;
                }

                case ImageFormat.Mono8:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Gray8, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    CopyWithStride(image.Pixels.Span, image.Stride, bmp, 1);
                    return bmp;
                }
                
                case ImageFormat.Mono16:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Gray8, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    ConvertMono16ToGray8(image, bmp);
                    return bmp;
                }

                case ImageFormat.Bgr32:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    CopyWithStride(image.Pixels.Span, image.Stride, bmp, 4);
                    return bmp;
                }

                case ImageFormat.Rgb32:
                {
                    var info = new SKImageInfo(image.Width, image.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
                    var bmp = new SKBitmap(info);
                    CopyWithStride(image.Pixels.Span, image.Stride, bmp, 4);
                    return bmp;
                }

                default:
                    throw new NotSupportedException($"Unsupported format: {image.Format}");
            }
        }

        private static void CopyWithStride(ReadOnlySpan<byte> src, int srcStride, SKBitmap dst, int bytesPerPixel)
        {
            int width = dst.Width;
            int height = dst.Height;

            int srcRowBytes = checked(width * bytesPerPixel);
            int dstRowBytes = dst.RowBytes;

            // Skia rowbytes may differ from "width * bpp" due to alignment/padding
            int copyBytesPerRow = Math.Min(srcRowBytes, dstRowBytes);

            unsafe
            {
                byte* dstBase = (byte*)dst.GetPixels().ToPointer();

                // Fast path: tightly packed and matching strides -> one bulk copy
                if (srcStride == dstRowBytes && copyBytesPerRow == dstRowBytes)
                {
                    fixed (byte* srcBase = src)
                    {
                        Buffer.MemoryCopy(srcBase, dstBase, (long)dstRowBytes * height, (long)dstRowBytes * height);
                    }
                    return;
                }

                fixed (byte* srcBase = src)
                {
                    byte* srcRowPtr = srcBase;
                    byte* dstRowPtr = dstBase;

                    for (int y = 0; y < height; y++)
                    {
                        Buffer.MemoryCopy(srcRowPtr, dstRowPtr, copyBytesPerRow, copyBytesPerRow);
                        srcRowPtr += srcStride;
                        dstRowPtr += dstRowBytes;
                    }
                }
            }
        }

        private static void ConvertMono16ToGray8(in ImageData img, SKBitmap dst)
        {
            int width = img.Width;
            int height = img.Height;

            var src = img.Pixels.Span;

            unsafe
            {
                byte* dstBase = (byte*)dst.GetPixels().ToPointer();
                int dstRowBytes = dst.RowBytes;

                for (int y = 0; y < height; y++)
                {
                    // each pixel = 2 bytes (assume little-endian; if this can vary, add a flag)
                    var srcRow = src.Slice(y * img.Stride, width * 2);
                    var dstRow = new Span<byte>(dstBase + (y * dstRowBytes), width);

                    for (int x = 0; x < width; x++)
                    {
                        int i = x * 2;
                        ushort v = (ushort)(srcRow[i] | (srcRow[i + 1] << 8));
                        dstRow[x] = (byte)(v >> 8); // simple high-byte mapping
                    }
                }
            }
        }

        private static void CopyRgb24ToRgba32(in ImageData img, SKBitmap dst)
        {
            int width = img.Width;
            int height = img.Height;

            var src = img.Pixels.Span;
            int srcStride = img.Stride;

            unsafe
            {
                byte* dstBase = (byte*)dst.GetPixels().ToPointer();
                int dstRowBytes = dst.RowBytes;

                for (int y = 0; y < height; y++)
                {
                    var srcRow = src.Slice(y * srcStride, width * 3);
                    var dstRow = new Span<byte>(dstBase + (y * dstRowBytes), width * 4);

                    int si = 0;
                    int di = 0;
                    for (int x = 0; x < width; x++)
                    {
                        byte r = srcRow[si++];
                        byte g = srcRow[si++];
                        byte b = srcRow[si++];

                        dstRow[di++] = r;
                        dstRow[di++] = g;
                        dstRow[di++] = b;
                        dstRow[di++] = 255; // A
                    }
                }
            }
        }

        private static void CopyBgr24ToBgra32(in ImageData img, SKBitmap dst)
        {
            int width = img.Width;
            int height = img.Height;

            var src = img.Pixels.Span;
            int srcStride = img.Stride;

            unsafe
            {
                byte* dstBase = (byte*)dst.GetPixels().ToPointer();
                int dstRowBytes = dst.RowBytes;

                for (int y = 0; y < height; y++)
                {
                    var srcRow = src.Slice(y * srcStride, width * 3);
                    var dstRow = new Span<byte>(dstBase + (y * dstRowBytes), width * 4);

                    int si = 0;
                    int di = 0;
                    for (int x = 0; x < width; x++)
                    {
                        byte b = srcRow[si++];
                        byte g = srcRow[si++];
                        byte r = srcRow[si++];

                        dstRow[di++] = b;
                        dstRow[di++] = g;
                        dstRow[di++] = r;
                        dstRow[di++] = 255; // A
                    }
                }
            }
        }


        private static void ConvertMono32ToGray8(in ImageData img, SKBitmap dst)
        {
            int width = img.Width;
            int height = img.Height;

            var src = img.Pixels.Span;

            unsafe
            {
                byte* dstBase = (byte*)dst.GetPixels().ToPointer();
                int dstRowBytes = dst.RowBytes;

                for (int y = 0; y < height; y++)
                {
                    var srcRow = src.Slice(y * img.Stride, width * 4);
                    var dstRow = new Span<byte>(dstBase + (y * dstRowBytes), width);

                    for (int x = 0; x < width; x++)
                    {
                        int i = x * 4;
                        uint v = (uint)(srcRow[i]
                                      | (srcRow[i + 1] << 8)
                                      | (srcRow[i + 2] << 16)
                                      | (srcRow[i + 3] << 24));
                        dstRow[x] = (byte)(v >> 24); // take top byte (simple mapping)
                    }
                }
            }
        }
    }
}
