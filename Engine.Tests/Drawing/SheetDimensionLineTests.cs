using System.Globalization;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Sketch;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Drawing;
using Engine.Core.Export;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;

namespace Engine.Tests.Drawing;

// ADR-0203 (phase R22d, TASK-0504): the line of a dimension of a sheet, the proposal of the places of the dimensions of a view,
// and the line in the SVG. ADR-0203 names this file in its enforced-by field.
//
// The scene: a sketch on XY with a rectangle of 10 by 6 from the origin, a constraint "distance" of 10 on its first line (from
// (0, 0) to (10, 0)), and an extrude of 5; a second sketch on XY with a circle of radius 2 at (30, 3), a constraint "radius" and an
// extrude of 5. A sheet
// has a Top view at (100, 50), a Front view at (100, 120) and a Right view at (200, 120), each at the scale 1 : 1.
public sealed class SheetDimensionLineTests
{
    private const double Close = 1e-6;

    private static readonly double[] Front = [1, 0, 0, 0, 0, 1, 0, -1, 0];
    private static readonly double[] Top = [1, 0, 0, 0, 1, 0, 0, 0, 1];
    private static readonly double[] Right = [0, 1, 0, 0, 0, 1, 1, 0, 0];

    private static readonly (double X, double Y)[] Rectangle = [(0, 0), (10, 0), (10, 6), (0, 6)];

    internal sealed record Scene(DocumentSession Session, ManifoldGeometryBackend Backend, Guid Sheet, Guid Top, Guid Front, Guid Right, Guid Sketch, Guid Length, Guid Radius, Guid Extrude) : IDisposable
    {
        public void Dispose() => Backend.Dispose();
    }

