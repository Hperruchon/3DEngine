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
}
