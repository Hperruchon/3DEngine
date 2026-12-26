using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Desktop;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Contracts.Images;
using Design.Contracts.Sketch;
using Design.Api.Http;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Row B2.14 (TASK-0682, screens.md 2.3): the page « Plan coté » in French, on a computer and on a phone. SheetPageTests, SheetAddTests,
// SheetExportTests, SheetSectionPageTests and SheetTitlePageTests hold each action of the page.
[Collection(DearImGui.Collection)]
public sealed class DrawingPageTests : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public DrawingPageTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    public void Dispose() => CultureInfo.CurrentUICulture = _culture;

    // A window with a plate and its sheet of the standard views.
    private sealed class Stage : IDisposable
    {
        private readonly SheetInfo _sheet;
        private ulong _time;

        public Stage(bool phone, bool sheet = true)
        {
            Display = phone ? new Vector2(384, 823) : new Vector2(1440, 900);
            Host = new DesignHost(new ManifoldGeometryBackend());
            Host.Session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 }).GetAwaiter().GetResult();
            new SheetActions(Host.Session).Create(WindowTexts.Say("sheet.name", 1), "A3", true, (2, 1), SheetPlacement.Standard, new((-30, -20, 0), (30, 20, 10)));
            Record = Host.Session.Read((document, _) => document.Sheets.Single()).GetAwaiter().GetResult();
            _sheet = Host.Session.Query<SheetInfo>(new GetSheetQuery { SheetId = Record.Id }).GetAwaiter().GetResult().Result!;
            Shown = sheet;
            Ui = new WindowUi(string.Empty, Document.Millimetre, phone);
            Frames();
        }

        public Vector2 Display { get; }

        public DesignHost Host { get; }

        public SheetRecord Record { get; }

        public WindowUi Ui { get; }

        public bool Shown { get; set; }

        public ImagePanel? Images { get; set; }

        public IReadOnlyList<LiveBody> Bodies { get; set; } = [new LiveBody(Guid.Parse("14000000-0000-0000-0000-000000000002"), "Plaque", "Plaque", true)];

        public UiDrawData Data { get; private set; } = UiDrawData.Empty;

        public DrawingPage Page => Ui.Pieces.DrawingPage;

        public void Frame(params InputSample[] samples)
        {
            Page.ShowSheets(Shown ? [Record] : []);
            Page.ShowPage(Shown ? _sheet : null, false);
            Ui.Route(samples);
            Data = Ui.Frame(1f / 60f, Display, Vector2.One, Bodies, null, new DocumentLine("Plaque", null), imagePanel: Images);
        }

        public void Frames()
        {
            for (var i = 0; i < 4; i++)
                Frame();
        }

        public IReadOnlyList<WindowAction> Tap(Vector2 at)
        {
            Ui.TakeActions();
            foreach (var (buttons, phase) in new[] { (PointerButtons.None, PointerPhase.Move), (PointerButtons.Left, PointerPhase.Down), (PointerButtons.Left, PointerPhase.Up) })
                Frame(new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, buttons, KeyModifiers.None, phase, _time += 50_000_000));
            Frame();
            Frame();
            return Ui.TakeActions();
        }

        public IReadOnlyList<WindowAction> Press(string item)
        {
            var box = Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item} at {Display}.");
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= Display.X && box.W <= Display.Y, $"{item} goes out of {Display}: {box}.");
            return Tap(new Vector2((box.X + box.Z) / 2f, (box.Y + box.W) / 2f));
        }

        public IReadOnlyList<WindowAction> PressPage(string label) => Press(DrawingPage.PageItem(label));

        public Vector2 View(int index) => Page.PagePaper!.Value.Pixel(_sheet.Views[index].X, _sheet.Views[index].Y);

        public void Dispose()
        {
            Ui.Dispose();
            Host.Dispose();
        }
    }

    // The files, the aligned views, the scale of one view, a new view and the arrow that closes the page, on both devices.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Each_Control_Of_The_Page_Is_In_The_Display_And_Acts(bool phone)
    {
        using var stage = new Stage(phone);
        Assert.Equal("Feuille 1", stage.Record.Name);
        stage.Page.OpenPage();
        stage.Frames();
        Assert.True(stage.Ui.Pieces.PageOpen);

        stage.PressPage(DrawingPage.ExportSheetLabel);
        foreach (var format in SheetExports.Formats)
        {
            if (stage.Ui.ItemRectangle(DrawingPage.PageItem(DrawingPage.ExportLabel(format))) is null)
                stage.PressPage(DrawingPage.ExportSheetLabel);
            Assert.Equal([new SheetExportAction(stage.Record.Id, format)], stage.PressPage(DrawingPage.ExportLabel(format)));
        }

        stage.Tap(stage.View(1));
        Assert.NotNull(stage.Page.PageView);
        stage.PressPage(DrawingPage.ScaleViewLabel);
        Assert.NotNull(stage.Page.SheetPadShown);
        stage.Press(DrawingPage.SheetPadItem("1:1"));
        Assert.Contains(stage.Press(DrawingPage.SheetPadItem(DrawingPage.SheetPadApply)), action => action is ScaleSheetAction { ScaleNumerator: 1, ScaleDenominator: 1 });
        stage.PressPage(DrawingPage.SectionLabel);
        Assert.NotNull(stage.Page.PageSection);
        stage.PressPage(DrawingPage.SectionCancelLabel);
        Assert.Null(stage.Page.PageSection);

        stage.PressPage(DrawingPage.PageCloseLabel);
        Assert.False(stage.Ui.Pieces.PageOpen);
    }

    // With no sheet, the page is the pad of a new sheet; its button gives the sheet.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_No_Sheet_The_Pad_Of_A_New_Sheet_Opens(bool phone)
    {
        using var stage = new Stage(phone, sheet: false);
        stage.Page.OpenSheetPad(SheetPlacement.Standard, new((-30, -20, 0), (30, 20, 10)));
        stage.Frames();
        stage.Press(DrawingPage.SheetPadItem("A4"));
        stage.Press(DrawingPage.SheetPadItem(DrawingPage.SheetPadPortrait));
        Assert.Contains(stage.Press(DrawingPage.SheetPadItem(DrawingPage.SheetPadAdd)), action => action is CreateSheetAction { Paper: "A4", Landscape: false });
        Assert.Null(stage.Page.SheetPadShown);
    }

    [VulkanImageFact]
    public async Task The_Page_The_Section_And_The_Images_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var stage = new Stage(phone);
            using var target = new OffscreenTarget(device, new VkExtent2D((uint)stage.Display.X, (uint)stage.Display.Y));
            using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(stage.Host));
            using var panel = new UiRenderer(device, target.RenderPass);
            var (atlasWidth, atlasHeight, rgba) = stage.Ui.FontAtlas();
            stage.Ui.SetFontTexture(panel.CreateTexture(atlasWidth, atlasHeight, rgba));
            var scene = SessionScene.Create();
            var camera = scene.Cameras[0];
            renderer.Update(scene, camera, stage.Display.X / stage.Display.Y);
            var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
            Directory.CreateDirectory(folder);
            async Task Picture(string name)
            {
                stage.Frames();
                renderer.Section = stage.Ui.Pieces.SectionControls.Section?.Cut;
                renderer.Update(scene, camera, stage.Display.X / stage.Display.Y);
                await renderer.SectionMeshes.Cuts;
                renderer.Update(scene, camera, stage.Display.X / stage.Display.Y);
                var pixels = target.Render((commandBuffer, framebuffer, extent) =>
                    renderer.Record(commandBuffer, framebuffer, extent, scene, camera, overlay => panel.Record(overlay, extent, stage.Data, 0)));
                Png.Write(Path.Combine(folder, $"b214-{(phone ? "phone" : "pc")}-{name}.png"), (int)stage.Display.X, (int)stage.Display.Y, pixels);
            }

            stage.Page.OpenPage();
            stage.Frames();
            stage.PressPage(DrawingPage.ExportSheetLabel);
            await Picture("page-files");
            stage.PressPage(DrawingPage.ExportSheetLabel);
            stage.Tap(stage.View(1));
            await Picture("page-view");
            stage.PressPage(DrawingPage.SectionLabel);
            await Picture("page-section");
            stage.PressPage(DrawingPage.SectionCancelLabel);
            stage.PressPage(DrawingPage.ScaleViewLabel);
            await Picture("scale");
            stage.Press(DrawingPage.SheetPadItem(DrawingPage.SheetPadCancel));
            stage.PressPage(DrawingPage.PageCloseLabel);
            stage.Page.OpenSheetPad(SheetPlacement.Standard, new((-30, -20, 0), (30, 20, 10)));
            await Picture("new-sheet");
            stage.Press(DrawingPage.SheetPadItem(DrawingPage.SheetPadCancel));

            stage.Ui.Pieces.SectionControls.SectionBox = renderer.Union(hiddenToo: false);
            stage.Ui.Pieces.SectionControls.StartSection();
            await Picture("section");
            stage.Press(phone ? ViewControls.MoreItem : ViewControls.ViewsItem);
            await Picture("section-lines");
            stage.Tap(new Vector2(8, 500));
            stage.Ui.Pieces.SectionControls.StartSection();
            stage.Images = new ImagePanel([new ImageRecord(Guid.NewGuid(), "0123456789abcdef", Datums.XY.Id, 0, 0, 640, 480, 0.5)], Guid.NewGuid(), 1, null, 7);
            stage.Ui.Pieces.ImageControls.OpenImages();
            await Picture("images");
        }
    }
}
