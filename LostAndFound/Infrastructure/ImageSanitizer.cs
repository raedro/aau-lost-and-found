using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace LostAndFound.Infrastructure
{
    /// <summary>
    /// Re-encodes every uploaded photo before it is stored:
    ///  - removes EXIF metadata (phone photos carry the GPS location where they were taken),
    ///  - applies the EXIF rotation first so phone photos are not shown sideways,
    ///  - shrinks very large photos so pages load fast,
    ///  - guarantees the stored file is a plain JPEG/PNG and nothing else.
    /// </summary>
    public static class ImageSanitizer
    {
        private const int MaxSide        = 1600;
        private const int OrientationTag = 0x0112;
        private const long JpegQuality   = 85L;

        public static MemoryStream Process(Stream input, bool asPng)
        {
            input.Position = 0;
            using (var source = Image.FromStream(input, useEmbeddedColorManagement: false, validateImageData: true))
            {
                ApplyOrientation(source);

                double scale = Math.Min(1.0, (double)MaxSide / Math.Max(source.Width, source.Height));
                int w = Math.Max(1, (int)Math.Round(source.Width  * scale));
                int h = Math.Max(1, (int)Math.Round(source.Height * scale));

                // Drawing onto a fresh bitmap copies only pixels, never metadata.
                using (var clean = new Bitmap(w, h, asPng ? PixelFormat.Format32bppArgb : PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(clean))
                    {
                        if (!asPng) g.Clear(Color.White);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode     = SmoothingMode.HighQuality;
                        g.PixelOffsetMode   = PixelOffsetMode.HighQuality;
                        g.DrawImage(source, 0, 0, w, h);
                    }

                    var output = new MemoryStream();
                    if (asPng)
                    {
                        clean.Save(output, ImageFormat.Png);
                    }
                    else
                    {
                        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                        using (var p = new EncoderParameters(1))
                        {
                            p.Param[0] = new EncoderParameter(Encoder.Quality, JpegQuality);
                            clean.Save(output, codec, p);
                        }
                    }
                    output.Position = 0;
                    return output;
                }
            }
        }

        private static void ApplyOrientation(Image img)
        {
            if (!img.PropertyIdList.Contains(OrientationTag)) return;

            var value = img.GetPropertyItem(OrientationTag).Value;
            if (value == null || value.Length == 0) return;

            switch (value[0])
            {
                case 2: img.RotateFlip(RotateFlipType.RotateNoneFlipX);  break;
                case 3: img.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                case 4: img.RotateFlip(RotateFlipType.Rotate180FlipX);    break;
                case 5: img.RotateFlip(RotateFlipType.Rotate90FlipX);     break;
                case 6: img.RotateFlip(RotateFlipType.Rotate90FlipNone);  break;
                case 7: img.RotateFlip(RotateFlipType.Rotate270FlipX);    break;
                case 8: img.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
            }
        }
    }
}
