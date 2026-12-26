namespace Client.App.Tests;

// The picture of a test as a file, so that a person can look at the picture of a failed run (ADR-0025 item 5).
internal static class Png
{
    public static void Write(string path, int width, int height, ReadOnlySpan<byte> rgba) => File.WriteAllBytes(path, Client.Core.Imaging.Png.Bytes(width, height, rgba));
}
