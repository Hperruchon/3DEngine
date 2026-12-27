using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0082 (the redesign, slice c, TASK-0254): the values of the selected extrude on its edges, with no GPU. ADR-0082 names
// this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class EdgeValueTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static Guid Out(CommandResult result, string name)
    {
        Assert.True(result.Outputs.TryGet<Guid>(name, out var value), $"{result.CommandName}: {result.Error?.Code} {result.Error?.Message}");
        return value;
    }

    // A rectangle of 10 by 6 with a length of 10 on its first line and a distance of 6 between the ends of its second line,
    // extruded by 3.
    private static async Task<(DesignHost Host, Guid Body, Guid Sketch, Guid Length, Guid Width)> Plate()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        var sketch = Out(await host.Session.Apply(new CreateSketchCommand { DatumId = Datums.XY.Id }), "sketchId");
        (double X, double Y)[] corners = [(0, 0), (10, 0), (10, 6), (0, 6)];
        var points = new List<Guid>();
        foreach (var (x, y) in corners)
            points.Add(Out(await host.Session.Apply(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }), "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add(Out(await host.Session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] }), "lineId"));
        var length = Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 }), "constraintId");
        var width = Out(await host.Session.Apply(new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = points[1], Second = points[2], Value = 6 }), "constraintId");
        var body = Out(await host.Session.Apply(new ExtrudeCommand { SketchId = sketch, Distance = 3 }), "bodyId");
        return (host, body, sketch, length, width);
    }

    private static void Step(AppWindow ui, IReadOnlyList<EdgeValues.Value> values, Guid body, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, [new LiveBody(body, "Extrude", null, true)], body, values: values);
    }

    private static (float X, float Y) Centre(AppWindow ui, string item)
    {
        var rectangle = ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
        return ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
    }

    private static List<InputSample> Tap(AppWindow ui, IReadOnlyList<EdgeValues.Value> values, Guid body, DeviceKind kind, string item)
    {
        var at = Centre(ui, item);
        var (pointer, buttons) = kind == DeviceKind.Mouse ? (0UL, PointerButtons.Left) : (3UL, PointerButtons.None);
        var scene = new List<InputSample>();
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
        {
            scene.AddRange(ui.Route([new PointerSample(kind, 1, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, phase, 0)]));
            ui.Frame(1f / 60f, Display, Vector2.One, [new LiveBody(body, "Extrude", null, true)], body, values: values);
        }
        Step(ui, values, body);
        Step(ui, values, body);
        return scene;
    }

    // Item 3: a tap on the value of a constraint opens its pad, and the apply gives the new value of that constraint of the
    // sketch of the extrude.
    [Fact]
    public void A_Tap_On_A_Length_Opens_Its_Pad_And_The_Apply_Gives_The_New_Value()
    {
        var (body, sketch, constraint) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        IReadOnlyList<EdgeValues.Value> values = [new EdgeValues.Value(EdgeValues.ConstraintKey(constraint), "10.000 mm", new Vector2(700, 300), 10, body, sketch, constraint)];
        using var ui = new AppWindow(Document.Millimetre);
        Step(ui, values, body);
        Step(ui, values, body);

        Tap(ui, values, body, DeviceKind.Touch, values[0].Key);
        Assert.Equal([new PadField("Value", "10")], ui.Pieces.NumberPad.Pad!.Fields);
        Assert.Equal(values[0].Key, ui.Pieces.SizeLabels.Pending);
        foreach (var label in new[] { "Clear", "1", "2", "Apply" })
            Tap(ui, values, body, DeviceKind.Mouse, NumberPad.Item(label));

        Assert.Equal([new SetBodyValueAction(sketch, constraint, 12)], ui.TakeActions());
    }
}
