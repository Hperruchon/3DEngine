using System.Text.Json.Nodes;
using Design.Contracts;
using Design.Contracts.Assembly;
using Design.Contracts.Components;
using Design.Contracts.Data;
using Design.Contracts.Drawing;
using Design.Contracts.Fasteners;
using Design.Contracts.Fits;
using Design.Contracts.Groups;
using Design.Contracts.Images;
using Design.Contracts.Joints;
using Design.Contracts.Look;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;
using Design.Contracts.Requirements;
using Design.Contracts.Sketch;
using Design.Contracts.Sizes;
using Design.Contracts.Strength;
using Design.Contracts.View;
using Design.Contracts.Wiring;
using Design.Core;
using Design.Core.Assets;
using Design.Core.HistoryKinds;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;

namespace Design.Tests.Persistence;

// Row P0.273 (TASK-0800): a project that an older version wrote opens with the same design. The projects are in
// testdata/projects, whose README.md says how they were made. The setting ENGINE_OLD_PROJECTS can name one more folder, on the PC
// only: it holds copies of projects of the owner, each with its stored design, and a folder "assets" with their images and meshes.
public sealed class OldProjectTests : IDisposable
{
    public const string FolderSetting = "ENGINE_OLD_PROJECTS";

    // The member of a stored design that says: the version that wrote this project did not open it, and its message starts so. The
    // text holds the code and the version of the step, because almost each failure of an open has the same code.
    private const string KnownFailure = "KnownFailure";

    private static readonly string Repository = RepositoryFiles.Path("testdata", "projects");

