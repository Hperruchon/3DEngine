using Engine.Contracts;
using Engine.Contracts.Fasteners;
using Engine.Contracts.Requirements;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Queries;

namespace Engine.Tests.Assembly;

// ADR-0267 (row R28, TASK-0583): the agent of the end-to-end scenario of the bookcase, as a script that sends commands and reads
// queries only, as a client of the surface does (criterion C1 of the design file of 2026-11-15). From a brief of sizes it builds
// one module of four panels: a shelf, two sides that it places on the ends of the shelf by connectors, and a back that it places
// on the rear face of the shelf by connectors. A screw goes through the back into the shelf. A linear pattern of each panel uses
// the module three times. Two requirements give the least gap between two panels and the load of a shelf, which waits for a
// physical test (C11).
internal static class BookcaseModuleCase
{
    // The brief, in mm: the inside width of a module (the length of the shelf), the depth, the height of a side, the thickness of a
    // panel and of the back, and the pitch of the modules along x.
    internal sealed record Brief(double Width = 600, double Depth = 300, double Height = 700, double Panel = 18, double Back = 6, double Pitch = 700, int Modules = 3);

    // The least gap of two panels that do not touch, in mm, and the load of one shelf, in N.
    internal const double LeastGap = 10;
    internal const double ShelfLoad = 200;

    // The screw: an M5 of 30 through a clearance hole of 5.5 in the back, into a tapped hole of 4.2 and 30 deep in the shelf.
    internal const double Clearance = 5.5;
    internal const double Tapped = 4.2;
    internal const double TappedDepth = 30;
    internal const double ScrewLength = 30;

    // The module that the agent built: the live body of each panel, the feature of the box of each panel, the screw, the two
    // requirements, the pattern of each panel, and the count of commands that the agent sent.
    internal sealed record Module(
        Guid Shelf, Guid Left, Guid Right, Guid Back,
        Guid ShelfBox, Guid BackBox,
        Guid Screw, Guid GapRule, Guid Load,
        IReadOnlyList<Guid> Patterns,
        int Commands)
    {
        public IReadOnlyList<Guid> Sources => [Shelf, Left, Right, Back];
    }

    // Builds the module and its copies from the brief.
    internal static async Task<Module> Build(DocumentSession session, Brief brief)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(brief);
        var sent = 0;
        async Task<CommandResult> Send(Command command)
        {
            sent++;
            var result = await session.Apply(command);
            if (result.Status != CommandStatus.Applied)
                throw new InvalidOperationException($"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
            return result;
        }

        async Task<Guid> Body(Command command) => Output(await Send(command), "bodyId");

        // The panels, each a box about the origin.
        var shelfBox = await Body(new CreateBoxCommand { SizeX = brief.Width, SizeY = brief.Depth, SizeZ = brief.Panel });
        var left = await Body(new CreateBoxCommand { SizeX = brief.Panel, SizeY = brief.Depth, SizeZ = brief.Height });
        var right = await Body(new CreateBoxCommand { SizeX = brief.Panel, SizeY = brief.Depth, SizeZ = brief.Height });
        var backBox = await Body(new CreateBoxCommand { SizeX = brief.Width + (2 * brief.Panel), SizeY = brief.Back, SizeZ = brief.Height });

        // The sides on the two ends of the shelf, and the back on its rear face, each face on face by connectors.
        await Send(Connect(shelfBox, "-x", left, "+x"));
        await Send(Connect(shelfBox, "+x", right, "-x"));
        await Send(Connect(shelfBox, "+y", backBox, "-y"));

        // The holes and the screw, on the faces as the module has them now.
        var rear = brief.Depth / 2;
        var backOut = await Face(session, backBox, (0, 1, 0));
        var back = await Body(new HoleCommand { BodyId = backBox, FeatureId = backBox, Element = backOut, X = 0, Y = rear + brief.Back, Z = 0, Diameter = Clearance });
        var shelf = await Body(new HoleCommand { BodyId = shelfBox, FeatureId = shelfBox, Element = "+y", X = 0, Y = rear, Z = 0, Diameter = Tapped, Depth = TappedDepth });
        var screw = Output(await Send(new AddScrewCommand
        {
            BodyId = back,
            HoleFeatureId = back,
            HoleElement = "wall",
            SeatFeatureId = backBox,
            SeatElement = backOut,
            Size = "M5",
            Length = ScrewLength,
            Head = ScrewRecord.SocketHead,
        }), "screwId");

        // The requirements: the least gap (a rule of the process) and the load of a shelf, which waits for a physical test.
        var gap = Output(await Send(new AddRequirementCommand { Text = "Two panels that do not touch keep a gap", Value = LeastGap, Unit = "mm", Status = RequirementRecord.Estimated }), "requirementId");
        var load = Output(await Send(new AddRequirementCommand
        {
            Text = "One shelf carries its load",
            Value = ShelfLoad,
            Unit = "N",
            References = $"body:{shelf}",
            Status = RequirementRecord.ToVerify,
        }), "requirementId");

        // The module three times: a linear pattern of each panel along x.
        var patterns = new List<Guid>();
        foreach (var panel in new[] { shelf, left, right, back })
        {
            var pattern = new AddPatternCommand { SourceId = panel, Kind = AddPatternCommand.Linear, Count = brief.Modules, Dx = brief.Pitch, Dy = 0, Dz = 0 };
            await Send(pattern);
            patterns.Add(pattern.CommandId);
        }

        return new Module(shelf, left, right, back, shelfBox, backBox, screw, gap, load, patterns, sent);
    }

