using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0186 item 1 (phase R18p, TASK-0458): the ground of the scene has the soft light of the render, so its colour changes
// from pixel to pixel. A test that asks "is this pixel the ground" compares the pixel with GroundPixels.At at that pixel.
// Until TASK-0458 each test compared a pixel with the one colour Theme.Clear.
internal static class GroundPixels
{
    // ADR-0186 item 1: the colour of the ground at the pixel (column, row) of a target of width by height, as ground.frag
    // computes it in floats at the centre of the pixel, and as a target of 8 bits rounds it.
    internal static (byte R, byte G, byte B) At(int column, int row, int width, int height)
    {
        var (halfX, halfY) = (width * 0.5f, height * 0.5f);
        var (x, y) = (column + 0.5f - halfX, row + 0.5f - halfY);
        var s = ((x * x) + (y * y)) / ((halfX * halfX) + (halfY * halfY));
        static byte Channel(byte corner, byte middle, float s)
        {
            var (c, m) = (corner / 255f, middle / 255f);
            return (byte)Math.Round((c + ((1f - s) * (m - c))) * 255f);
        }

        return (Channel(Theme.GroundCorner.R, Theme.GroundMiddle.R, s), Channel(Theme.GroundCorner.G, Theme.GroundMiddle.G, s), Channel(Theme.GroundCorner.B, Theme.GroundMiddle.B, s));
    }

    // True when the pixel (column, row) of an RGBA picture of width by height is the ground there, within the tolerance on
    // each channel.
    internal static bool IsGround(byte[] rgba, int column, int row, int width, int height, int tolerance = 2)
    {
        var (r, g, b) = At(column, row, width, height);
        var index = ((row * width) + column) * 4;
        return Math.Abs(rgba[index] - r) <= tolerance && Math.Abs(rgba[index + 1] - g) <= tolerance && Math.Abs(rgba[index + 2] - b) <= tolerance;
    }
}
