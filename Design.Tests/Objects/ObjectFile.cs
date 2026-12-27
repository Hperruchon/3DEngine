using System.Text.Json;
using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Contracts.Sketch;
using Design.Kernel;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Objects;

// Row B5.0 (TASK-1213): one good file of the folder Cases, or the good file with one of its planted faults, made with the commands of the
// Document. The member "form" of the file explains the steps. Box 1 and its lid come from the commands of the lid (row B5.5) when these can make the form:
// their sizes come from the steps, and the result is the drawn form of the steps.
internal sealed class ObjectFile : IDisposable
{
    private readonly PlantedObjects _objects = new();
    private readonly JsonElement _good;
    private readonly JsonElement? _fault;
    private readonly Dictionary<string, JsonElement> _steps = [];
    private readonly Dictionary<string, List<Guid>> _bodies = [];
    private readonly Dictionary<Guid, string> _fits = [];
    private readonly Dictionary<string, double> _volumes = [];
    private readonly Dictionary<string, object> _answers = [];
    private readonly bool _family;
    private readonly bool _exact;
    private readonly List<string> _differences = [];

    private ObjectFile(string name, string? fault, bool commands)
    {
        _exact = !commands;
        _good = Read(name);
        _fault = fault is null ? null : _good.GetProperty("faults").EnumerateArray().Single(entry => entry.GetProperty("fault").GetString() == fault);
        foreach (var step in Lines("steps").Values)
            _steps.Add(step.GetProperty("name").GetString()!, step);
        _family = (name == "box-1" || commands) && Texts(_steps["lid"], "less").Contains("near slit")
            && !(_fault is { } entry && entry.TryGetProperty("steps", out var changed) && changed.EnumerateArray().Any(step => step.GetProperty("name").GetString() is "outside" or "free room" or "groove" or "plate"));
    }

    public PlantedObjects Objects => _objects;

    // The volume of each step of the file, in mm3, before a later step used its body.
    public IReadOnlyDictionary<string, double> Volumes => _volumes;

    // The bodies of a part: one, or one for each place of its step.
    public IReadOnlyList<Guid> Bodies(string part) => _bodies[part];

    public Guid Body(string part) => _bodies[part].Single();

    public Guid Joint { get; private set; }

    // Row B5.9: the lid commands put the bump and the finger notch at their own place, so a drawn set can differ from them.
    public IReadOnlyList<string> Differences => _differences;

    public static bool ByCommands(string name, string? fault)
    {
        using var file = new ObjectFile(name, fault, commands: true);
        return file._family;
    }

    public void Dispose() => _objects.Dispose();

    public static JsonElement Read(string name) => JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Objects", "Cases", name + ".json")).RootElement;

    public static async Task<ObjectFile> Made(string name, string? fault = null, bool commands = false)
    {
        var file = new ObjectFile(name, fault, commands);
        var parts = file._good.GetProperty("parts").EnumerateObject().ToArray();
        foreach (var part in parts)
            await file.Step(part.Name);
        await file.Materials(parts);
        foreach (var line in file.Lines("functions").Values)
            await file.Function(line);
        if (file._good.TryGetProperty("joint", out _))
            await file.Hold(file.Member("joint"));
        return file;
    }

    // The name of a part, with the number of the body when the part has more than one.
    public string PartOf(Guid body)
    {
        var part = _good.GetProperty("parts").EnumerateObject().Single(entry => _bodies[entry.Name].Contains(body)).Name;
        return _bodies[part].Count == 1 ? part : $"{part} {_bodies[part].IndexOf(body) + 1}";
    }

    public string FunctionOf(FitLine line) => line.FitId is { } id ? _fits[id] : "no function";

    // The answer to a question. The same question on the same version of the Document has the same answer, so the calculation runs one time.
    public async Task<T> Asked<T>(Query query) where T : class
    {
        var question = $"{await _objects.Session.Read((document, _) => document.Version)} {JsonSerializer.Serialize(query with { QueryId = Guid.Empty }, query.GetType())}";
        if (!_answers.TryGetValue(question, out var answer))
            _answers.Add(question, answer = await _objects.Asked<T>(query));
        return (T)answer;
    }