    internal static async Task<Scene> NewScene(bool extrude = true)
    {
        var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend));
        var sheet = await Applied(session, new CreateSheetCommand { SheetName = "Sheet 1" }, "sheetId");
        var top = await Applied(session, View(sheet, Top, 100, 50), "viewId");
        var front = await Applied(session, View(sheet, Front, 100, 120), "viewId");
        var right = await Applied(session, View(sheet, Right, 200, 120), "viewId");
        var sketch = await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var points = new Guid[Rectangle.Length];
        for (var i = 0; i < points.Length; i++)
            points[i] = await Applied(session, new AddSketchPointCommand { SketchId = sketch, X = Rectangle[i].X, Y = Rectangle[i].Y }, "pointId");
        var lines = new Guid[points.Length];
        for (var i = 0; i < lines.Length; i++)
            lines[i] = await Applied(session, new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Length] }, "lineId");
        var length = await Applied(session, new AddSketchConstraintCommand { SketchId = sketch, Kind = "distance", First = lines[0], Value = 10 }, "constraintId");
        var body = extrude ? await Applied(session, new ExtrudeCommand { SketchId = sketch, Distance = 5 }, "bodyId") : Guid.Empty;
        var round = await Applied(session, new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var centre = await Applied(session, new AddSketchPointCommand { SketchId = round, X = 30, Y = 3 }, "pointId");
        var circle = await Applied(session, new AddSketchCircleCommand { SketchId = round, CenterPointId = centre, Radius = 2 }, "circleId");
        var radius = await Applied(session, new AddSketchConstraintCommand { SketchId = round, Kind = "radius", First = circle, Value = 2 }, "constraintId");
        if (extrude)
            await Applied(session, new ExtrudeCommand { SketchId = round, Distance = 5 }, "bodyId");
        return new Scene(session, backend, sheet, top, front, right, sketch, length, radius, body);
    }

    private static AddSheetViewCommand View(Guid sheet, double[] d, double x, double y) => new()
    {
        SheetId = sheet, RightX = d[0], RightY = d[1], RightZ = d[2], UpX = d[3], UpY = d[4], UpZ = d[5], EyeX = d[6], EyeY = d[7], EyeZ = d[8],
        ScaleNumerator = 1, ScaleDenominator = 1, X = x, Y = y,
    };

    internal static async Task<Guid> Applied(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    private static Task<Guid> Place(Scene scene, Guid view, Guid source, string kind, double x, double y)
        => Applied(scene.Session, new PlaceSheetDimensionCommand { SheetId = scene.Sheet, ViewId = view, Source = source, SourceKind = kind, X = x, Y = y }, "dimensionId");

    private static async Task<SheetInfo> Read(Scene scene)
    {
        var result = await scene.Session.Query<SheetInfo>(new GetSheetQuery { SheetId = scene.Sheet });
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!;
    }

    // The line of one dimension of the source at the place in the view, from a read; the dimension then leaves the sheet, because a
    // sheet shows each value one time (ADR-0158 item 1).
    private static async Task<SheetDimensionLine?> LineIn(Scene scene, Guid view, Guid source, string kind, double x, double y)
    {
        var id = await Place(scene, view, source, kind, x, y);
        var line = (await Read(scene)).Dimensions.Single(dimension => dimension.DimensionId == id).Line;
        var removed = await scene.Session.Apply(new RemoveSheetDimensionCommand { SheetId = scene.Sheet, DimensionId = id });
        Assert.Equal(CommandStatus.Applied, removed.Status);
        return line;
    }

    private static string Text(SheetDimensionLine? line)
        => line is null ? "none" : string.Create(CultureInfo.InvariantCulture, $"({Round(line.FromX)}, {Round(line.FromY)}) ({Round(line.ToX)}, {Round(line.ToY)}) {(line.TrueLength ? "true" : "not true")}");

    private static double Round(double value) => Math.Abs(value - Math.Round(value, 6)) < Close ? Math.Round(value, 6) + 0.0 : value;

    // Items 1 and 2: a length goes from one end of its edge to the other on the paper of its view. The edge from (0, 0, 5) to
    // (10, 0, 5) is across the Top view and the Front view, so its length is true there, and along the Right view, so it is not.
    [Fact]
    public async Task A_Length_Gives_The_Ends_Of_Its_Edge_And_True_Where_The_Edge_Is_Across_The_View()
    {
        using var scene = await NewScene();
        List<string> lines =
        [
            Text(await LineIn(scene, scene.Top, scene.Length, "constraint", 100, 40)),
            Text(await LineIn(scene, scene.Front, scene.Length, "constraint", 100, 110)),
            Text(await LineIn(scene, scene.Right, scene.Length, "constraint", 200, 110)),
        ];

        // Top: the box of the lines is 0 to 32 by 0 to 6, so its centre (16, 3) is at (100, 50); the edge is at y = 0.
        Assert.Equal("(84, 47) (94, 47) true", lines[0]);
        // Front: the box is 0 to 32 by 0 to 5, so its centre (16, 2.5) is at (100, 120); the edge is at z = 5.
        Assert.Equal("(84, 122.5) (94, 122.5) true", lines[1]);
        Assert.EndsWith("not true", lines[2]);
    }

    // Items 1 and 2: the distance of an extrude takes a side edge, from z = 0 to z = 5, farthest from the place of the view; a
    // diameter goes through the centre of its circle, between the point of the circle nearest to the place and the opposite one.
    [Fact]
    public async Task A_Distance_Takes_A_Side_Edge_And_A_Diameter_Goes_Through_The_Centre()
    {
        using var scene = await NewScene();
        var distance = await LineIn(scene, scene.Front, scene.Extrude, "distance", 70, 120) ?? throw new InvalidOperationException("No line of the distance.");
        Assert.True(distance.TrueLength);
        Assert.Equal(distance.FromX, distance.ToX, Close);
        Assert.Equal(5, Math.Abs(distance.ToY - distance.FromY), Close);
        Assert.Equal(117.5, Math.Min(distance.FromY, distance.ToY), Close);

        // Top: the centre (30, 3) is at (114, 50), and the point of the circle nearest to (130, 50) is (116, 50).
        Assert.Equal("(112, 50) (116, 50) true", Text(await LineIn(scene, scene.Top, scene.Radius, "constraint", 130, 50)));
        // Front: the circle is seen edge on, so the diameter is not true.
        Assert.EndsWith("not true", Text(await LineIn(scene, scene.Front, scene.Radius, "constraint", 130, 130)));
    }

    // Item 1: a lost dimension and a source with no edge in the design, as a sketch with no extrude, have no line.
    [Fact]
    public async Task A_Lost_Dimension_And_A_Sketch_With_No_Body_Have_No_Line()
    {
        using var scene = await NewScene(extrude: false);
        await Place(scene, scene.Top, scene.Length, "constraint", 100, 40);
        Assert.Null(Assert.Single((await Read(scene)).Dimensions).Line);

        using var extruded = await NewScene();
        await Place(extruded, extruded.Top, extruded.Length, "constraint", 100, 40);
        Assert.NotNull(Assert.Single((await Read(extruded)).Dimensions).Line);
        var deleted = await extruded.Session.Apply(new DeleteSketchItemCommand { SketchId = extruded.Sketch, ItemId = extruded.Length });
        Assert.Equal(CommandStatus.Applied, deleted.Status);
        var lost = Assert.Single((await Read(extruded)).Dimensions);
        Assert.True(lost.Lost);
        Assert.Null(lost.Line);
    }

    private static async Task<SheetDimensionProposals> Proposals(Scene scene, Guid view)
    {
        var result = await scene.Session.Query<SheetDimensionProposals>(new ProposeSheetDimensionsQuery { SheetId = scene.Sheet, ViewId = view });
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!;
    }

    private static async Task<string> Svg(Scene scene)
    {
        var (content, _, error) = await scene.Session.Read((document, _) => SvgExport.Write(document, scene.Sheet));
        Assert.Null(error);
        return System.Text.Encoding.UTF8.GetString(content!);
    }

    private static string Text(SheetDimensionProposal proposal)
        => string.Create(CultureInfo.InvariantCulture, $"{proposal.Label} {proposal.Value} at ({Round(proposal.X)}, {Round(proposal.Y)}) {Text(proposal.Line)}");

    // Items 4 and 5: the proposals of a view are the values whose length is true in it, in the order of the sketches and then of
    // the extrudes. A length goes 10 mm from the middle of its edge, away from the centre of the view; a diameter 10 mm past its
    // circle, on the line from the centre of the view through the centre of the circle. Top shows the length and the diameter;
    // Front shows the length and the distance of the extrude, at the far side edge (x = 0).
    [Fact]
    public async Task A_View_Proposes_Each_True_Value_Beside_Its_Edge()
    {
        using var scene = await NewScene();

        var top = await Proposals(scene, scene.Top);
        var front = await Proposals(scene, scene.Front);

        Assert.Equal((scene.Sheet, scene.Top), (top.SheetId, top.ViewId));
        Assert.Equal(
            ["length 10 at (89, 37) (84, 47) (94, 47) true", "diameter 4 at (126, 50) (112, 50) (116, 50) true"],
            top.Proposals.Select(Text));
        Assert.Equal([scene.Length, scene.Radius], top.Proposals.Select(proposal => proposal.Source));
        Assert.Equal(2, front.Proposals.Count);
        Assert.Equal("length 10 at (89, 132.5) (84, 122.5) (94, 122.5) true", Text(front.Proposals[0]));
        var distance = front.Proposals[1];
        Assert.Equal((scene.Extrude, "distance", "distance", 5.0), (distance.Source, distance.SourceKind, distance.Label, distance.Value));
        Assert.Equal((74.0, 120.0), (Round(distance.X), Round(distance.Y)));
        Assert.Equal((84.0, 84.0), (Round(distance.Line.FromX), Round(distance.Line.ToX)));
    }

    // Items 4 and 5: a value that the sheet shows already is not proposed again, in any view, and a place nearer than 7 mm to an
    // earlier proposal goes 7 mm farther out.
    [Fact]
    public async Task A_Shown_Value_Is_Not_Proposed_And_Close_Places_Move_Out()
    {
        using var scene = await NewScene();
        await Place(scene, scene.Front, scene.Length, "constraint", 89, 132.5);

        Assert.DoesNotContain(scene.Length, (await Proposals(scene, scene.Top)).Proposals.Select(proposal => proposal.Source));

        var line = new SheetDimensionLine(0, 0, 10, 0, true);
        var earlier = new SheetDimensionProposal(Guid.NewGuid(), "constraint", "length", 10, 5, 10, line);
        Assert.Equal((5.0, 17.0), Engine.Core.Queries.ProposeSheetDimensionsQueryHandler.Place(line, "length", (5, -50), [earlier]));
        Assert.Equal((5.0, 10.0), Engine.Core.Queries.ProposeSheetDimensionsQueryHandler.Place(line, "length", (5, -50), []));
        Assert.Equal((5.0, -10.0), Engine.Core.Queries.ProposeSheetDimensionsQueryHandler.Place(line, "length", (5, 50), []));
    }

    // Item 4: a sheet that is not live and a view that is not on the sheet are refused with their codes.
    [Fact]
    public async Task An_Unknown_Sheet_Or_View_Is_Refused()
    {
        using var scene = await NewScene();
        var sheet = await scene.Session.Query<SheetDimensionProposals>(new ProposeSheetDimensionsQuery { SheetId = Guid.NewGuid(), ViewId = scene.Top });
        var view = await scene.Session.Query<SheetDimensionProposals>(new ProposeSheetDimensionsQuery { SheetId = scene.Sheet, ViewId = Guid.NewGuid() });
        Assert.Equal("E-SHEET-NOT-FOUND", sheet.Error?.Code);
        Assert.Equal("E-SHEET-VIEW-NOT-FOUND", view.Error?.Code);
    }

    // Items 4 and 6: the commands of an accepted proposal place each dimension at its proposed place, and GetSheet then gives the
    // line of the proposal; the SVG draws the extension lines, the dimension line with an arrow at each end, and the text above a
    // horizontal line.
    [Fact]
    public async Task An_Accepted_Proposal_Gives_The_Line_In_GetSheet_And_In_The_Svg()
    {
        using var scene = await NewScene();
        var proposal = (await Proposals(scene, scene.Top)).Proposals[0];
        var id = await Place(scene, scene.Top, proposal.Source, proposal.SourceKind, proposal.X, proposal.Y);

        var read = (await Read(scene)).Dimensions.Single(dimension => dimension.DimensionId == id);
        Assert.Equal(proposal.Line, read.Line);

        var strokes = DimensionLines.Strokes(read);
        Assert.Equal(
            ["dimension (84, 46) (84, 35)", "dimension (94, 46) (94, 35)", "arrow (89, 37) (84, 37)", "arrow (89, 37) (94, 37)"],
            strokes.Select(stroke => string.Create(CultureInfo.InvariantCulture, $"{stroke.Kind} ({Round(stroke.FromX)}, {Round(stroke.FromY)}) ({Round(stroke.ToX)}, {Round(stroke.ToY)})")));
        Assert.Equal((89.0, 38.0, "middle"), DimensionLines.TextPlace(read, 3.5));

        var svg = await Svg(scene);
        var group = svg[svg.IndexOf("<g id=\"dimension-lines\"", StringComparison.Ordinal)..];
        group = group[..group.IndexOf("</g>", StringComparison.Ordinal)];
        Assert.Equal(6, group.Split("<path").Length - 1);
        Assert.Contains($"<text id=\"dimension-{id}\" x=\"89\" y=\"{(await Read(scene)).Height - 38}\">10</text>", svg, StringComparison.Ordinal);
    }

    // Item 6: a dimension whose length is not true in its view keeps its text only, centred at its place, as before R22d.
    [Fact]
    public async Task A_Dimension_That_Is_Not_True_Keeps_Its_Text_Only()
    {
        using var scene = await NewScene();
        var id = await Place(scene, scene.Right, scene.Length, "constraint", 200, 110);

        var read = Assert.Single((await Read(scene)).Dimensions);
        Assert.False(read.Line!.TrueLength);
        Assert.Empty(DimensionLines.Strokes(read));
        Assert.Equal((200.0, 110.0, "middle"), DimensionLines.TextPlace(read, 3.5));
        var svg = await Svg(scene);
        Assert.Contains($"<text id=\"dimension-{id}\" x=\"200\" y=\"{(await Read(scene)).Height - 110}\">10</text>", svg, StringComparison.Ordinal);

        // The circle seen edge on in the Front view: its diameter has two distinct points on the paper, and no strokes.
        var diameter = await Place(scene, scene.Front, scene.Radius, "constraint", 130, 130);
        var edgeOn = (await Read(scene)).Dimensions.Single(dimension => dimension.DimensionId == diameter);
        Assert.False(edgeOn.Line!.TrueLength);
        Assert.NotEqual((edgeOn.Line.FromX, edgeOn.Line.FromY), (edgeOn.Line.ToX, edgeOn.Line.ToY));
        Assert.Empty(DimensionLines.Strokes(edgeOn));
        Assert.Equal((130.0, 130.0, "middle"), DimensionLines.TextPlace(edgeOn, 3.5));
    }
}
