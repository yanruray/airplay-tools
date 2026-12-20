using System;
using System.Drawing;

namespace AirPlayTools.Video;

// Sample only the mirrored pixels. No app metadata is required.
internal sealed class VideoRegionDetector
{
    private const int N = 96;
    private readonly byte[] previous = new byte[N * N];
    private Rectangle full, crop, candidate;
    private long sampled, confirmed;
    private int matches;

    public void Reset() => full = Rectangle.Empty;

    public Rectangle Update(byte[] pixels, int width, int height, long now)
    {
        bool first = full.Width != width || full.Height != height || now - sampled > 2000;
        if (first)
        {
            full = crop = new Rectangle(0, 0, width, height);
            matches = 0;
        }
        else if (now - sampled < 150) return crop;
        sampled = now;
        Span<int> rows = stackalloc int[N];
        Span<int> cols = stackalloc int[N];
        rows.Clear();
        cols.Clear();
        int changes = 0;
        for (int y = 0; y < N; y++)
        {
            int row = ((2 * y + 1) * height / (2 * N)) * width;
            for (int x = 0; x < N; x++)
            {
                int offset = (row + (2 * x + 1) * width / (2 * N)) * 4;
                byte value = (byte)((pixels[offset] + 2 * pixels[offset + 1] + pixels[offset + 2]) / 4);
                int i = y * N + x;
                if (Math.Abs(value - previous[i]) > 18)
                {
                    rows[y]++;
                    cols[x]++;
                    changes++;
                }
                previous[i] = value;
            }
        }
        if (first) return full;

        int left = 0, top = 0, right = N, bottom = N;
        while (left < right && cols[left] < 3) left++;
        while (right > left && cols[right - 1] < 3) right--;
        while (top < bottom && rows[top] < 4) top++;
        while (bottom > top && rows[bottom - 1] < 4) bottom--;
        int w = right - left, h = bottom - top;
        double aspect = w * (double)width / Math.Max(1, h * height);
        bool broadMotion = w > 0.85 * N && h > 0.85 * N;
        if (broadMotion || w < 20 || h < 12 || w * h < N * N / 10 ||
            changes < w * h / 8 || aspect < 0.45 || aspect > 2.5)
        {
            matches = 0;
            if (broadMotion || now - confirmed > 3000) crop = full;
            return crop;
        }

        var bounds = Rectangle.FromLTRB(left, top, right, bottom);
        if (matches == 0 || !Near(bounds, candidate))
        {
            candidate = bounds;
            matches = 1;
        }
        else if (++matches >= 6)
        {
            confirmed = now;
            // Pad uncertain edges without continually resizing the output.
            int x0 = Math.Max(0, candidate.Left - 2) * width / N;
            int y0 = Math.Max(0, candidate.Top - 2) * height / N;
            int x1 = Math.Min(N, candidate.Right + 2) * width / N;
            int y1 = Math.Min(N, candidate.Bottom + 2) * height / N;
            crop = Rectangle.FromLTRB(x0, y0, x1, y1);
        }
        if (now - confirmed > 3000) crop = full;
        return crop;
    }

    private static bool Near(Rectangle a, Rectangle b) =>
        Math.Abs(a.Left - b.Left) <= 4 && Math.Abs(a.Right - b.Right) <= 4 &&
        Math.Abs(a.Top - b.Top) <= 4 && Math.Abs(a.Bottom - b.Bottom) <= 4;
}