    // The lines of CheckFits below the name of their function in the file.
    public async Task<ILookup<string, FitLine>> Fits() => (await Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines.ToLookup(FunctionOf);

    // The face of a part at a point, with its normal outside the part.
    public async Task<DatumReference> FaceAt(string part, double x, double y, double z, double nx, double ny, double nz)
        => await FaceOf(Body(part), x, y, z, nx, ny, nz);

    private async Task<DatumReference> FaceOf(Guid body, double x, double y, double z, double nx, double ny, double nz)
    {
        var face = await _objects.Session.Query<FaceInfo>(new GetFaceAtQuery { BodyId = body, X = x, Y = y, Z = z, Nx = nx, Ny = ny, Nz = nz });
        return face.Result?.Reference ?? await Round(body, x, y, z, nx, ny, nz);
    }

    // The query gives the name of a flat face only. A round face is the one of the facet at the point.
    private async Task<DatumReference> Round(Guid body, double x, double y, double z, double nx, double ny, double nz)
    {
        static double Distance(KernelPolygon piece, double x, double y, double z)
        {
            double Far(Func<Vector3R, Rational> along, double at) => Math.Abs(piece.Vertices.Average(corner => along(corner).ToDouble()) - at);
            return Far(corner => corner.X, x) + Far(corner => corner.Y, y) + Far(corner => corner.Z, z);
        }

        var piece = (await _objects.Solid(body)).Polygons.Where(piece =>
        {
            var normal = piece.Plane.Normal;
            var (px, py, pz) = (normal.X.ToDouble(), normal.Y.ToDouble(), normal.Z.ToDouble());
            return ((px * nx) + (py * ny) + (pz * nz)) / Math.Sqrt((px * px) + (py * py) + (pz * pz)) > 0.998;
        }).MinBy(piece => Distance(piece, x, y, z));
        return piece is null ? throw new InvalidOperationException($"{PartOf(body)} has no face at {x}, {y}, {z}.") : new DatumReference(piece.Tag.Feature, piece.Tag.Element, piece.Tag.Item);
    }

    private JsonElement Member(string name) => _fault is { } fault && fault.TryGetProperty(name, out var changed) ? changed : _good.GetProperty(name);

    // The lines of the good file, where a line of the fault takes the place of the one with the same name.
    private Dictionary<string, JsonElement> Lines(string member)
    {
        var lines = _good.GetProperty(member).EnumerateArray().ToDictionary(line => line.GetProperty("name").GetString()!);
        if (_fault is { } fault && fault.TryGetProperty(member, out var changed))
        {
            foreach (var line in changed.EnumerateArray())
                lines[line.GetProperty("name").GetString()!] = line;
        }

        return lines;
    }

    private async Task<List<Guid>> Step(string name)
    {
        if (_bodies.TryGetValue(name, out var made))
            return made;
        var step = _steps[name];
        List<Guid> bodies = [];
        if (step.TryGetProperty("from", out var from))
        {
            bodies.Add(await _objects.Cut(await _objects.Joined((await Step(from.GetString()!)).Single(), await Named(step, "plus")), await Named(step, "less")));
        }
        else if (step.TryGetProperty("meet", out var meet))
        {
            var first = await Step(meet[0].GetString()!);
            var second = await Step(meet[1].GetString()!);
            for (var i = 0; i < first.Count; i++)
                bodies.Add(await _objects.Made(new IntersectCommand { FirstBodyId = first[i], SecondBodyId = second[i] }));
        }
        else
        {
            foreach (var (x, y) in Places(step))
            {
                var body = await Shape(step);
                bodies.Add((x, y) == (0, 0) ? body : await _objects.Moved(body, x, y, 0));
            }
        }

        if (step.TryGetProperty("move", out var move))
            bodies = [await _objects.Moved(bodies.Single(), move[0].GetDouble(), move[1].GetDouble(), move[2].GetDouble())];
        if (_family && name is "box" or "lid")
            bodies = [await Made(name, step, bodies.Single())];
        _bodies.Add(name, bodies);
        _volumes.Add(name, (await _objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = bodies[0] })).Volume);
        return bodies;
    }

    // The box or the lid by the commands of the lid, in the place of the drawn one.
    private async Task<Guid> Made(string name, JsonElement step, Guid drawn)
    {
        var body = name == "box" ? await CutBox() : await _objects.Made(new CreateLidCommand { CutId = (await Step("box")).Single(), BodyName = name });
        foreach (var other in Texts(step, "plus").Where(other => !other.EndsWith(" bump", StringComparison.Ordinal)))
            body = await _objects.Joined(body, await Shape(_steps[other]));
        if (step.TryGetProperty("move", out var move))
            body = await _objects.Moved(body, move[0].GetDouble(), move[1].GetDouble(), move[2].GetDouble());

        var (made, asked) = (await _objects.Solid(body), await _objects.Solid(drawn));
        foreach (var more in new[] { PlanarBoolean.Subtract(made, asked), PlanarBoolean.Subtract(asked, made) })
        {
            var volume = more?.Volume().ToDouble() ?? 0;
            Assert.InRange(volume, 0, _exact ? 1e-6 : double.MaxValue);
            if (!_exact)
                _differences.Add(FormattableString.Invariant($"{name} of the commands and drawn {name}: {volume:0.###} mm3 are in one of them only"));
        }

        Assert.Null((await _objects.Session.Apply(new RemoveBodyCommand { CommandId = Guid.NewGuid(), BodyId = drawn })).Error);
        return body;
    }

    private async Task<Guid> CutBox()
    {
        double[] Block(string name) => Numbers(_steps[name], "block")!;
        static double Less(double a, double b) => Math.Round(a - b, 9);
        var (outside, room, groove, plate, slit, notch) = (Block("outside"), Block("free room"), Block("groove"), Block("plate"), Block("near slit"), Block("near notch"));
        var bump = _steps["near bump"].GetProperty("prism").EnumerateArray().Select(corner => (X: corner[0].GetDouble(), Y: corner[1].GetDouble())).ToArray();
        var space = await _objects.Block(room[0], room[1], room[2], room[3], room[4], groove[4]);
        var hollow = await _objects.Made(new HollowBodyCommand { BodyId = space, Thickness = room[4], OpenFaces = "+z", Keep = "inside" });
        return await _objects.Made(new CutForLidCommand
        {
            BodyId = hollow, Kind = CutForLidCommand.Slide, OpenFace = "+z", DirectionX = 1, DirectionY = 0, DirectionZ = 0, GapFunction = "slide-wide",
            WallSide = Less(room[2], outside[2]), GrooveDepth = Less(room[2], groove[2]), GrooveHeight = Less(groove[5], groove[4]),
            LidThickness = Less(plate[5], plate[4]), LipThickness = Less(outside[5], groove[5]), Catch = CutForLidCommand.Arms,
            HookLength = Less(notch[0], plate[0]), ArmLength = Less(slit[1], notch[0]), ArmWidth = Less(slit[2], plate[2]), SlitWidth = Less(slit[3], slit[2]),
            NotchLength = Less(notch[1], notch[0]), NotchDepth = Less(notch[3], plate[2]), BumpHeight = Less(bump[3].Y, bump[2].Y), BumpCrest = Less(bump[3].X, bump[4].X),
        });
    }

    private static string[] Texts(JsonElement step, string member)
        => step.TryGetProperty(member, out var names) ? [.. names.EnumerateArray().Select(name => name.GetString()!)] : [];

    private async Task<Guid[]> Named(JsonElement step, string member)
    {
        List<Guid> bodies = [];
        if (step.TryGetProperty(member, out var names))
        {
            foreach (var name in names.EnumerateArray())
                bodies.AddRange(await Step(name.GetString()!));
        }

        return [.. bodies];
    }

    private static (double X, double Y)[] Places(JsonElement line)
        => line.TryGetProperty("at", out var at) ? [.. at.EnumerateArray().Select(place => (place[0].GetDouble(), place[1].GetDouble()))] : [(0, 0)];

    private async Task<Guid> Shape(JsonElement step)
    {
        if (Numbers(step, "block") is { } b)
            return await _objects.Block(b[0], b[1], b[2], b[3], b[4], b[5]);
        if (Numbers(step, "bar") is { } bar)
            return await _objects.Bar(bar[0], bar[1], bar[2], bar[3], bar[4]);
        if (Numbers(step, "rod") is { } rod)
        {
            var body = await _objects.Made(new CreateCylinderCommand { Radius = rod[0] / 2, Height = rod[4] - rod[3] });
            return await _objects.Moved(await _objects.Made(new RotateCommand { BodyId = body, Qw = 1, Qx = 0, Qy = -1, Qz = 0 }), (rod[3] + rod[4]) / 2, rod[1], rod[2]);
        }

        if (Numbers(step, "hexagon") is { } h)
        {
            var (flat, corner) = (h[0] / 2, h[0] / Math.Sqrt(3));
            var six = await _objects.Profile(h[2] - h[1], (0, -corner), (flat, -corner / 2), (flat, corner / 2), (0, corner), (-flat, corner / 2), (-flat, -corner / 2));
            return await _objects.Moved(six, 0, 0, h[1]);
        }

        var slab = step.TryGetProperty("slab", out var corners);
        if (!slab)
            corners = step.GetProperty("prism");
        var along = Numbers(step, slab ? "x" : "z")!;
        var solid = await _objects.Profile(slab ? Datums.YZ : Datums.XY, along[1] - along[0], [.. corners.EnumerateArray().Select(c => (c[0].GetDouble(), c[1].GetDouble()))]);
        return slab ? await _objects.Moved(solid, along[0], 0, 0) : await _objects.Moved(solid, 0, 0, along[0]);
    }

    private static double[]? Numbers(JsonElement step, string member)
        => step.TryGetProperty(member, out var numbers) ? [.. numbers.EnumerateArray().Select(number => number.GetDouble())] : null;

    private async Task Materials(JsonProperty[] parts)
    {
        var material = Member("material");
        var text = RepositoryFiles.Read("Design.Values", "Library", "material", material.GetProperty("sheet").GetString() + ".json");
        if (_fault is { } fault && fault.TryGetProperty("density", out var density))
        {
            Assert.Contains("\"1240\"", text);
            text = text.Replace("\"1240\"", $"\"{density.GetInt32()}\"", StringComparison.Ordinal);
        }

        var sheet = await _objects.Made(new AddDataSheetCommand { Sheet = text }, "sheetId");
        foreach (var part in parts)
        {
            foreach (var body in _bodies[part.Name])
            {
                await _objects.Made(new RenameBodyCommand { BodyId = body, NewName = part.Value.GetString()! });
                await _objects.Made(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = material.GetProperty("filling").GetString() });
            }
        }
    }

    private async Task Function(JsonElement line)
    {
        for (var i = 0; i < Places(line).Length; i++)
            await Function(line, i, part => _bodies[part][_bodies[part].Count == 1 ? 0 : i]);
    }

    // The function of a line at one of its places.
    private async Task<Guid> Function(JsonElement line, int at, Func<string, Guid> body)
    {
        var place = Places(line)[at];
        List<string> faces = [];
        foreach (var face in line.GetProperty("faces").EnumerateArray())
        {
            var found = await FaceOf(body(face[0].GetString()!), face[1].GetDouble() + place.X, face[2].GetDouble() + place.Y, face[3].GetDouble(),
                face[4].GetDouble(), face[5].GetDouble(), face[6].GetDouble());
            faces.Add($"face:{found.FeatureId}:{found.Element}" + (found.ItemId is { } item ? $":{item}" : ""));
        }

        var fit = await Added(line.GetProperty("name").GetString()!, new AddFitCommand
        {
            Function = line.GetProperty("function").GetString()!,
            Faces = string.Join(',', faces),
            Minimum = line.TryGetProperty("minimum", out var minimum) ? minimum.GetDouble() : null,
            Source = line.TryGetProperty("source", out var source) ? source.GetString() : null,
        });
        _fits.Add(fit, line.GetProperty("name").GetString()!);
        return fit;
    }

    // What CheckFits says about the first place of each function when one of its two parts has another size. The new body is in the same place, and the drawn one
    // stays. One check answers for all the sizes, as each new body has its own function.
    public async Task<List<FitLine>> WithSizes(IEnumerable<(string Function, string Part, string Step, string Shape, double Size)> sizes)
    {
        List<Guid> fits = [];
        foreach (var (function, part, step, shape, size) in sizes)
            fits.Add(await WithSize(function, part, step, shape, size));
        var lines = fits.Count == 0 ? [] : (await Asked<FitsCheckInfo>(new CheckFitsQuery())).Lines;
        return [.. fits.Select(fit => lines.Single(line => line.FitId == fit))];
    }

    private async Task<Guid> WithSize(string function, string part, string step, string shape, double size)
    {
        var changed = JsonNode.Parse(_steps[step].GetRawText())!;
        changed[shape]![0] = size;
        var element = JsonDocument.Parse(changed.ToJsonString()).RootElement;
        var (x, y) = Places(element)[0];
        var body = await Shape(element);
        body = (x, y) == (0, 0) ? body : await _objects.Moved(body, x, y, 0);
        return await Function(Lines("functions")[function], 0, name => name == part ? body : _bodies[name][0]);
    }

    private async Task<Guid> Added(string name, AddFitCommand command)
    {
        var added = await _objects.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(added.Error is null, $"{name}, {command.Faces}: {added.Error?.Message}");
        return added.Outputs.TryGet<Guid>("fitId", out var id) ? id : throw new InvalidOperationException(name);
    }

    private async Task Hold(JsonElement joint)
    {
        var at = joint.GetProperty("parent");
        var parent = Body(at[0].GetString()!);
        var face = await FaceOf(parent, at[1].GetDouble(), at[2].GetDouble(), at[3].GetDouble(), at[4].GetDouble(), at[5].GetDouble(), at[6].GetDouble());
        var (lower, upper, kind) = (joint.GetProperty("lower"), joint.GetProperty("upper"), joint.GetProperty("kind").GetString()!);
        var turns = lower.ValueKind == JsonValueKind.Array;
        Joint = await _objects.Made(new AddJointCommand
        {
            Kind = kind, AsPlaced = true, ParentBodyId = parent, ParentFeatureId = face.FeatureId, ParentElement = face.Element, ParentItemId = face.ItemId,
            ChildBodyId = Body(joint.GetProperty("child").GetString()!),
            LowerDistance = turns ? null : lower.GetDouble(), UpperDistance = turns ? null : upper.GetDouble(),
            LowerCos = turns ? lower[0].GetDouble() : null, LowerSin = turns ? lower[1].GetDouble() : null,
            UpperCos = turns ? upper[0].GetDouble() : null, UpperSin = turns ? upper[1].GetDouble() : null,
        }, "jointId");
    }
}
