using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WPFLiquidGlass.Materials;

internal static class BackdropBitmap
{
    internal static BitmapSource Capture(Visual source, Rect sourceBounds, Rect targetBounds, DpiScale dpi)
    {
        var brush = new VisualBrush(source)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = sourceBounds,
            Viewport = targetBounds,
            Stretch = Stretch.Fill
        };
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
            context.DrawRectangle(brush, null, targetBounds);

        // Keep capture memory bounded for large controls and high DPI.
        double width = targetBounds.Width * dpi.DpiScaleX;
        double height = targetBounds.Height * dpi.DpiScaleY;
        double scale = Math.Min(1, 2048 / Math.Max(width, height));
        int pixelWidth = Math.Max(1, (int)Math.Ceiling(width * scale));
        int pixelHeight = Math.Max(1, (int)Math.Ceiling(height * scale));
        var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight,
            96 * pixelWidth / targetBounds.Width, 96 * pixelHeight / targetBounds.Height, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }

    internal static BitmapSource Blur(BitmapSource source, double radius)
    {
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        int stride = width * 4;
        var sourcePixels = new byte[stride * height];
        source.CopyPixels(sourcePixels, stride, 0);

        float[] horizontalKernel = CreateGaussianKernel(Math.Min(radius * source.DpiX / 96, 20));
        float[] verticalKernel = CreateGaussianKernel(Math.Min(radius * source.DpiY / 96, 20));
        int horizontalRadius = horizontalKernel.Length / 2;
        int verticalRadius = verticalKernel.Length / 2;
        var horizontalPixels = new float[sourcePixels.Length];
        var blurredPixels = new byte[sourcePixels.Length];

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                int destination = (y * width + x) * 4;
                for (int offset = -horizontalRadius; offset <= horizontalRadius; offset++)
                {
                    int sampleX = Math.Clamp(x + offset, 0, width - 1);
                    int sample = (y * width + sampleX) * 4;
                    float weight = horizontalKernel[offset + horizontalRadius];
                    for (int channel = 0; channel < 4; channel++)
                        horizontalPixels[destination + channel] += sourcePixels[sample + channel] * weight;
                }
            }
        });

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                int destination = (y * width + x) * 4;
                for (int channel = 0; channel < 4; channel++)
                {
                    float sum = 0;
                    for (int offset = -verticalRadius; offset <= verticalRadius; offset++)
                    {
                        int sampleY = Math.Clamp(y + offset, 0, height - 1);
                        int sample = (sampleY * width + x) * 4 + channel;
                        sum += horizontalPixels[sample] * verticalKernel[offset + verticalRadius];
                    }

                    blurredPixels[destination + channel] = (byte)Math.Clamp((int)Math.Round(sum), 0, 255);
                }
            }
        });

        var result = BitmapSource.Create(
            width,
            height,
            source.DpiX,
            source.DpiY,
            PixelFormats.Pbgra32,
            null,
            blurredPixels,
            stride);
        result.Freeze();
        return result;
    }

    private static float[] CreateGaussianKernel(double sigma)
    {
        if (sigma < 0.01)
            return new[] { 1f };

        int radius = Math.Max(1, (int)Math.Ceiling(sigma * 3));
        var kernel = new float[radius * 2 + 1];
        double total = 0;
        for (int i = -radius; i <= radius; i++)
        {
            double weight = Math.Exp(-(i * i) / (2 * sigma * sigma));
            kernel[i + radius] = (float)weight;
            total += weight;
        }

        for (int i = 0; i < kernel.Length; i++)
            kernel[i] /= (float)total;
        return kernel;
    }
}
