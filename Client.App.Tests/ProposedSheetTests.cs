using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0177 (phase R30f, TASK-0422): the sheet page shows a proposal of the agent: an amber box of each proposed view at the place
// where GetSheet puts it after the accept, and an amber value at the place of each proposed dimension. ADR-0177 names this file in
// its enforced-by field. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class ProposedSheetTests
{
    private static readonly LiveBody Body = new(Guid.Parse("7e000000-0000-0000-0000-000000000001"), "Plate", "Extrude", true);

    // The commands of the proposal: a new sheet, the front, top and right views at 2:1, and two dimensions on the front view.
    private static readonly Guid Sheet = Guid.Parse("7e000000-0000-0000-0001-000000000001");
    private static readonly Guid Front = Guid.Parse("7e000000-0000-0000-0001-000000000002");
    private static readonly Guid Top = Guid.Parse("7e000000-0000-0000-0001-000000000003");
    private static readonly Guid Right = Guid.Parse("7e000000-0000-0000-0001-000000000004");
    private static readonly Guid LengthValue = Guid.Parse("7e000000-0000-0000-0001-000000000005");
    private static readonly Guid DistanceValue = Guid.Parse("7e000000-0000-0000-0001-000000000006");

    private static string Frame(FlatView view)
    {
        var d = SheetPlacement.FrameOf(view);
        string[] names = ["rightX", "rightY", "rightZ", "upX", "upY", "upZ", "eyeX", "eyeY", "eyeZ"];
        return string.Join(",", names.Select((name, i) => $"\"{name}\":{d[i].ToString("R", CultureInfo.InvariantCulture)}"));
    }

    private static (string Name, Guid Id, string Parameters) View(Guid id, FlatView view, double x, double y)
        => ("AddSheetView", id, $"{{\"sheetId\":\"{Sheet}\",{Frame(view)},\"scaleNumerator\":2,\"scaleDenominator\":1,\"x\":{x},\"y\":{y}}}");

    private static (string Name, Guid Id, string Parameters) Dimension(Guid id, Guid source, string kind, double x, double y)
        => ("PlaceSheetDimension", id, $"{{\"sheetId\":\"{Sheet}\",\"viewId\":\"{Front}\",\"source\":\"{source}\",\"sourceKind\":\"{kind}\",\"x\":{x},\"y\":{y}}}");

    // The proposal of section 4.2 of the design file: a sheet, three views and two values of the plate.
    private static (string Name, Guid Id, string Parameters)[] Commands(Guid length, Guid body) =>
    [
        ("CreateSheet", Sheet, "{\"name\":\"Proposed\",\"paper\":\"A4\",\"landscape\":true}"),
        View(Front, FlatView.Front, 100, 150),
        View(Top, FlatView.Top, 100, 80),
        View(Right, FlatView.Right, 200, 150),
        Dimension(LengthValue, length, "constraint", 100, 170),
        Dimension(DistanceValue, body, "distance", 130, 150),
    ];

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    // A rectangle of 10 by 6 on the plane XY with a length of 10 on its first line, extruded by 3: a constraint and a distance.
    private static async Task<(Guid Body, Guid Length)> Plate(DocumentSession session)
    {
        var sketch = Out(await session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        var length = Out(await session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 }), "constraintId");
        var body = Out(await session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 3 }), "bodyId");
        return (body, length);
    }

    // Item 1: the sheet of the first sheet item, with the items of that sheet only, in their order; no sheet item gives null.
    [Fact]
    public void A_Proposal_Shows_The_Items_Of_Its_First_Sheet()
    {
        var other = Guid.NewGuid();
        ProposedSheetItem?[] items =
        [
            null,
            new ProposedView(Front, Sheet, SheetPlacement.FrameOf(FlatView.Front), 1, 1, 10, 10),
            new ProposedView(Top, other, SheetPlacement.FrameOf(FlatView.Top), 1, 1, 10, 10),
            new ProposedDimension(LengthValue, Sheet, Front, Guid.NewGuid(), "constraint", 5, 5),
            new ProposedView(Right, Sheet, SheetPlacement.FrameOf(FlatView.Right), 1, 1, 10, 10),
        ];

        var sheet = ProposedSheet.Of(items) ?? throw new InvalidOperationException("No sheet.");
        Assert.Equal(Sheet, sheet.SheetId);
        Assert.Null(sheet.New);
        Assert.Equal([Front, Right], sheet.Views.Select(view => view.Id));
        Assert.Equal([LengthValue], sheet.Dimensions.Select(dimension => dimension.Id));
        Assert.Null(ProposedSheet.Of([null, null]));
        Assert.Null(ProposedSheet.Of(null));
    }
}
