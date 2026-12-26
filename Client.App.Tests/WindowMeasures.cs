using Client.App.Ui;

namespace Client.App.Tests;

// What the library measures in a window: the count of its fonts, and the widths of a text in the font of the window and in the font of a value.
internal static class WindowMeasures
{
    public static int FontCount(this AppWindow window) => window.Library.Mono.ContainerAtlas.Fonts.Size;

    public static (float Sans, float Mono) TextWidths(this AppWindow window, string text)
        => (window.Library.Mono.ContainerAtlas.Fonts[0].CalcTextSizeA(Theme.FontSize, float.MaxValue, 0f, text).X,
            window.Library.Mono.CalcTextSizeA(Theme.FontSize, float.MaxValue, 0f, text).X);
}
