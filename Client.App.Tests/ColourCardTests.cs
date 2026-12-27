using System.Globalization;
using System.Numerics;
using Client.App.Look;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B18.3: the seven colours (COL-7), the numbers of the view « Couleurs » (COL-8) and the card « Couleur » (COL-10).
[Collection(DearImGui.Collection)]
public sealed class ColourCardTests
{
    private static readonly double[][] Protan = [[0.152286, 1.052583, -0.204868], [0.114503, 0.786281, 0.099216], [-0.003882, -0.048116, 1.051998]];
    private static readonly double[][] Deutan = [[0.367322, 0.860646, -0.227968], [0.280085, 0.672501, 0.047413], [-0.011820, 0.042940, 0.968881]];

    [Fact]
    public void Each_Ready_Colour_Is_Far_From_The_Others_And_From_The_Signs()
    {
        var colours = PartPalette.Colours.Select(ready => ready.Colour).ToList();
        double[] expected = [0.3904, 0.2501, 0.1844, 0.1372, 0.1215, 0.1177];
        Assert.All(expected, (least, index) => Assert.Equal(least, Nearest(colours[index + 1], colours.Take(index + 1)), 0.0005));
        Assert.Equal(0.1024, colours.Min(colour => ShownColour.Distance(Number(colour))), 0.0005);
        Assert.Equal(0.031, Nearest("#2f9486", colours), 0.0005); // the planted colour of the case

        static double Nearest(string colour, IEnumerable<string> others) => others.Min(other => new[] { null, Protan, Deutan }.Min(eye => Apart(See(colour, eye), See(other, eye))));
        static double Apart((double L, double A, double B) one, (double L, double A, double B) two)
            => Math.Sqrt(Math.Pow(one.L - two.L, 2) + Math.Pow(one.A - two.A, 2) + Math.Pow(one.B - two.B, 2));
    }

    [Fact]
    public void A_Part_Keeps_Its_Colour_Of_The_View_When_Another_Part_Leaves()
    {
        var parts = Enumerable.Range(0, 8).Select(_ => Guid.NewGuid()).ToList();
        var palette = new PartPalette();
        palette.Follow(parts.Take(7));
        var before = parts.Take(7).Select(part => palette.Fill(part.ToString())).ToList();
        Assert.Equal(PartPalette.Colours.Select(ready => (Vector4?)ShownColour.Fill(ready.Colour)), before);
        palette.Follow(parts.Where((_, index) => index is not 2 and not 7));
        palette.Follow(parts.Where((_, index) => index != 2));
        before[2] = null;
        Assert.Equal([.. before, ShownColour.Fill("#5f6f3a")], parts.Select(part => palette.Fill(part.ToString())));
    }

    [VulkanImageFact]
    public void The_Card_Colours_The_Part_And_Its_Copies() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        Colour(device, false, 1440, 900);
        Colour(device, true, 384, 823);
        Colour(device, true, 823, 384);
        Colour(device, true, 360, 640);
    });

    private static void Colour(GraphicsDevice device, bool phone, uint width, uint height)
    {
        using var screen = new StartScreen(phone);
        screen.Size(width, height);
        var part = screen.Sent(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 20 }, "bodyId");
        for (var copy = 1; copy <= 5; copy++)
            screen.Sent(new AddInstanceCommand { SourceId = part, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 30 * (copy % 3), Dy = 30 * (copy / 3), Dz = 0 });
        screen.Sent(new CreateBoxCommand { SizeX = 90, SizeY = 60, SizeZ = 4 });
        screen.Frames(2);
        screen.Do(new ColourAction());
        Assert.Null(screen.Ui.ItemRectangle(ColourCard.ChipItem(0)));
        screen.Actions.Select(part);
        screen.Frames(3);
        screen.Do(new FrameAction());
        Assert.Null(screen.Ui.ItemRectangle(ColourCard.CopyItem));
        var steps = screen.Log().Count;

        // On a phone on its side, the line comes after a scroll of the list.
        if (height < 500)
            screen.Ui.Pieces.PartPalette.Shown = true;
        else
            BarHand.View(screen.Ui, "Colours", samples => screen.Frame(samples));
        screen.Frames(3);
        screen.Picture(device, "colours-view");
        Assert.True(screen.Ui.Pieces.PartPalette.Shown);
        Assert.Equal(steps, screen.Log().Count);

        screen.Press(ColourCard.ChipItem(0));
        screen.Frames(3);
        Assert.False(screen.Ui.Pieces.PartPalette.Shown);
        Assert.Equal(["#4f7fe8 own", .. Enumerable.Repeat("#4f7fe8 source", 5), " usual"], Looks());
        screen.Picture(device, "colour-card");
        screen.Press(ColourCard.CopyItem);
        screen.Frames(3);
        Assert.Equal([.. Enumerable.Repeat("#4f7fe8 own", 6), " usual"], Looks());
        Assert.Null(screen.Ui.ItemRectangle(ColourCard.CopyItem));
        Assert.Equal("6 pièces ont la même couleur", screen.Line.Text);
        screen.Do(new UndoAction());
        screen.Frames(3);
        Assert.Equal(["#4f7fe8 own", .. Enumerable.Repeat("#4f7fe8 source", 5), " usual"], Looks());

        screen.Press(ColourCard.OtherItem);
        screen.Frames(3);
        screen.Press(ColourCard.LightItem);
        screen.Press(ColourCard.HueItem);
        screen.Frames(3);
        Assert.Matches("^#0[0-4]f[0-9a-f]{3} own$", Looks()[0]); // the middle of the two strips, by a whole pixel
        screen.Picture(device, "colour-other");
        screen.Press(ColourCard.UsualItem);
        screen.Frames(3);
        Assert.Equal(Enumerable.Repeat(" usual", 7), Looks());
        screen.Press(ColourCard.DoneItem);
        screen.Frames(3);
        Assert.Null(screen.Ui.Pieces.ColourCard.Rectangle);

        List<string> Looks() => [.. screen.Query<LooksInfo>(new GetLooksQuery()).Looks.Select(look => $"{look.Colour} {look.From}")];
    }

    private static int Number(string colour) => int.Parse(colour.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    // The colour as an eye with the matrix sees it.
    private static (double L, double A, double B) See(string colour, double[][]? eye)
    {
        var number = Number(colour);
        var light = new[] { number >> 16, (number >> 8) & 0xFF, number & 0xFF }.Select(part => part / 255d).Select(part => part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4)).ToArray();
        var seen = eye is null ? light : [.. eye.Select(row => Math.Clamp(row.Zip(light, (one, two) => one * two).Sum(), 0, 1))];
        return ShownColour.Lab(seen[0], seen[1], seen[2]);
    }
}
