using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0168 (phase R30c, TASK-0408): the sheet page: the paper in the free part, the view under a tap, the drag with the
// alignment of the projection, the read and the commands off the frame thread, the controls of the page and its keys. ADR-0168
// names this file in its enforced-by field. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class SheetPageTests
{
    private static readonly SheetPlacement.Box Plate = new((0, 0, 0), (60, 40, 10));
    private static readonly LiveBody Body = new(Guid.Parse("7d000000-0000-0000-0000-000000000001"), "Plate", "Extrude", true);

    // A host with the box of the plate and a sheet with the standard views at 2:1 on A3, at the places of R30b.
    private static async Task<(DesignHost Host, SheetInfo Sheet, SheetRecord Record)> Setup()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        await host.Session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 });
        new SheetActions(host.Session).Create("Sheet 1", "A3", true, (2, 1), SheetPlacement.Standard, Plate);
        var (sheet, record) = await Read(host);
        return (host, sheet, record);
    }

    private static async Task<(SheetInfo Sheet, SheetRecord Record)> Read(DesignHost host)
    {
        var record = await host.Session.Read((document, _) => document.Sheets.Single());
        return ((await host.Session.Query<SheetInfo>(new GetSheetQuery { SheetId = record.Id })).Result!, record);
    }

    // Items 2, 3 and 5: the commands of the page: a move, the switches of the lines, the scale of one view, a remove, and a view
    // at a tap on the free paper at the scale of the first view; a view that the sheet holds is not placed again.
    [Fact]
    public async Task The_Commands_Of_The_Page_Change_The_Sheet()
    {
        var (host, sheet, record) = await Setup();
        using var _ = host;
        var actions = new SheetActions(host.Session);
        var (front, top) = (sheet.Views[0].ViewId, sheet.Views[1].ViewId);

        Assert.Equal("Moved the view and its aligned views.", actions.Move(record.Id, front, 265, 198.5, true));
        Assert.Equal("Hidden lines off, centre lines on.", actions.Lines(record.Id, top, false, true));
        Assert.Equal("The view is at 1:1.", actions.ScaleView(record.Id, top, (1, 1)));
        Assert.Equal("Added the bottom view to Sheet 1 at 2:1.", actions.AddAt(record.Id, FlatView.Bottom, 100, 250, Plate));
        Assert.Equal("Sheet 1 has the top view already.", actions.AddAt(record.Id, FlatView.Top, 100, 100, Plate));
        var (_, after) = await Read(host);
        Assert.Equal(
            [(265.0, 198.5, 2L, true), (265.0, 138.5, 1L, false), (155.0, 198.5, 2L, true), (100.0, 250.0, 2L, true)],
            after.Views.Select(view => (view.X, view.Y, view.ScaleNumerator, view.HiddenLines)));

        Assert.Equal("Removed the view. Undo gives it back.", actions.Remove(record.Id, top));
        Assert.Equal(3, (await Read(host)).Record.Views.Count);
    }

    private static void Frame(AppWindow ui, Vector2 display, SheetInfo? sheet, SheetRecord? record, params InputSample[] samples)
    {
        ui.Pieces.DrawingPage.ShowSheets(record is null ? [] : [record]);
        ui.Pieces.DrawingPage.ShowPage(sheet, false);
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], null, new DocumentLine("plate", null));
    }

    private static PointerSample Pointer(Vector2 at, PointerButtons buttons, PointerPhase phase, ulong time, KeyModifiers modifiers = KeyModifiers.None)
        => new(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, buttons, modifiers, phase, time);

    private static void Tap(AppWindow ui, Vector2 display, SheetInfo? sheet, SheetRecord? record, Vector2 at)
    {
        Frame(ui, display, sheet, record, Pointer(at, PointerButtons.None, PointerPhase.Move, 0));
        Frame(ui, display, sheet, record, Pointer(at, PointerButtons.Left, PointerPhase.Down, 50_000_000));
        Frame(ui, display, sheet, record, Pointer(at, PointerButtons.Left, PointerPhase.Up, 100_000_000));
        Frame(ui, display, sheet, record);
        Frame(ui, display, sheet, record);
    }

    private static Vector4 Item(AppWindow ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");

    // Item 1: on a phone the page takes the place of the panel, the paper fits the width, and each control of the page is inside
    // the display and 44 pixels high.
    [Fact]
    public async Task On_A_Phone_The_Page_Takes_The_Place_Of_The_Panel()
    {
        var (host, sheet, record) = await Setup();
        using var _ = host;
        var display = new Vector2(390, 844);
        using var ui = new AppWindow(Document.Millimetre);
        Frame(ui, display, sheet, record);
        Frame(ui, display, sheet, record);
        BarHand.Tool(ui, Space.Make, "sheet-page", samples => Frame(ui, display, sheet, record, samples));
        Frame(ui, display, sheet, record);

        Assert.True(ui.Pieces.PageOpen);
        Assert.Null(ui.ItemRectangle(StartSheet.OpenItem));
        var paper = ui.Pieces.DrawingPage.PagePaper!.Value.Rectangle;
        Assert.True(paper.X >= 16 && paper.Z <= 390 - 16 && paper.Z - paper.X > 300, $"The paper {paper} does not fit the width.");
        Tap(ui, display, sheet, record, ui.Pieces.DrawingPage.PagePaper!.Value.Pixel(sheet.Views[0].X, sheet.Views[0].Y));
        foreach (var label in new[] { DrawingPage.PageCloseLabel, DrawingPage.GoToLabel, DrawingPage.ScaleViewLabel, DrawingPage.RemoveViewLabel })
        {
            var box = Item(ui, DrawingPage.PageItem(label));
            Assert.True(box.X >= 0 && box.Z <= 390 && box.W <= 844 && box.W - box.Y >= AppWindow.LeastHeight - 0.5f, $"{label} {box} is out of the display or lower than 44 pixels.");
            Assert.True(box.W <= paper.Y, $"{label} {box} is on the paper {paper}.");
        }
    }
}
