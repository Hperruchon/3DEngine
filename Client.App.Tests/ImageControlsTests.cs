using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;
using Design.Contracts.Images;
using Design.Contracts.Sketch;
using Design.Core;

namespace Client.App.Tests;

// Row B2.14 (TASK-0682): the page of the images does what the older window did, on a computer and on a phone.
[Collection(DearImGui.Collection)]
public sealed class ImageControlsTests : IDisposable
{
    private static readonly ImageRecord Photo = new(Guid.Parse("14000000-0000-0000-0000-000000000001"), "0123456789abcdef", Datums.XY.Id, 0, 0, 640, 480, 0.5);

    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public ImageControlsTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    public void Dispose() => CultureInfo.CurrentUICulture = _culture;

    private static void Frame(WindowUi ui, Vector2 display, ImagePanel panel, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [], null, new DocumentLine("photo", null), imagePanel: panel);
    }

    private static IReadOnlyList<WindowAction> Press(WindowUi ui, Vector2 display, ImagePanel panel, string item)
    {
        ui.TakeActions();
        var box = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item} at {display}.");
        var at = new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f);
        Frame(ui, display, panel, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Frame(ui, display, panel, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Frame(ui, display, panel);
        return ui.TakeActions();
    }

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public void Each_Control_Of_The_Images_Gives_Its_Action(int width, int height, bool phone)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre, phone);
        var panel = new ImagePanel([Photo], null, 0, null);
        void Frames(ImagePanel shown)
        {
            for (var i = 0; i < 3; i++)
                Frame(ui, display, shown);
        }

        Frames(panel);
        Assert.Null(ui.ItemRectangle(ImageControls.ImageFileLabel));
        ui.Pieces.ImageControls.OpenImages();
        Frames(panel);

        // The path of the file goes to the plane that the person takes.
        Press(ui, display, panel, ImageControls.ImageFileLabel);
        Frame(ui, display, panel, new TextSample("C:/photo.png", 0));
        foreach (var (label, datum) in ImageControls.PlaceImageButtons)
            Assert.Equal([new PlaceImageAction("C:/photo.png", datum)], Press(ui, display, panel, label));

        var title = ImageControls.ImageTitle(Photo);
        Assert.Equal("01234567 640x480 sur XY, 0,5 mm par pixel", title);
        Assert.Equal([new StartCalibrationAction(Photo.Id)], Press(ui, display, panel, $"{ImageControls.CalibrateLabel} {title}"));
        Assert.Equal([new ProposeContourAction(Photo.Id)], Press(ui, display, panel, $"{ImageControls.ProposeLabel} {title}"));
        Assert.Null(ui.ItemRectangle(ImageControls.AcceptLabel));
        Assert.Null(ui.ItemRectangle(ImageControls.ApplyCalibrationLabel));

        // The contour of the app waits for the answer of the person.
        var contour = panel with { ProposalPoints = 7 };
        Frames(contour);
        Assert.Equal([new AcceptContourAction()], Press(ui, display, contour, ImageControls.AcceptLabel));
        Assert.Equal([new RejectContourAction()], Press(ui, display, contour, ImageControls.RejectLabel));

        // The scale: the distance of the field between two points of the image, or no change.
        var scale = panel with { Calibrating = Photo.Id, Points = 2, Message = "Message" };
        Frames(scale);
        Assert.Equal([new CalibrateImageAction(100)], Press(ui, display, scale, ImageControls.ApplyCalibrationLabel));
        Assert.Equal([new CancelCalibrationAction()], Press(ui, display, scale, ImageControls.CancelCalibrationLabel));

        // The page is a panel: a tap on it does not reach the parts. The arrow closes it.
        var page = ui.Pieces.ImageControls.ImagesRectangle!.Value;
        Assert.Contains(page, ui.PanelRectangles);
        Press(ui, display, panel, ImageControls.CloseImagesLabel);
        Assert.Null(ui.Pieces.ImageControls.ImagesRectangle);
    }

    // A pad takes the place of the page while it is open.
    [Fact]
    public void A_Pad_Hides_The_Images_And_They_Come_Back()
    {
        var display = new Vector2(1440, 900);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        var panel = new ImagePanel([Photo], null, 0, null);
        ui.Pieces.ImageControls.OpenImages();
        Frame(ui, display, panel);
        Assert.NotNull(ui.Pieces.ImageControls.ImagesRectangle);
        ui.Pieces.SizeLabels.Distance(Guid.NewGuid(), "10", "mm");
        Frame(ui, display, panel);
        Assert.Null(ui.Pieces.ImageControls.ImagesRectangle);
        Frame(ui, display, panel, new KeySample(InputKey.Escape, true, KeyModifiers.None, 0));
        Frame(ui, display, panel);
        Assert.NotNull(ui.Pieces.ImageControls.ImagesRectangle);
    }

    [Theory]
    [InlineData("12,5", 12.5)]
    [InlineData(" 40 ", 40)]
    [InlineData("abc", double.NaN)]
    public void A_Distance_Takes_A_Comma_And_A_Wrong_Text_Is_No_Number(string text, double distance)
        => Assert.Equal(distance, ImageControls.CalibrationDistance(text));
}
