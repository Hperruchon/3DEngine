using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;

namespace Engine.Tests.Persistence;

// Row P0.273 (TASK-0800): the design that this engine reads from a saved project, as one JSON object, and its comparison with the
// object that an older version stored. The object holds the records of the Document and, for each body, its box, its volume and
// the SHA-256 of its triangles; for each sketch, datum, joint and sheet, the answer of its query. It holds no answer of a check
// (screw, tool, gap), because a check can become stricter while the design stays the same.
//
// This file is also the program that makes a stored object. To add a project of an older version: extract that version, copy this
// file into its Engine.Tests/Persistence/, call Read from a test there, and store the text. Never store what the present code reads.
internal static class OldProjectContent
{
    private static readonly JsonSerializerOptions Options = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Converters = { new JsonStringEnumConverter() },
    };

    // Opens the project for an edit, as the app does, and reads its design. The assets are the files of the folder "assets"
    // beside the project. A failure of the open is a DocumentFileException, whose message gives the step.
    public static async Task<JsonObject> Read(string path, string? assetFolder)
    {
        var assets = new AssetBytes();
        if (Directory.Exists(assetFolder))
            foreach (var file in Directory.GetFiles(assetFolder))
                assets.Add(await File.ReadAllBytesAsync(file));

        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, DocumentFile.ReadLengthUnit(path), DocumentFile.ReadKind(path), assets));
        try
        {
            await DocumentFile.Open(session, path);
            return await Read(session);
        }
        finally
        {
            session.Close();
        }
    }

    public static async Task<JsonObject> Read(DocumentSession session)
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
            await Add(shape, "Mass", new GetMassPropertiesQuery { BodyId = id });
            if (triangles.Result is { } mesh)
                shape["Triangles"] = new JsonObject { ["Count"] = mesh.TriangleCount, ["Hash"] = Hash(mesh) };
            shapes[id.ToString()] = shape;
        }

        content["Shapes"] = shapes;
        content["SketchAnswers"] = await Each(document.Sketches.Select(sketch => sketch.Id), id => new GetSketchQuery { SketchId = id });
        content["DatumAnswers"] = await Each(document.Datums.Select(datum => datum.Id), id => new GetDatumQuery { DatumId = id });
        content["SheetAnswers"] = await Each(document.Sheets.Select(sheet => sheet.Id), id => new GetSheetQuery { SheetId = id });
        await Add(content, "JointAnswers", new GetJointsQuery());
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
    // because a later version can add information (docs/CHARTER.md, "How to decide", rule 2). The text of a message is not
    // the design, so only its code counts. A number is equal when its shortest text is equal, so each bit counts.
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
                foreach (var (name, value) in a.Where(member => member.Key != "Message"))
                {
                    if (b.TryGetPropertyValue(name, out var other))
                        Compare($"{place}/{name}", value, other, differences);
                    else
                        differences.Add($"{place}/{name} is absent, and it was {Short(value)}");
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
