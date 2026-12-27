using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Values;
using Xunit;

namespace Client.App.Tests;

// Row B17.15: the page « Cotes ». A person sees each part that changes, and each part that does not build, before the change.
[Collection(DearImGui.Collection)]
public class NamedSizesTests
{
    // SIZE-11: the list names the part before the accept, and the part keeps its last good shape after it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Change_Names_Each_Part_And_Each_New_Fault_Before_The_Accept(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone, out var cut, out var lid);
        Change(screen, "120");
        var tool = screen.Ui.Pieces.NamedSizes;
        Assert.Equal("2 cotes vont changer dans 2 pièces.", tool.Shown!.Rows[0].Text);
        Assert.Equal(["100 → 120 mm", "99,5 → 119,5 mm"], tool.Shown.Rows.Skip(1).Select(row => row.Right));
        Assert.Equal(100, Width(screen, cut), 1e-6);
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        Until(screen, () => screen.Volume(cut) > 160000);
        Assert.Equal((120, 119.5), (Width(screen, cut), Width(screen, lid)));
        screen.Do(new UndoAction());
        Until(screen, () => screen.Volume(cut) < 130000);
        Assert.Equal((100, 99.5), (Width(screen, cut), Width(screen, lid)));

        // The cutter takes all of a part of 40 mm.
        Change(screen, "40");
        var fault = Assert.Single(tool.Shown!.Rows, row => row.Word is not null);
        Assert.Equal(Verdict.NotVerified, fault.Word);
        Assert.Contains("ne se construit plus", fault.Text);
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        Until(screen, () => screen.Live.Any(body => body.Fault is not null));
        Assert.Equal(cut, screen.Live.Single(body => body.Fault is not null).Id);
        Assert.Equal((100, 39.5), (Width(screen, cut), Width(screen, lid)));
    });

    [Fact]
    public void A_Name_Written_With_A_Comma_Is_Made_And_What_Does_Not_Follow_Is_Said_And_Computed_Again() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(false, out var cut, out _);
        var tool = screen.Ui.Pieces.NamedSizes;
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        screen.Frames(3);
        Write(screen, NamedSizes.NameItem, "paroi");
        Write(screen, NamedSizes.FormulaItem, "3,2");
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        Until(screen, () => tool.Known!.Info.Sizes.Any(size => size is { Name: "paroi", Value: 3.2 }));

        // Another client changes the formula alone.
        screen.Send(new SetNamedSizeCommand { NamedSizeId = tool.Known!.Info.Sizes.Single(size => size.Name == "largeur").Id, SizeName = "largeur", Formula = "110" });
        Until(screen, () => tool.Shown!.Rows[0].Text == "2 cotes ne suivent plus.");
        Assert.Equal(100, Width(screen, cut), 1e-6);
        Press(screen, NamedSizes.RecomputeItem);
        Until(screen, () => tool.Shown!.Main is not null);
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        // The part and the page are read at different times.
        Until(screen, () => Width(screen, cut) > 109 && tool.Known!.Info.Links.All(link => link.Follows));
    });

    [VulkanImageFact]
    public void Each_Page_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height) in new[] { (1440u, 900u), (384u, 823u), (823u, 384u), (360u, 640u) })
        {
            using var screen = Open(width != 1440, out _, out var lid, width, height);
            screen.Picture(device, "b1715-1-list");
            Change(screen, "40");
            screen.Picture(device, "b1715-2-change");
            screen.Key(InputKey.Escape);
            screen.Actions.Select(lid);
            screen.Ui.Pieces.OpenSizes(true);
            screen.Frames(5);
            screen.Picture(device, "b1715-3-link");
        }
    });

    // A box with a cut of 50 mm and a lid. Both follow « largeur ».
    private static StartScreen Open(bool phone, out Guid cut, out Guid lid, uint width = 0, uint height = 0)
    {
        var screen = new StartScreen(phone);
        screen.Size(width > 0 ? width : phone ? 360u : 1440u, height > 0 ? height : phone ? 640u : 900u);
        screen.Frames(3);
        screen.Sent(new AddNamedSizeCommand { SizeName = "largeur", Kind = "length", Formula = "100" });
        screen.Sent(new AddNamedSizeCommand { SizeName = "jeu", Kind = "length", Formula = "0.5" });
        var box = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 40 }, "bodyId");
        var cutter = screen.Sent(new CreateBoxCommand { SizeX = 50, SizeY = 80, SizeZ = 80 }, "bodyId");
        lid = screen.Sent(new CreateBoxCommand { SizeX = 99.5, SizeY = 60, SizeZ = 3 }, "bodyId");
        screen.Send(new SetSizeFormulaCommand { TargetId = box, Field = "sizeX", Formula = "largeur" });
        screen.Send(new SetSizeFormulaCommand { TargetId = lid, Field = "sizeX", Formula = "largeur - jeu" });
        cut = screen.Sent(new SubtractCommand { MinuendBodyId = box, SubtrahendBodyId = cutter }, "bodyId");
        lid = screen.Sent(new TranslateCommand { BodyId = lid, Dx = 0, Dy = 0, Dz = 40 }, "bodyId");
        screen.Frames(3);
        // On a PC the button « Cotes » opens the page.
        if (phone)
            screen.Ui.Pieces.NamedSizes.Toggle();
        else
            screen.Press(WindowCommands.DimensionsLabel);
        Until(screen, () => screen.Ui.Pieces.NamedSizes.Known?.Values.Count > 0);
        return screen;
    }

    private static void Change(StartScreen screen, string formula)
    {
        var tool = screen.Ui.Pieces.NamedSizes;
        if (tool.Shown!.Rows.All(row => row.Item != NamedSizes.FormulaItem))
            Press(screen, NamedSizes.SizeItem("largeur"));
        Write(screen, NamedSizes.FormulaItem, formula);
        screen.Press(screen.Ui.Pieces.NamedSizes.Column.MainItem);
        Until(screen, () => tool.Shown!.Rows[0].Text?.Contains("changer") == true);
    }

    private static void Write(StartScreen screen, string item, string text)
    {
        Press(screen, item);
        screen.Key(InputKey.End);
        foreach (var _ in screen.Ui.Pieces.NamedSizes.Shown!.Rows.First(row => row.Item == item).Right ?? "")
            screen.Key(InputKey.Backspace);
        screen.Frame(new TextSample(text, 0));
        screen.Key(InputKey.Enter);
        screen.Frames(3);
    }

    private static double Width(StartScreen screen, Guid body) => Math.Round(screen.Box(body).Max.X - screen.Box(body).Min.X, 6);

    private static void Press(StartScreen screen, string item)
    {
        DriveToolTests.Press(screen, item, screen.Ui.Pieces.NamedSizes.Column);
        screen.Frames(3);
    }

    private static void Until(StartScreen screen, Func<bool> done)
    {
        screen.Frames(2);
        for (var i = 0; i < 2000 && !done(); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.True(done(), screen.Line.Text);
        screen.Frames(3);
    }
}