    private readonly string _folder = Directory.CreateTempSubdirectory("old-projects-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string[] Projects(string folder) => [.. Directory.GetFiles(folder, "*" + DocumentFile.Extension).Order(StringComparer.Ordinal)];

    public static TheoryData<string> Names() => [.. Projects(Repository).Select(path => Path.GetFileName(path))];

    [NativeManifoldTheory]
    [MemberData(nameof(Names))]
    public async Task A_Project_Of_An_Older_Version_Opens_With_The_Same_Design(string name)
    {
        var fault = await Fault(Path.Combine(Repository, name), RepositoryFiles.Path("testdata", "stl"));
        Assert.True(fault is null, fault);
    }

    // Row P0.515: the member of a stored design that holds each kind of record. A new kind gets its member in
    // OldProjectContent.Read and its line here.
    private static readonly Dictionary<Type, string> Members = new()
    {
        [typeof(BodyRecord)] = "Bodies", [typeof(SketchRecord)] = "Sketches", [typeof(ImageRecord)] = "Images", [typeof(DatumRecord)] = "Datums",
        [typeof(PartReference)] = "References", [typeof(SheetRecord)] = "Sheets", [typeof(JointRecord)] = "Joints",
        [typeof(RequirementRecord)] = "Requirements", [typeof(GroupRecord)] = "Groups", [typeof(IntendedContactRecord)] = "IntendedContacts",
        [typeof(ScrewRecord)] = "Screws", [typeof(HardwareRecord)] = "Hardware", [typeof(FasteningRecord)] = "Fastenings", [typeof(FitRecord)] = "Fits", [typeof(DataSheetRecord)] = "DataSheets", [typeof(MakingRecord)] = "Makings",
        [typeof(MotorRecord)] = "Motors", [typeof(SpringRecord)] = "Springs", [typeof(TransmissionRecord)] = "Transmissions",
        [typeof(MotionRecord)] = "Motions", [typeof(FloorRecord)] = "Floor", [typeof(MotionConditionsRecord)] = "MotionConditions",
        [typeof(NamedSizeRecord)] = "NamedSizes", [typeof(SizeLinkRecord)] = "SizeLinks", [typeof(LookRecord)] = "Looks",
        [typeof(MotionTrialRecord)] = "MotionTrials", [typeof(ContactShapeRecord)] = "ContactShapes",
        [typeof(ComponentRecord)] = "Components", [typeof(ConnectionRecord)] = "Connections", [typeof(PinOrderRecord)] = "PinOrders",
        [typeof(ElectricConditionsRecord)] = "ElectricConditions", [typeof(StrengthCheckRecord)] = "StrengthChecks", [typeof(WirePathRecord)] = "WirePaths",
        [typeof(SavedViewRecord)] = "SavedViews",
    };

    // The kinds that no kept project holds yet, each with its reason. A kind leaves this list when a project holds it.
    private static readonly Dictionary<Type, string> KindsWithNoProject = [];

    // The kept projects hold each kind of record, so a change of the saved form of a kind shows on an old file. The test reads the
    // stored designs, and the test above proves that the present engine reads the same from the projects.
    [Fact]
    public void Each_Kind_Of_Record_Is_In_A_Kept_Project()
    {
        var designs = Projects(Repository).Select(path => JsonNode.Parse(File.ReadAllText(Path.ChangeExtension(path, ".json")))!.AsObject()).ToList();
        bool Held(Type kind) => designs.Any(design => design[Members[kind]] is JsonObject or JsonArray { Count: > 0 });

        var kinds = RecordKinds.All.List.Select(kind => kind.Record).ToList();
        var unknown = kinds.Where(kind => !Members.ContainsKey(kind) && !KindsWithNoProject.ContainsKey(kind)).Select(kind => kind.Name);
        var absent = kinds.Where(kind => Members.ContainsKey(kind) && !KindsWithNoProject.ContainsKey(kind) && !Held(kind)).Select(kind => kind.Name);
        var faults = string.Join(", ", unknown.Concat(absent));
        Assert.True(faults.Length == 0, $"No project of testdata/projects holds these kinds of record: {faults}. Add them to a new project, as its README.md says, or to KindsWithNoProject with the reason.");
        Assert.All(KindsWithNoProject, pair =>
        {
            Assert.False(Members.ContainsKey(pair.Key) && Held(pair.Key), $"A project holds {pair.Key.Name}: remove it from KindsWithNoProject.");
            Assert.NotEmpty(pair.Value);
        });
    }

    // One test for the whole folder of the setting, so the count of the tests is the same on each computer. With no setting it reads
    // nothing: a run on the projects of the owner is a local run, and the ledger names it.
    [NativeManifoldFact]
    public async Task Each_Project_Of_The_Folder_Of_The_Setting_Opens_With_The_Same_Design()
    {
        var faults = await Faults(Environment.GetEnvironmentVariable(FolderSetting));
        Assert.True(faults.Count == 0, string.Join("\n", faults));
    }

    // Each project of the folder that does not open with its stored design. A folder that is absent or that holds no project is a
    // fault, because a test that read nothing is not evidence.
    private async Task<IReadOnlyList<string>> Faults(string? setting)
    {
        if (string.IsNullOrEmpty(setting))
            return [];
        var folder = Path.GetFullPath(setting);
        if (!Directory.Exists(folder) || Projects(folder) is not { Length: > 0 } projects)
            return [$"The setting {FolderSetting} names a folder with no project."];
        var faults = new List<string>();
        foreach (var project in projects)
            if (await Fault(project, Path.Combine(folder, "assets")) is { } fault)
                faults.Add(fault);
        return faults;
    }

    // Opens a copy of the project, and gives null or what is not the same, with the name of the file and the step.
    private async Task<string?> Fault(string original, string assets)
    {
        var name = Path.GetFileName(original);
        var file = Path.ChangeExtension(original, ".json");
        if (!File.Exists(file))
            return $"{name} has no stored design {Path.GetFileName(file)}. The head of OldProjectContent.cs says how to make it.";
        var stored = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsObject();
        var known = stored[KnownFailure]?.GetValue<string>();
        if (string.IsNullOrEmpty(known) && !stored.ContainsKey("Version"))
            return $"{Path.GetFileName(file)} holds no design and no {KnownFailure}.";
        var before = await File.ReadAllBytesAsync(original);
        var copy = Path.Combine(_folder, "copy-of-" + name);
        await File.WriteAllBytesAsync(copy, before);

        JsonObject now;
        try
        {
            now = await OldProjectContent.Read(copy, assets);
        }
        catch (Exception failure)
        {
            return failure is DocumentFileException && known is not null && failure.Message.StartsWith(known, StringComparison.Ordinal)
                ? null
                : $"{name} does not open: {failure.Message}";
        }

        if (known is not null)
            return $"{name} opens, and its stored design says {KnownFailure} {known}. Store its design now.";
        var differences = OldProjectContent.Differences(stored, now);
        if (differences.Count > 0)
            return $"{name} opens with another design, {differences.Count} differences:\n  {string.Join("\n  ", differences.Take(20))}";
        return before.AsSpan().SequenceEqual(File.ReadAllBytes(copy)) ? null : $"The open of {name} changed its file.";
    }

    // The folder of the setting: a good project and a known failure are no fault; each other form is one, with its name.
    [NativeManifoldFact]
    public async Task The_Folder_Of_The_Setting_Names_Each_Project_That_Is_Not_The_Same()
    {
        Assert.Empty(await Faults(null));
        var folder = Directory.CreateDirectory(Path.Combine(_folder, "own")).FullName;
        Assert.Contains("no project", Assert.Single(await Faults(folder)));
        Assert.Contains("no project", Assert.Single(await Faults(Path.Combine(folder, "absent"))));

        var project = await File.ReadAllTextAsync(Path.Combine(Repository, "part-references.3de"));
        var design = await File.ReadAllTextAsync(Path.Combine(Repository, "part-references.json"));
        var damaged = project.Replace("AddPartReference", "NoSuchCommand", StringComparison.Ordinal);
        var failure = $$"""{"{{KnownFailure}}":"{{DiagnosticCodes.IoLoadFailed}}: The entry of version 1 "}""";
        void Add(string name, string text, string? stored)
        {
            File.WriteAllText(Path.Combine(folder, name + ".3de"), text);
            if (stored is not null)
                File.WriteAllText(Path.Combine(folder, name + ".json"), stored);
        }

        Add("a-good", project, design);
        Add("b-known", damaged, failure);
        Assert.Empty(await Faults(folder));
        Assert.Empty(await Faults(Path.GetRelativePath(Environment.CurrentDirectory, folder)));

        Add("c-damaged", damaged, design);
        Add("d-changed", project, design.Replace("0.125", "0.25", StringComparison.Ordinal));
        Add("e-alone", project, null);
        Add("f-repaired", project, failure);
        Add("g-later-step", damaged, failure.Replace("version 1", "version 2", StringComparison.Ordinal));
        Add("h-empty", project, "{}");
        Assert.Collection(
            await Faults(folder),
            fault => Assert.Contains("c-damaged.3de does not open: E-IO-LOAD-FAILED: The entry of version 1 names the command NoSuchCommand", fault),
            fault => Assert.Contains("d-changed.3de opens with another design", fault),
            fault => Assert.Contains("e-alone.3de has no stored design", fault),
            fault => Assert.Contains("f-repaired.3de opens, and its stored design says", fault),
            fault => Assert.Contains("g-later-step.3de does not open", fault),
            fault => Assert.Contains("h-empty.json holds no design", fault));
    }

    // A stored design is what Text gives, so a new one that Text makes has the same form.
    [Fact]
    public void Text_Gives_The_Form_Of_Each_Stored_Design()
    {
        foreach (var project in Projects(Repository))
        {
            var stored = File.ReadAllText(Path.ChangeExtension(project, ".json"));
            Assert.Equal(stored, OldProjectContent.Text(JsonNode.Parse(stored)!.AsObject()));
        }
    }

    // The proof of the row: without the handler of one command, the open fails, and its message names the step and the command.
    [NativeManifoldFact]
    public async Task An_Open_With_No_Handler_Of_A_Command_Names_The_Step()
    {
        using var backend = new ManifoldGeometryBackend();
        var full = DesignHosting.CreateDefault(backend);
        var commands = new CommandRegistry();
        foreach (var handler in HandlerCatalog.CommandHandlers().Where(handler => handler.CommandName != "RenameBody"))
            commands.Register(handler);
        var session = new DocumentSession(full with { CommandRegistry = commands });
        try
        {
            var failure = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Read(session, Path.Combine(Repository, "bookcase.3de")));
            Assert.Equal(DiagnosticCodes.IoLoadFailed, failure.Code);
            Assert.Contains("version 3 names the command RenameBody@", failure.Message);
        }
        finally
        {
            session.Close();
        }
    }

