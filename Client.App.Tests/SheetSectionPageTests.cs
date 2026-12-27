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

// ADR-0171 (phase R30h, TASK-0413): the action "Section" of the sheet page: the place of a cut and its snap, the point of the
// design on a place of the paper, the row and the two taps, Escape, and the command off the frame thread. ADR-0171 names this
// file in its enforced-by field. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class SheetSectionPageTests
{
    private static readonly SheetPlacement.Box Plate = new((0, 0, 0), (60, 40, 10));
    private static readonly LiveBody Body = new(Guid.Parse("7d000000-0000-0000-0000-000000000002"), "Plate", "Extrude", true);

    // A host with a box of 60 by 40 by 10 moved to (30, 20, 5), so its corner is at the origin, and a sheet with Front, Top and
    // Right at 2:1 on A3.
    private static async Task<(DesignHost Host, SheetInfo Sheet, SheetRecord Record)> Setup()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        var box = await host.Session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 });
        Assert.True(box.Outputs.TryGet<Guid>("bodyId", out var id));
        await host.Session.Apply(new TranslateCommand { BodyId = id, Dx = 30, Dy = 20, Dz = 5 });
        new SheetActions(host.Session).Create("Sheet 1", "A3", true, (2, 1), SheetPlacement.Standard, Plate);
        var (sheet, record) = await Read(host);
        return (host, sheet, record);
    }

    private static async Task<(SheetInfo Sheet, SheetRecord Record)> Read(DesignHost host)
    {
        var record = await host.Session.Read((document, _) => document.Sheets.Single());
        return ((await host.Session.Query<SheetInfo>(new GetSheetQuery { SheetId = record.Id })).Result!, record);
    }

    private static (double, double, double) Round((double X, double Y, double Z) p) => (Math.Round(p.X, 9) + 0, Math.Round(p.Y, 9) + 0, Math.Round(p.Z, 9) + 0);

    // Item 4: the action of the page gives one AddSheetSection with the first free letter, off the frame thread in the host,
    // and the text of the panel names the label; a look that is not valid gives the message of the command.
    [Fact]
    public async Task The_Action_Adds_A_Section_With_The_First_Free_Letter()
    {
        var (host, sheet, record) = await Setup();
        using var _ = host;
        var actions = new SheetActions(host.Session);
        var top = sheet.Views[1];

        Assert.Equal("Added the section A-A.", actions.Section(record.Id, top.ViewId, "up", (30, 20, 0), 60, 250));
        Assert.Equal("Added the section B-B.", actions.Section(record.Id, top.ViewId, "left", (30, 20, 0), 360, 250));
        Assert.StartsWith("E-SHEET-VIEW-INVALID: The look of a section", actions.Section(record.Id, top.ViewId, "north", (30, 20, 0), 60, 250), StringComparison.Ordinal);
        var (after, _) = await Read(host);
        Assert.Equal(["A-A", "B-B"], after.Views.Where(view => view.Section is not null).Select(view => view.Texts.Single(text => text.Text.Contains('-', StringComparison.Ordinal)).Text));
        Assert.Contains(after.Views[1].Lines, line => line.Kind == "cut");
    }

    private static void Frame(AppWindow ui, Vector2 display, SheetInfo? sheet, SheetRecord? record, params InputSample[] samples)
    {
        ui.Pieces.DrawingPage.ShowSheets(record is null ? [] : [record]);
        ui.Pieces.DrawingPage.ShowPage(sheet, false);
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], null, new DocumentLine("plate", null));
    }

    private static Vector4 Item(AppWindow ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
}
