using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Data;
using Design.Contracts.Fasteners;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Look;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;
using Design.Contracts.Sizes;
using Design.Contracts.Strength;
using Design.Contracts.View;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Design.Tests.Persistence;

// Row P0.273 (TASK-0800): the design that this engine reads from a saved project, as one JSON object, and its comparison with the
// object that an older version stored. The object holds the records of the Document and, for each body, its box, its volume and
// the SHA-256 of its triangles; for the other parts, the answers of the queries that give the design. It holds no answer of a
// check (screw, tool, gap), because a check can become stricter while the design stays the same.
//
// This file is also the program that makes a stored object. To add a project of an older version: extract that version, copy this
// file into its Design.Tests/Persistence/, call Read from a test there, and store what Text gives. Never store what the present
// code reads, except for a changed design that the owner accepted.
internal static class OldProjectContent
{
    private static readonly JsonSerializerOptions Options = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { WriteEachDefault } },
    };

    // Some members of a joint are not written when they have their default value. Here each one is written, because a value that
    // is no longer the default must be a difference and not new information.
    private static void WriteEachDefault(JsonTypeInfo type)
    {
        foreach (var property in type.Properties.Where(property => property.ShouldSerialize is not null))
            property.ShouldSerialize = (_, _) => true;
    }

    // Opens the project for an edit, as the app does, and reads its design. The assets are the files of the folder "assets"
    // beside the project. A failure of the open is a DocumentFileException, whose message gives the step.
    public static async Task<JsonObject> Read(string path, string? assetFolder, bool masses = true)
    {
        var assets = new AssetBytes();
        if (Directory.Exists(assetFolder))
            foreach (var file in Directory.GetFiles(assetFolder))
                assets.Add(await File.ReadAllBytesAsync(file));

        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, DocumentFile.ReadLengthUnit(path), DocumentFile.ReadKind(path), assets));
        try
        {
            await DocumentFile.Open(session, path);
            return await Read(session, masses);
        }
        finally
        {
            session.Close();
        }
    }

    public static async Task<JsonObject> Read(DocumentSession session, bool masses = true)
    {
        ArgumentNullException.ThrowIfNull(session);
        var document = await session.Read((document, _) => new
        {
            document.Version,
            document.Kind,
            document.LengthUnit,
            Bodies = document.Bodies.OrderBy(body => body.Handle.Id).ToList(),
            Sketches = document.Sketches.OrderBy(sketch => sketch.Id).ToList(),
            Datums = document.Datums.OrderBy(datum => datum.Id).ToList(),
            Images = document.Images.OrderBy(image => image.Id).ToList(),
            References = document.References.OrderBy(reference => reference.Id).ToList(),
            Sheets = document.Sheets.OrderBy(sheet => sheet.Id).ToList(),
            Joints = document.Joints.OrderBy(joint => joint.Id).ToList(),
            Requirements = document.Requirements.OrderBy(requirement => requirement.Id).ToList(),
            Groups = document.Groups.OrderBy(group => group.Id).ToList(),
            IntendedContacts = document.IntendedContacts.OrderBy(contact => contact.Id).ToList(),
            Screws = document.Screws.OrderBy(screw => screw.Id).ToList(),
            Hardware = document.Records<HardwareRecord>().OrderBy(piece => piece.Id).ToList(),
            Fastenings = document.Records<FasteningRecord>().OrderBy(one => one.Id).ToList(),
            Fits = document.Records<FitRecord>().OrderBy(fit => fit.Id).ToList(),
            DataSheets = document.Records<DataSheetRecord>().OrderBy(sheet => sheet.Id).ToList(),
            Motors = document.Records<MotorRecord>().OrderBy(motor => motor.Id).ToList(),
            Springs = document.Records<SpringRecord>().OrderBy(spring => spring.Id).ToList(),
            Transmissions = document.Records<TransmissionRecord>().OrderBy(transmission => transmission.Id).ToList(),
            Motions = document.Records<MotionRecord>().OrderBy(motion => motion.Id).ToList(),
            Floor = document.Records<FloorRecord>().SingleOrDefault(),
            MotionConditions = document.Records<MotionConditionsRecord>().SingleOrDefault(),
            MotionTrials = document.Records<MotionTrialRecord>().OrderBy(trial => trial.Id).ToList(),
            NamedSizes = document.Records<NamedSizeRecord>().OrderBy(size => size.Id).ToList(),
            SizeLinks = document.Records<SizeLinkRecord>().OrderBy(link => link.Id).ToList(),
            Looks = document.Records<LookRecord>().OrderBy(look => look.BodyId).ToList(),
            ContactShapes = document.Records<ContactShapeRecord>().OrderBy(shape => shape.BodyId).ToList(),
            Components = document.Records<ComponentRecord>().OrderBy(component => component.Id).ToList(),
            Connections = document.Records<ConnectionRecord>().OrderBy(wire => wire.Id).ToList(),
            WirePaths = document.Records<WirePathRecord>().OrderBy(path => path.Id).ToList(),
            PinOrders = document.Records<PinOrderRecord>().OrderBy(order => order.Id).ToList(),
            ElectricConditions = document.Records<ElectricConditionsRecord>().SingleOrDefault(),
            StrengthChecks = document.Records<StrengthCheckRecord>().OrderBy(check => check.Id).ToList(),
            SavedViews = document.Records<SavedViewRecord>().OrderBy(view => view.Id).ToList(),
            Makings = document.Records<MakingRecord>().OrderBy(making => making.BodyId).ToList(),
        });
        var content = JsonSerializer.SerializeToNode(document, Options)!.AsObject();

        // A query that gives an error adds no member. So an answer that is lost later is a difference, and an answer that a later
        // version can give for the first time is new information.
        async Task Add(JsonObject target, string name, Query query)
        {
            var result = await session.Query<object>(query);
            if (result.Error is null)
                target[name] = JsonSerializer.SerializeToNode(result.Result, Options);
        }

        var shapes = new JsonObject();
        foreach (var id in document.Bodies.Select(body => body.Handle.Id))
        {
            var triangles = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = id });
            var shape = new JsonObject();
            await Add(shape, "Box", new GetBoundingBoxQuery { BodyId = id });
            if (masses)
                await Add(shape, "Mass", new GetMassPropertiesQuery { BodyId = id });
            if (triangles.Result is { } mesh)
                shape["Triangles"] = new JsonObject { ["Count"] = mesh.TriangleCount, ["Hash"] = Hash(mesh) };
            shapes[id.ToString()] = shape;
        }

        content["Shapes"] = shapes;
        content["SketchAnswers"] = await Each(document.Sketches.Select(sketch => sketch.Id), id => new GetSketchQuery { SketchId = id });
        content["DatumAnswers"] = await Each(document.Datums.Select(datum => datum.Id), id => new GetDatumQuery { DatumId = id });
        content["SheetAnswers"] = await Each(document.Sheets.Select(sheet => sheet.Id), id => new GetSheetQuery { SheetId = id });
        // These answers give the live body of each identity and the place of each screw, and they keep the order of their lists.
        await Add(content, "BodyList", new GetBodiesQuery());
        await Add(content, "SheetList", new GetSheetsQuery());
        await Add(content, "JointAnswers", new GetJointsQuery());
        await Add(content, "RequirementAnswers", new GetRequirementsQuery());
        await Add(content, "GroupAnswers", new GetGroupsQuery());
        await Add(content, "ContactAnswers", new GetIntendedContactsQuery());
        await Add(content, "ScrewAnswers", new GetScrewsQuery());
        await Add(content, "FitAnswers", new GetFitsQuery());
        await Add(content, "DataSheetAnswers", new GetDataSheetsQuery());
        await Add(content, "MakingAnswers", new GetMakingQuery());
        return content;

        async Task<JsonObject> Each(IEnumerable<Guid> ids, Func<Guid, Query> query)
        {
            var answers = new JsonObject();
            foreach (var id in ids)
                await Add(answers, id.ToString(), query(id));
            return answers;
        }
    }

    public static string Text(JsonObject content) => content.ToJsonString(new JsonSerializerOptions(Options) { WriteIndented = true, NewLine = "\n" }) + "\n";

    // Each difference of the design from the stored one, with its place. A member that only the new design has is no difference,
    // because a later version can add information (docs/CHARTER.md, "How to decide", rule 2). A sentence for a person can change,
    // so only its presence counts. A number is equal when its shortest text is equal, so each bit counts.
    public static IReadOnlyList<string> Differences(JsonNode? stored, JsonNode? now)
    {
        var differences = new List<string>();
        Compare("", stored, now, differences);
        return differences;
    }

    private static void Compare(string place, JsonNode? stored, JsonNode? now, List<string> differences)
    {
        switch (stored, now)
        {
            case (JsonObject a, JsonObject b):
                foreach (var (name, value) in a)
                {
                    if (!b.TryGetPropertyValue(name, out var other))
                        differences.Add($"{place}/{name} is absent, and it was {Short(value)}");
                    else if (!(Sentences.Contains(name) && value is JsonValue && other is JsonValue))
                        Compare($"{place}/{name}", value, other, differences);
                }

                break;
            case (JsonArray a, JsonArray b):
                if (a.Count != b.Count)
                    differences.Add($"{place} has {b.Count} items, and it had {a.Count}");
                for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
                    Compare($"{place}/{i}", a[i], b[i], differences);
                break;
            default:
                if (Short(stored) != Short(now))
                    differences.Add($"{place} is {Short(now)}, and it was {Short(stored)}");
                break;
        }
    }

    // The members that hold a sentence: the message of a fault, the reason of a body with no lines, and the fault of a screw. The
    // fault of a body or of a datum is an object with a code, so its code counts.
    private static readonly string[] Sentences = ["Message", "Reason", "Fault"];

    private static string Short(JsonNode? value) => value?.ToJsonString() ?? "null";

    private static string Hash(Tessellation mesh)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var position in mesh.Positions)
            hash.AppendData(BitConverter.GetBytes(BitConverter.DoubleToInt64Bits(position)));
        foreach (var index in mesh.Indices)
            hash.AppendData(BitConverter.GetBytes(index));
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }
}