    // The comparison finds a changed value, a lost member, and a lost or a new item; it accepts new information and a new text of
    // a message.
    [Theory]
    [InlineData("""{"a":1,"b":[1,2]}""", 0)]
    [InlineData("""{"a":1,"b":[1,2],"c":3}""", 0)]
    [InlineData("""{"a":1.0000000000000002,"b":[1,2]}""", 1)]
    [InlineData("""{"b":[1,2]}""", 1)]
    [InlineData("""{"a":null,"b":[1,2]}""", 1)]
    [InlineData("""{"a":1,"b":[1]}""", 1)]
    [InlineData("""{"a":1,"b":[1,2,3]}""", 1)]
    [InlineData("""{"a":1,"b":{}}""", 1)]
    public void The_Comparison_Names_Each_Difference(string now, int count)
        => Assert.Equal(count, OldProjectContent.Differences(JsonNode.Parse("""{"a":1,"b":[1,2]}"""), JsonNode.Parse(now)).Count);

    // A sentence for a person can change, but a fault that comes or that leaves is a difference, and so is another code.
    [Theory]
    [InlineData("""{"Fault":{"Code":"E-A","Message":"new"},"Reason":"new","Screw":{"Fault":"new"}}""", 0)]
    [InlineData("""{"Fault":{"Code":"E-B","Message":"old"},"Reason":"old","Screw":{"Fault":"old"}}""", 1)]
    [InlineData("""{"Fault":null,"Reason":"old","Screw":{"Fault":null}}""", 2)]
    public void Only_The_Presence_And_The_Code_Of_A_Fault_Count(string now, int count)
    {
        var stored = JsonNode.Parse("""{"Fault":{"Code":"E-A","Message":"old"},"Reason":"old","Screw":{"Fault":"old"}}""");
        Assert.Equal(count, OldProjectContent.Differences(stored, JsonNode.Parse(now)).Count);
        Assert.NotEmpty(OldProjectContent.Differences(JsonNode.Parse("""{"Fault":null}"""), stored));
    }
}