    // The names of the panels of a module, in the order of Module.Sources.
    internal static readonly IReadOnlyList<string> Roles = ["Shelf", "Left", "Right", "Back"];

    // The panels of each module: the sources, then the copies of each pattern along x, four panels for each module in the order of
    // Roles. The copies of one source come in the order of the low x of their boxes.
    internal static async Task<List<Guid>> Panels(DocumentSession session, Module module)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(module);
        var bodies = (await session.Query<BodiesInfo>(new GetBodiesQuery())).Result!.Bodies;
        var copies = new List<List<Guid>>();
        foreach (var source in module.Sources)
        {
            var along = new List<(double X, Guid Id)>();
            foreach (var body in bodies.Where(body => body.Source == source))
                along.Add((((Engine.Contracts.Geometry.Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body.BodyId })).Result!).MinX, body.BodyId));
            copies.Add([.. along.OrderBy(copy => copy.X).Select(copy => copy.Id)]);
        }

        var modules = copies.Min(list => list.Count);
        return [.. module.Sources, .. Enumerable.Range(0, modules).SelectMany(k => copies.Select(list => list[k]))];
    }

    // The builder of the scenario of the harness: each panel by its role and its module, as "Shelf 1" to "Back 3".
    internal static async Task<IReadOnlyDictionary<string, Guid>> Named(DocumentSession session, Brief brief)
    {
        var panels = await Panels(session, await Build(session, brief));
        return panels.Select((panel, i) => (Name: $"{Roles[i % 4]} {(i / 4) + 1}", panel)).ToDictionary(pair => pair.Name, pair => pair.panel, StringComparer.Ordinal);
    }

    // The proposal of the agent for a new inside width: the new size of the shelf and of the back, and a PlaceBody of each side of
    // each module, outward by half of the change. The agent reads each placement with GetBodyInfo, and each side keeps its turn.
    internal static async Task<IReadOnlyList<Command>> Widen(DocumentSession session, Module module, Brief brief, double width)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(brief);
        var half = (width - brief.Width) / 2;
        var bodies = (await session.Query<BodiesInfo>(new GetBodiesQuery())).Result!.Bodies;
        var commands = new List<Command>
        {
            new SetBoxSizeCommand { BoxId = module.ShelfBox, SizeX = width, SizeY = brief.Depth, SizeZ = brief.Panel },
            new SetBoxSizeCommand { BoxId = module.BackBox, SizeX = width + (2 * brief.Panel), SizeY = brief.Back, SizeZ = brief.Height },
        };
        foreach (var (side, outward) in new[] { (module.Left, -1.0), (module.Right, 1.0) })
        {
            foreach (var body in bodies.Where(body => body.BodyId == side || body.Source == side))
            {
                var at = (await session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = body.BodyId })).Result!.Placement ?? BodyPlacement.Identity;
                commands.Add(new PlaceBodyCommand { BodyId = body.BodyId, Qw = at.Qw, Qx = at.Qx, Qy = at.Qy, Qz = at.Qz, Dx = at.Dx + (outward * half), Dy = at.Dy, Dz = at.Dz });
            }
        }

        return commands;
    }

    private static PlaceByConnectorsCommand Connect(Guid parent, string parentFace, Guid child, string childFace)
        => new() { ParentBodyId = parent, ParentFeatureId = parent, ParentElement = parentFace, ChildBodyId = child, ChildFeatureId = child, ChildElement = childFace };

    // The name of the face of the body whose outward normal is the direction, as GetFaces gives it.
    internal static async Task<string> Face(DocumentSession session, Guid body, (double X, double Y, double Z) normal)
    {
        var faces = (await session.Query<FacesInfo>(new GetFacesQuery { BodyId = body })).Result!.Faces;
        return faces.Single(face => face.Normal is { } n && n.X == normal.X && n.Y == normal.Y && n.Z == normal.Z).Reference.Element;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");
}
