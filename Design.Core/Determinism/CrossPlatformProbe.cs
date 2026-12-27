using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Hosting;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Determinism;

// ADR-0074 (phase R14f3, TASK-0233): the probe of anti-objective 16. One log with geometry and solved sketches, its replay,
// and the SHA-256 of the exact bits of each mesh, each bounding box, each solved point and each datum frame. The tests
// of the three desktop runners and the program of the phone run the same code, so the pipeline compares one hash of each
// platform. Until TASK-0233 it was a part of Design.Tests/ReplayDeterminism/CrossPlatformHashTests.cs (TASK-0156), which
// the program of the phone cannot reference. It writes nothing to a log of a document: the replay has its own Document.
public static class CrossPlatformProbe
{
    // Fixed identifiers, so the handles of the bodies are the same on each runner (ADR-0012 §4).
    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    // A cut of a box, and an extrude of a sketch whose constraints the solver solves, with a move of each solid.
    public static IReadOnlyList<Command> Log()
    {
        var (sketch, a, b, c, d) = (Id(10), Id(11), Id(12), Id(13), Id(14));
        var (ab, bc, cd, da) = (Id(21), Id(22), Id(23), Id(24));
        return
        [
            new CreateBoxCommand { CommandId = Id(1), SizeX = 40, SizeY = 30, SizeZ = 10 },
            new CreateBoxCommand { CommandId = Id(2), SizeX = 15.5, SizeY = 15.25, SizeZ = 30 },
            new TranslateCommand { CommandId = Id(3), BodyId = Id(2), Dx = 10.125, Dy = 5.0625, Dz = -3 },
            new SubtractCommand { CommandId = Id(4), MinuendBodyId = Id(1), SubtrahendBodyId = Id(3) },
            new CreateSketchCommand { CommandId = sketch, DatumId = Datums.XZ.Id },
            new AddSketchPointCommand { CommandId = a, SketchId = sketch, X = 0.5, Y = 0.3 },
            new AddSketchPointCommand { CommandId = b, SketchId = sketch, X = 30.4, Y = 0.2 },
            new AddSketchPointCommand { CommandId = c, SketchId = sketch, X = 30.1, Y = 20.6 },
            new AddSketchPointCommand { CommandId = d, SketchId = sketch, X = 0.3, Y = 19.8 },
            new AddSketchLineCommand { CommandId = ab, SketchId = sketch, StartPointId = a, EndPointId = b },
            new AddSketchLineCommand { CommandId = bc, SketchId = sketch, StartPointId = b, EndPointId = c },
            new AddSketchLineCommand { CommandId = cd, SketchId = sketch, StartPointId = c, EndPointId = d },
            new AddSketchLineCommand { CommandId = da, SketchId = sketch, StartPointId = d, EndPointId = a },
            new AddSketchConstraintCommand { CommandId = Id(31), SketchId = sketch, Kind = "horizontal", First = ab },
            new AddSketchConstraintCommand { CommandId = Id(32), SketchId = sketch, Kind = "vertical", First = bc },
            new AddSketchConstraintCommand { CommandId = Id(33), SketchId = sketch, Kind = "horizontal", First = cd },
            new AddSketchConstraintCommand { CommandId = Id(34), SketchId = sketch, Kind = "vertical", First = da },
            new AddSketchConstraintCommand { CommandId = Id(35), SketchId = sketch, Kind = "distance", First = ab, Value = 30 },
            new AddSketchConstraintCommand { CommandId = Id(36), SketchId = sketch, Kind = "distance", First = bc, Value = 20.5 },
            new ExtrudeCommand { CommandId = Id(40), SketchId = sketch, Distance = 12.75 },
            new TranslateCommand { CommandId = Id(41), BodyId = Id(40), Dx = -7.5, Dy = 2.25, Dz = 1 },

            // ADR-0051 item 10 (TASK-0166): a sketch on the side of a slanted line, whose datum has general axes, so
            // manifold_transform multiplies general numbers in native code; then a move of a point of that line, so the
            // datum and the solid on it move.
            new CreateSketchCommand { CommandId = Id(50), DatumId = Datums.XY.Id },
            new AddSketchPointCommand { CommandId = Id(51), SketchId = Id(50), X = 50.25, Y = 0.5 },
            new AddSketchPointCommand { CommandId = Id(52), SketchId = Id(50), X = 71.5, Y = 3.75 },
            new AddSketchPointCommand { CommandId = Id(53), SketchId = Id(50), X = 64.125, Y = 17.5 },
            new AddSketchLineCommand { CommandId = Id(54), SketchId = Id(50), StartPointId = Id(51), EndPointId = Id(52) },
            new AddSketchLineCommand { CommandId = Id(55), SketchId = Id(50), StartPointId = Id(52), EndPointId = Id(53) },
            new AddSketchLineCommand { CommandId = Id(56), SketchId = Id(50), StartPointId = Id(53), EndPointId = Id(51) },
            new ExtrudeCommand { CommandId = Id(57), SketchId = Id(50), Distance = 9.5 },
            new CreateDatumCommand { CommandId = Id(58), FeatureId = Id(57), Element = "side", ItemId = Id(55) },
            new CreateSketchCommand { CommandId = Id(60), DatumId = Id(58) },
            new AddSketchPointCommand { CommandId = Id(61), SketchId = Id(60), X = 1.5, Y = 1.25 },
            new AddSketchPointCommand { CommandId = Id(62), SketchId = Id(60), X = 6.75, Y = 1.5 },
            new AddSketchPointCommand { CommandId = Id(63), SketchId = Id(60), X = 4.25, Y = 6.125 },
            new AddSketchLineCommand { CommandId = Id(64), SketchId = Id(60), StartPointId = Id(61), EndPointId = Id(62) },
            new AddSketchLineCommand { CommandId = Id(65), SketchId = Id(60), StartPointId = Id(62), EndPointId = Id(63) },
            new AddSketchLineCommand { CommandId = Id(66), SketchId = Id(60), StartPointId = Id(63), EndPointId = Id(61) },
            new ExtrudeCommand { CommandId = Id(67), SketchId = Id(60), Distance = 3.25 },

            // ADR-0052 item 10 (TASK-0167): a sketch on XZ with the projection of an edge of the end cap of the extrude on the
            // slanted side, and of a vertex of the base; the move below moves both.
            new CreateSketchCommand { CommandId = Id(70), DatumId = Datums.XZ.Id },
            new AddSketchReferenceCommand { CommandId = Id(71), SketchId = Id(70), FeatureId = Id(67), Element = "endEdge", ItemId = Id(64) },
            new AddSketchReferenceCommand { CommandId = Id(72), SketchId = Id(70), FeatureId = Id(57), Element = "endVertex", ItemId = Id(53) },
            new MoveSketchPointCommand { CommandId = Id(68), SketchId = Id(50), PointId = Id(53), X = 63.5, Y = 18.25 },

            // Finding E161 of the codebase review of 2026-11-06 (d) (TASK-0242): the polygon of a circle of ADR-0040 item 2
            // and the cylinder of ADR-0076, with + - * / sqrt only, and a cut of the one by the other after a move, so the
            // four platforms compare the bits of the 64 vertices.
            new CreateSketchCommand { CommandId = Id(80), DatumId = Datums.XY.Id },
            new AddSketchPointCommand { CommandId = Id(81), SketchId = Id(80), X = 90.25, Y = 10.5 },
            new AddSketchCircleCommand { CommandId = Id(82), SketchId = Id(80), CenterPointId = Id(81), Radius = 6.125 },
            new ExtrudeCommand { CommandId = Id(83), SketchId = Id(80), Distance = 7.5 },
            new CreateCylinderCommand { CommandId = Id(84), Radius = 4.75, Height = 20 },
            new TranslateCommand { CommandId = Id(85), BodyId = Id(84), Dx = 90.25, Dy = 10.5, Dz = 1 },
            new SubtractCommand { CommandId = Id(86), MinuendBodyId = Id(83), SubtrahendBodyId = Id(85) },

            // ADR-0089 item 5 (phase K5f, TASK-0299): the closed meshes of the cone, the sphere and the torus, from the table of
            // the circle with + - * / sqrt only, a cut of the cone by a moved cylinder, and a move of each body, so the four
            // platforms compare the bits of each vertex of the new primitives. A cut by the sphere would run the exact kernel
            // on 3968 triangles, which took more than two minutes on the emulator (run 42444929625).
            new CreateConeCommand { CommandId = Id(90), Radius = 3.25, Height = 6.5 },
            new CreateCylinderCommand { CommandId = Id(91), Radius = 1.25, Height = 10 },
            new TranslateCommand { CommandId = Id(92), BodyId = Id(91), Dx = 0.5, Dy = 0.25, Dz = 2.125 },
            new SubtractCommand { CommandId = Id(93), MinuendBodyId = Id(90), SubtrahendBodyId = Id(92) },
            new TranslateCommand { CommandId = Id(94), BodyId = Id(93), Dx = 120.5, Dy = 4.25, Dz = 3.25 },
            new CreateTorusCommand { CommandId = Id(95), Radius = 5.5, TubeRadius = 1.25 },
            new TranslateCommand { CommandId = Id(96), BodyId = Id(95), Dx = 140.75, Dy = -6.5, Dz = 1.25 },
            new CreateSphereCommand { CommandId = Id(97), Radius = 2.375 },
            new TranslateCommand { CommandId = Id(98), BodyId = Id(97), Dx = 160.5, Dy = 8.25, Dz = 2.375 },

            // ADR-0112 item 8 (TASK-0335): a turn of a box by a general quaternion, so manifold_transform multiplies the nine
            // numbers of the turn in native code, and a datum on a face after the turn, whose frame the engine turns.
            new CreateBoxCommand { CommandId = Id(100), SizeX = 12.5, SizeY = 7.25, SizeZ = 3.5 },
            new RotateCommand { CommandId = Id(101), BodyId = Id(100), Qw = 1, Qx = 2, Qy = 3, Qz = 4 },
            new CreateDatumCommand { CommandId = Id(102), FeatureId = Id(100), Element = "+z" },
            new TranslateCommand { CommandId = Id(103), BodyId = Id(101), Dx = 180.5, Dy = 2.25, Dz = 1.5 },

            // ADR-0181 item 9 (phase K16, TASK-0433): a union and an intersection of two boxes that overlap after a move, so
            // the four platforms compare the bits of the meshes of manifold_union and manifold_intersection.
            new CreateBoxCommand { CommandId = Id(110), SizeX = 8.5, SizeY = 6.25, SizeZ = 4.75 },
            new CreateBoxCommand { CommandId = Id(111), SizeX = 5.125, SizeY = 9.5, SizeZ = 3.25 },
            new TranslateCommand { CommandId = Id(112), BodyId = Id(111), Dx = 2.375, Dy = 1.5, Dz = 1.125 },
            new UnionCommand { CommandId = Id(113), FirstBodyId = Id(110), SecondBodyId = Id(112) },
            new TranslateCommand { CommandId = Id(114), BodyId = Id(113), Dx = 200.5, Dy = -3.25, Dz = 2.5 },
            new CreateBoxCommand { CommandId = Id(115), SizeX = 7.25, SizeY = 5.5, SizeZ = 6.125 },
            new CreateBoxCommand { CommandId = Id(116), SizeX = 4.5, SizeY = 8.75, SizeZ = 2.375 },
            new TranslateCommand { CommandId = Id(117), BodyId = Id(116), Dx = -1.625, Dy = 0.75, Dz = 1.5 },
            new IntersectCommand { CommandId = Id(118), FirstBodyId = Id(115), SecondBodyId = Id(117) },
            new TranslateCommand { CommandId = Id(119), BodyId = Id(118), Dx = 220.25, Dy = 4.5, Dz = 1.25 },

            // ADR-0191 item 6 (phase P11.0, TASK-0474): two boxes placed by general quaternions and a cut of the one by the
            // other, so the four platforms compare the bits of the relative placement, of the operand that manifold_transform
            // moves into the frame of the first box, and of the triangles with the placement.
            new CreateBoxCommand { CommandId = Id(120), SizeX = 9.5, SizeY = 6.75, SizeZ = 4.25 },
            new CreateBoxCommand { CommandId = Id(121), SizeX = 3.5, SizeY = 3.25, SizeZ = 12 },
            new PlaceBodyCommand { CommandId = Id(122), BodyId = Id(120), Qw = 0.9, Qx = 0.3, Qy = -0.2, Qz = 0.25, Dx = 240.5, Dy = 3.25, Dz = 2 },
            new PlaceBodyCommand { CommandId = Id(123), BodyId = Id(121), Qw = 0.7, Qx = -0.1, Qy = 0.4, Qz = 0.2, Dx = 241.25, Dy = 3.5, Dz = 2.5 },
            new SubtractCommand { CommandId = Id(124), MinuendBodyId = Id(120), SubtrahendBodyId = Id(121) },

            // ADR-0193 items 3 to 6 (phase P11a, TASK-0479): a placed root, a pivot with a turn of cos < 0 and a slider under it,
            // so the four platforms compare the bits of the frames, of the turn of a cosine and a sine, and of the tree.
            new CreateBoxCommand { CommandId = Id(125), SizeX = 6.5, SizeY = 4.25, SizeZ = 3 },
            new CreateBoxCommand { CommandId = Id(126), SizeX = 2.5, SizeY = 1.75, SizeZ = 5.125 },
            new CreateBoxCommand { CommandId = Id(127), SizeX = 1.5, SizeY = 1.25, SizeZ = 1.375 },
            new AddJointCommand
            {
                CommandId = Id(128), Kind = "pivot", ParentBodyId = Id(125), ParentFeatureId = Id(125), ParentElement = "+x",
                ChildBodyId = Id(126), ChildFeatureId = Id(126), ChildElement = "-z", Cos = 0.3, Sin = 0.7,
            },
            new AddJointCommand
            {
                CommandId = Id(129), Kind = "slider", ParentBodyId = Id(126), ParentFeatureId = Id(126), ParentElement = "+y",
                ChildBodyId = Id(127), ChildFeatureId = Id(127), ChildElement = "-x", Distance = 0.625,
            },
            new PlaceBodyCommand { CommandId = Id(130), BodyId = Id(125), Qw = 0.8, Qx = -0.35, Qy = 0.15, Qz = 0.45, Dx = 260.5, Dy = 2.25, Dz = 1.75 },
            new SetJointValueCommand { CommandId = Id(131), JointId = Id(128), Cos = -0.45, Sin = 0.2 },

            // ADR-0198 item 8 (phase K23, TASK-0496): a box turned by a general quaternion, so its faces have general normals, then
            // placed by another one, with a blind hole on the top and a through hole on the side. The four platforms compare the
            // bits of the frame of each tool, from + - * / and sqrt only, of the projection of each point on its face, and of the
            // cuts. Each point is a point of the face in the Document.
            new CreateBoxCommand { CommandId = Id(150), SizeX = 14.5, SizeY = 9.25, SizeZ = 6.5 },
            HoleTurn,
            new PlaceBodyCommand { CommandId = Id(152), BodyId = Id(151), Qw = HolePlacement.Qw, Qx = HolePlacement.Qx, Qy = HolePlacement.Qy, Qz = HolePlacement.Qz, Dx = HolePlacement.Dx, Dy = HolePlacement.Dy, Dz = HolePlacement.Dz },
            HoleAt(153, Id(151), "+z", (2.5, -1.25, 3.25), 3.25, 2.75),
            HoleAt(154, Id(153), "+x", (7.25, 1.5, -0.75), 2, null),

            // ADR-0228 items 1, 3 and 5 (phase P11c1, TASK-0540): a board placed by hand with a general quaternion and joined as
            // placed by a pivot to a side, then turned; a third box on a frame from numbers on the side and a rim from numbers on
            // the box; then a Translate and a Rotate of the side, which carry the two children and the frames.
            new CreateBoxCommand { CommandId = Id(155), SizeX = 1.5, SizeY = 7.25, SizeZ = 9.5 },
            new CreateBoxCommand { CommandId = Id(156), SizeX = 8.75, SizeY = 6.5, SizeZ = 1.25 },
            new PlaceBodyCommand { CommandId = Id(157), BodyId = Id(156), Qw = 0.85, Qx = 0.15, Qy = -0.3, Qz = 0.4, Dx = 280.25, Dy = 1.5, Dz = 3.75 },
            new AddJointCommand { CommandId = Id(158), Kind = "pivot", ParentBodyId = Id(155), ParentFeatureId = Id(155), ParentElement = "+x", ChildBodyId = Id(156), AsPlaced = true },
            new SetJointValueCommand { CommandId = Id(159), JointId = Id(158), Cos = -0.6, Sin = 0.45 },
            new CreateBoxCommand { CommandId = Id(160), SizeX = 2.25, SizeY = 2.5, SizeZ = 3.125 },
            new AddJointCommand
            {
                CommandId = Id(161), Kind = "fixed", ParentBodyId = Id(155), ParentMesh = "frame",
                ParentX1 = -0.75, ParentY1 = 1.25, ParentZ1 = 2.5, ParentX2 = -1, ParentY2 = 0.125, ParentZ2 = 0.25, ParentX3 = 0.5, ParentY3 = 3.75, ParentZ3 = -1.5,
                ChildBodyId = Id(160), ChildMesh = "rim",
                ChildX1 = 1.125, ChildY1 = 0, ChildZ1 = -1.5625, ChildX2 = -0.5, ChildY2 = 1.25, ChildZ2 = -1.5625, ChildX3 = 0.25, ChildY3 = -1.0, ChildZ3 = -1.5625,
            },
            new TranslateCommand { CommandId = Id(162), BodyId = Id(155), Dx = 1.25, Dy = -0.5, Dz = 2.0625 },
            new RotateCommand { CommandId = Id(163), BodyId = Id(162), Qw = 0.6, Qx = -0.2, Qy = 0.35, Qz = 0.5 },

            // ADR-0231 items 2 to 4 (phase P11c2, TASK-0543): a board placed by hand with a general quaternion and put on a side by
            // a planar joint, which keeps its place along the face and its nearest turn; then a value of five parts; a box on the
            // board with the alignment "same"; then a Translate of the side, which carries the board and the box.
            new CreateBoxCommand { CommandId = Id(164), SizeX = 1.25, SizeY = 8.5, SizeZ = 9.75 },
            new CreateBoxCommand { CommandId = Id(165), SizeX = 7.5, SizeY = 5.25, SizeZ = 0.875 },
            new PlaceBodyCommand { CommandId = Id(166), BodyId = Id(165), Qw = 0.7, Qx = 0.2, Qy = 0.45, Qz = -0.35, Dx = 300.5, Dy = 2.75, Dz = 4.25 },
            new AddJointCommand
            {
                CommandId = Id(167), Kind = "planar", ParentBodyId = Id(164), ParentFeatureId = Id(164), ParentElement = "+x",
                ChildBodyId = Id(165), ChildFeatureId = Id(165), ChildElement = "-z", Distance = 0.25,
            },
            new SetJointValueCommand { CommandId = Id(168), JointId = Id(167), Cos = -0.35, Sin = 0.8, U = 1.75, V = -0.625 },
            new CreateBoxCommand { CommandId = Id(169), SizeX = 1.5, SizeY = 1.25, SizeZ = 0.75 },
            new AddJointCommand
            {
                CommandId = Id(170), Kind = "planar", ParentBodyId = Id(165), ParentFeatureId = Id(165), ParentElement = "+z",
                ChildBodyId = Id(169), ChildFeatureId = Id(169), ChildElement = "+z", Alignment = "same", Distance = -0.5,
            },
            new TranslateCommand { CommandId = Id(171), BodyId = Id(164), Dx = 0.75, Dy = 1.5, Dz = -1.125 },
        ];
    }

    // ADR-0198 item 8: the turn and the placement of the box of the holes of the probe.
    private static readonly RotateCommand HoleTurn = new() { CommandId = Id(151), BodyId = Id(150), Qw = 0.75, Qx = 0.25, Qy = 0.5, Qz = -0.375 };
    private static readonly BodyPlacement HolePlacement = new(0.85, 0.2, -0.3, 0.35, 280.5, 1.25, 2.5);

    // ADR-0198 item 8: a hole on the face of the box 150 at the point of the face in the frame of the box, which goes into the
    // Document by the turn and the placement.
    private static HoleCommand HoleAt(int id, Guid body, string element, (double X, double Y, double Z) local, double diameter, double? depth)
    {
        var (tx, ty, tz) = RotateCommandHandler.Turn(HoleTurn)!.Value.Apply(local.X, local.Y, local.Z);
        var (x, y, z) = Placements.Apply(HolePlacement, tx, ty, tz);
        return new HoleCommand { CommandId = Id(id), BodyId = body, FeatureId = Id(150), Element = element, X = x, Y = y, Z = z, Diameter = diameter, Depth = depth };
    }

    // Each line of the text ends with a line feed on each platform: AppendLine writes Environment.NewLine,
    // and the first runs of the pipeline gave Windows its own hash with equal numbers (TASK-0156).
    //
    // The text of the state: each live body in the order of its handle, with the bits of its bounding box and of
    // each position and its indices, then each sketch with the bits of each point. The first line of the file is
    // the SHA-256 of this text; the lines of the bounding boxes and of the points follow, so a person can read a
    // difference.
    public static (string Hash, IReadOnlyList<string> Lines) State(Document document, IGeometryBackend backend)
    {
        static string Short(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
        static string Bits(double value) => BitConverter.DoubleToInt64Bits(value).ToString("x16", CultureInfo.InvariantCulture);
        var query = backend.TryGet<IGeometryQuery>()!;
        var tessellation = backend.TryGet<ITessellationOps>()!;
        var text = new StringBuilder();
        var lines = new List<string>();
        foreach (var body in document.Bodies.OrderBy(body => body.Handle.Id))
        {
            // ADR-0191 item 7: the box and the triangles in the Document, with the placement of the body.
            var box = Placements.Box(backend, query, body);
            var line = $"body {body.Handle.Id} {body.Kind} box {string.Join(" ", new[] { box.MinX, box.MinY, box.MinZ, box.MaxX, box.MaxY, box.MaxZ }.Select(Bits))}";
            var mesh = Placements.Tessellate(tessellation, body);
            var positions = string.Join(" ", mesh.Positions.Select(Bits));
            var indices = string.Join(" ", mesh.Indices);
            // A short hash of the positions and of the indices, so a difference between two runners names its part.
            lines.Add($"{line} positions {mesh.Positions.Length} {Short(positions)} indices {mesh.Indices.Length} {Short(indices)}");
            text.Append(line).Append('\n');
            text.Append(positions).Append('\n');
            text.Append(indices).Append('\n');
        }

        foreach (var sketch in document.Sketches.OrderBy(sketch => sketch.Id))
        {
            foreach (var point in sketch.Points.OrderBy(point => point.Id))
            {
                var line = $"point {sketch.Id} {point.Id} {Bits(point.X)} {Bits(point.Y)}";
                lines.Add(line);
                text.Append(line).Append('\n');
            }
        }

        // ADR-0051 item 10 (TASK-0166): the bits of the frame of each datum.
        foreach (var datum in document.Datums.OrderBy(datum => datum.Id))
        {
            var (o, u, v, n) = (datum.Frame.Origin, datum.Frame.U, datum.Frame.V, datum.Frame.Normal);
            var line = $"datum {datum.Id} {string.Join(" ", new[] { o.X, o.Y, o.Z, u.X, u.Y, u.Z, v.X, v.Y, v.Z, n.X, n.Y, n.Z }.Select(Bits))}";
            lines.Add(line);
            text.Append(line).Append('\n');
        }

        return (Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))), lines);
    }

    // ADR-0083 (phase P9b, TASK-0258): the bracket of the demonstration "Open the same STL on desktop and Android", made
    // with the commands of the engine: an L profile on the plane YZ (U along +y, V along +z, the normal along +x), extruded
    // by 60, so the base is 60 by 40 by 4 and the wall is 4 thick and 30 high, and two holes of 6 mm through the base at
    // x = 15 and x = 45, y = 24. Its STL export is the file testdata/stl/bracket.stl.
    public static IReadOnlyList<Command> BracketLog()
    {
        var sketch = Id(100);
        (double U, double V)[] profile = [(0, 0), (40, 0), (40, 4), (4, 4), (4, 30), (0, 30)];
        var log = new List<Command> { new CreateSketchCommand { CommandId = sketch, DatumId = Datums.YZ.Id } };
        for (var i = 0; i < profile.Length; i++)
            log.Add(new AddSketchPointCommand { CommandId = Id(101 + i), SketchId = sketch, X = profile[i].U, Y = profile[i].V });
        for (var i = 0; i < profile.Length; i++)
            log.Add(new AddSketchLineCommand { CommandId = Id(111 + i), SketchId = sketch, StartPointId = Id(101 + i), EndPointId = Id(101 + ((i + 1) % profile.Length)) });
        log.Add(new ExtrudeCommand { CommandId = Id(120), SketchId = sketch, Distance = 60 });
        var body = Id(120);
        foreach (var (hole, x) in new[] { (130, 15.0), (140, 45.0) })
        {
            log.Add(new CreateCylinderCommand { CommandId = Id(hole), Radius = 3, Height = 10 });
            log.Add(new TranslateCommand { CommandId = Id(hole + 1), BodyId = Id(hole), Dx = x, Dy = 24, Dz = 2 });
            log.Add(new SubtractCommand { CommandId = Id(hole + 2), MinuendBodyId = body, SubtrahendBodyId = Id(hole + 1) });
            body = Id(hole + 2);
        }

        return log;
    }

    // The STL export of the bracket, the bytes of testdata/stl/bracket.stl.
    public static async Task<byte[]> BracketStl(IGeometryBackend backend, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(backend);
        var registry = new CommandRegistry();
        HandlerCatalog.RegisterAll(registry, new QueryRegistry());
        var replay = await Replay.ReplayLog(BracketLog(), registry, backend, ct).ConfigureAwait(false);
        var (content, error) = StlExport.Write(replay.Document, backend);
        return content ?? throw new InvalidOperationException($"The export of the bracket failed: {error?.Code} {error?.Message}");
    }

    // ADR-0083: the import of the bracket and of its first half, the file testdata/stl/bracket-damaged.stl, through a bus
    // as a host applies them; the first gives a mesh body and the second a refusal. The lines name the triangles and the
    // code, so the four platforms compare them.
    public static async Task<(string Hash, IReadOnlyList<string> Lines)> Import(IGeometryBackend backend, byte[] stl, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(stl);
        var assets = new AssetBytes();
        var (good, cut) = (assets.Add(stl), assets.Add(stl[..(stl.Length / 2)]));
        var kit = DesignHosting.CreateDefault(backend, assets: assets);
        var bus = kit.CreateCommandBus();
        var imported = await bus.Apply(new ImportStlCommand { CommandId = Id(200), Asset = good, BodyName = "bracket.stl" }, ct).ConfigureAwait(false);
        var damaged = await bus.Apply(new ImportStlCommand { CommandId = Id(201), Asset = cut, BodyName = "bracket-damaged.stl" }, ct).ConfigureAwait(false);
        if (imported.Status != CommandStatus.Applied || damaged.Status != CommandStatus.Rejected)
            throw new InvalidOperationException($"The import of the bracket gave {imported.Status} {imported.Error?.Code}, and of its half {damaged.Status}.");

        // ADR-0209 item 3 (phase K26, TASK-0515): a second bracket on a pivot of two mesh frames, a rim of three general points on
        // the first bracket and a frame on the second. The state holds no frame of a joint, so the four platforms compare the
        // placed triangles of the second bracket, which come from the centre of the circle and the normals, with + - * / and sqrt only.
        var pinned = await bus.Apply(new ImportStlCommand { CommandId = Id(202), Asset = good, BodyName = "bracket-pinned.stl" }, ct).ConfigureAwait(false);
        var pivot = await bus.Apply(new AddJointCommand
        {
            CommandId = Id(203), Kind = "pivot", ParentBodyId = Id(200), ParentMesh = "rim",
            ParentX1 = 15.25, ParentY1 = 27, ParentZ1 = 0.5, ParentX2 = 12.125, ParentY2 = 24, ParentZ2 = 0.75, ParentX3 = 15, ParentY3 = 21, ParentZ3 = 0.625,
            ChildBodyId = Id(202), ChildMesh = "frame",
            ChildX1 = 45, ChildY1 = 24, ChildZ1 = 4, ChildX2 = 0.125, ChildY2 = -0.25, ChildZ2 = 1, ChildX3 = 48, ChildY3 = 24.5, ChildZ3 = 4,
            Cos = -0.6, Sin = 0.8,
        }, ct).ConfigureAwait(false);
        if (pinned.Status != CommandStatus.Applied || pivot.Status != CommandStatus.Applied)
            throw new InvalidOperationException($"The second bracket gave {pinned.Status} {pinned.Error?.Code}, and its pivot {pivot.Status} {pivot.Error?.Code}.");

        var (hash, lines) = State(kit.Document, backend);
        var triangles = backend.TryGet<ITessellationOps>()!.Tessellate(new BodyHandle(Id(200))).Indices.Length / 3;
        var summary = $"stl bracket.stl triangles {triangles} bracket-damaged.stl {damaged.Error?.Code}";
        return (Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{hash}\n{summary}\n"))), [.. lines, summary]);
    }

    // The replay of the log on the backend, and the hash and the lines of its state. Since TASK-0258 the hash holds the
    // export and the import of the bracket too (ADR-0083), so the pipeline compares the STL reader of each platform.
    public static async Task<(string Hash, IReadOnlyList<string> Lines, ReplayResult Replay)> Run(IGeometryBackend backend, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(backend);
        var registry = new CommandRegistry();
        HandlerCatalog.RegisterAll(registry, new QueryRegistry());
        var replay = await Replay.ReplayLog(Log(), registry, backend, ct).ConfigureAwait(false);
        var (hash, lines) = await WithStl(backend, State(replay.Document, backend), ct).ConfigureAwait(false);
        return (hash, lines, replay);
    }

    // The hash and the lines of a state, with the export and the import of the bracket (ADR-0083): the desktop test and
    // the program of the phone both take their hash from here, so the four platforms compare the same text.
    public static async Task<(string Hash, IReadOnlyList<string> Lines)> WithStl(IGeometryBackend backend, (string Hash, IReadOnlyList<string> Lines) state, CancellationToken ct = default)
    {
        var (stlHash, stlLines) = await Import(backend, await BracketStl(backend, ct).ConfigureAwait(false), ct).ConfigureAwait(false);
        string[] motions = [.. Motions.Select(name => $"motion {name} {MotionHash(name)}")];
        var provenance = Provenance(backend);
        var combined = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{state.Hash}\n{stlHash}\n{string.Join('\n', motions)}\n{provenance}\n")));
        return (combined, [.. state.Lines, .. stlLines, .. motions, provenance]);
    }

    private static T Need<T>(IGeometryBackend backend) where T : class
        => backend.TryGet<T>() ?? throw new InvalidOperationException($"The backend has no {typeof(T).Name}.");

    // ADR-0880: a skin of eight triangles that two copies of one box cut. The line holds each point, each triangle, its
    // source and its face. The number of a source changes from run to run, so the line gives the place of the source.
    private static string Provenance(IGeometryBackend backend)
    {
        var provenance = Need<IProvenanceOps>(backend);
        var cuts = Need<IBooleanOps>(backend);
        BodyHandle skin = new(Guid.NewGuid()), box = new(Guid.NewGuid());
        Need<ISolidMeshOps>(backend).CreateSolid(skin, [130.1, -50, 17, 70.2, -50, 17, 100, -28.3, 17, 100, -72.4, 17, 100, -50, 32.6, 100, -50, 1.7],
            [0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5]);
        Need<IMeshOps>(backend).CreateBox(box, new BoxParameters(5.1, 6.3, 8.7));
        List<uint> sources = [provenance.Trace(skin).Sources[0]];
        var body = skin;
        foreach (var x in (double[])[88.3, 105.9])
        {
            BodyHandle moved = new(Guid.NewGuid()), tool = new(Guid.NewGuid()), cut = new(Guid.NewGuid());
            Need<ITransformOps>(backend).Translate(moved, box, x, -50.7, 22.35);
            provenance.MarkSource(tool, moved);
            sources.Add(provenance.Trace(tool).Sources[0]);
            cuts.Subtract(cut, body, tool);
            body = cut;
        }

        var (mesh, from, faces) = provenance.Trace(body);
        var text = string.Join(' ', mesh.Positions.Select(BitConverter.DoubleToInt64Bits)) + '\n' + string.Join(' ', mesh.Indices)
            + '\n' + string.Join(' ', from.Select(id => sources.IndexOf(id))) + '\n' + string.Join(' ', faces);
        return $"provenance {mesh.TriangleCount} {Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))}";
    }

    // Case MOT-34 (docs/design/sheets/pieces-reliees.md, section 8.2): the motions of five cases with fixed steps. Since TASK-1713 they are in the hash of the
    // probe, so the program of the phone calculates them too. SameBitsTests holds the expected text of each one.
    private static readonly string[] Motions = ["MOT-06", "MOT-12", "MOT-19", "MOT-21", "MOT-25"];

    private const double Gravity = 9.81;
    private const double Degree = Math.PI / 180;

    private static JointFrame At(double x, double y = 0) => new(new(x, y, 0), new(1, 0, 0, 0));

    private static LinkedPart Part(BodyMass mass) => new(mass, ValueState.Typed);

    // Points of 1 kg that hang at 1 m from each other.
    private static LinkedParts Pendulum(int count) => new(
        [Part(default), .. Enumerable.Repeat(Part(new(1, new(0, -1, 0), default)), count)],
        [.. Enumerable.Range(0, count).Select(i => new LinkedJoint($"joint {i}", JointKind.Pivot, i, i + 1, At(0, i == 0 ? 0 : -1), At(0)))], 0, At(0), new(0, -Gravity, 0));

    // A mass that slides down along x.
    private static LinkedParts Sliding(double mass)
    {
        var alongX = new JointFrame(default, UnitQuaternion.About(new(0, 1, 0), Math.PI / 2));
        return new([Part(default), Part(new(mass, default, default))], [new("joint 0", JointKind.Slider, 0, 1, alongX, alongX)], 0, At(0), new(Gravity, 0, 0));
    }

    // Two bars of 100 mm along x with a height of 20 mm. The servo of the knee is a point at the end of the first one.
    private static LinkedParts Leg()
    {
        const double across = 0.0496 * (0.1 * 0.1 + 0.02 * 0.02) / 12;
        var bar = new BodyMass(0.0496, new(0.05, 0, 0), new(0, across, across, 0, 0, 0));
        return new([Part(default), Part(bar + new BodyMass(0.055, new(0.1, 0, 0), default)), Part(bar)],
            [new("hip", JointKind.Pivot, 0, 1, At(0), At(0)), new("knee", JointKind.Pivot, 1, 2, At(0.1), At(0))], 0, At(0), new(0, -Gravity, 0));
    }

    private static JointMotor Screw()
    {
        var (side, line) = Transmission.ScrewWithFriction(8e-3, 7e-3, 0.2).AtJoint(new((0, 1), (2e4, 1), (3e4, 0)), 1e-6, 0);
        return new(0, side, line, JointOrder.Hold(0).Release(1), ValueState.Typed);
    }

    // Three steps of the leg in 2.4 s.
    private static JointMotor[] LegMotors()
    {
        const double step = 2.4 / 3; // It is not the same double as 0.8.
        var (hip, knee) = (JointOrder.Hold(-95 * Degree), JointOrder.Hold(-30 * Degree));
        for (var i = 0; i < 3; i++)
        {
            hip = hip.GoTo(-55 * Degree, step / 2).GoTo(-95 * Degree, step / 2);
            knee = knee.GoTo(-70 * Degree, step / 4).GoTo(-30 * Degree, step / 4).Wait(step / 2);
        }
        JointMotor Servo(JointOrder order, int joint) => new(joint, new(0.024, 0.05), SpeedLine.Of(1.9123, 312.5 * Degree), order, ValueState.Typed);
        return [Servo(hip, 0), Servo(knee, 1)];
    }

    // The start, the duration and the count of the steps. The steps are those of a middle run: a step that is cut is in the cases 21 and 25.
    private static (MotionStep Motion, double[] Start, double Duration, int Steps) Motion(string name) => name switch
    {
        "MOT-06" => (new(Pendulum(1), [], []), [Math.PI / 2], 1, 1024),
        "MOT-12" => (new(Sliding(50 / Gravity), [], [], motors: [Screw()]), [0], 1, 500),
        "MOT-19" => (new(Pendulum(2), [], []), [2, 0], 2, 1000),
        "MOT-21" => (new(Leg(), [], [], null, [new(0, 0.01, 0.01, ValueState.Typed), new(1, 0.01, 0.01, ValueState.Typed)]), [1 - Math.PI / 2, 0.5], 1, 500),
        "MOT-25" => (new(Leg(), [], [], motors: LegMotors()), [-95 * Degree, -30 * Degree], 2.4, 960),
        _ => throw new ArgumentException("This case has no motion here.", nameof(name)),
    };

    // For each part of each step: the time at its end, the place and the speed of each joint, the effort of each joint, what its friction or its motor
    // gives, and the effort of its motor when it has one. Each number has its eight bytes, the lowest one first.
    public static string MotionHash(string name)
    {
        var (motion, start, duration, steps) = Motion(name);
        var state = new MotionState(0, start, new double[start.Length], []);
        var numbers = new List<double>();
        for (var i = 0; i < steps; i++)
        {
            var parts = motion.Next(state with { Time = duration * i / steps }, duration / steps, out var fault)
                ?? throw new InvalidOperationException($"{name} stops at the step {i}: {fault}");
            foreach (var part in parts)
                numbers.AddRange([part.End.Time, .. part.End.Values, .. part.End.Speeds, .. part.Forces.Select(force => force.Effort), .. part.Pushes, .. part.Motors]);
            state = parts[^1].End;
        }
        return HashOf(numbers);
    }

    public static string HashOf(List<double> numbers)
    {
        var bytes = new byte[8 * numbers.Count];
        for (var i = 0; i < numbers.Count; i++)
            System.Buffers.Binary.BinaryPrimitives.WriteDoubleLittleEndian(bytes.AsSpan(8 * i), numbers[i]);
        return Convert.ToHexString(SHA256.HashData(bytes))[..32];
    }
}
