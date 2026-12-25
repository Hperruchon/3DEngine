using System.Text.Json;
using Design.Api.Http.Endpoints;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Contracts.Geometry;
using Design.Contracts.Groups;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.HistoryKinds;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Preview;
using Design.Tests.Governance;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Design.Tests.History;

// ADR-0297 (P0.287, TASK-0657): one description for each kind of record, and one list of them.
public class RecordKindsTests
{
    // The order of the list is the order of the events of a step, so these lines never move. A new kind goes after them.
    [Fact]
    public void The_Kinds_Of_The_List_Keep_Their_Order()
        => Assert.Equal(
            ["body", "sketch", "image", "datum", "reference", "sheet", "joint", "requirement", "group", "contact", "screw"],
            RecordKinds.All.List.Take(11).Select(kind => kind.Name));

    [Fact]
    public void Each_Kind_Of_The_Engine_Is_In_The_List() => Assert.Empty(Missing(RecordKinds.All));

    // The check above on a list with one kind left out, for each kind.
    [Fact]
    public void A_Kind_Left_Out_Of_The_List_Is_Found()
    {
        foreach (var kind in RecordKinds.All.List)
            Assert.Equal([kind.Record.Name], Missing(new RecordKinds([.. RecordKinds.All.List.Where(other => other != kind)])));
    }

    // Each record type of the engine that the list does not describe.
    private static IEnumerable<string> Missing(RecordKinds kinds) => new[] { typeof(Document).Assembly, typeof(RecordKind).Assembly }
        .SelectMany(assembly => assembly.GetTypes())
        .Where(type => !type.IsInterface && typeof(IDesignRecord).IsAssignableFrom(type) && kinds.List.All(kind => kind.Record != type))
        .Select(type => type.Name);

    // GET /schema/events names each event of each kind, so an agent knows it.
    [Fact]
    public void Each_Event_Of_Each_Kind_Is_In_The_Schema()
    {
        var schema = SchemaEventsEndpoint.Kinds.Select(entry => entry.Kind).ToHashSet();
        var events = RecordKinds.All.List.SelectMany(kind => new[] { kind.Name + ".created", kind.Name + ".removed", kind.RemovedByCommand }
            .Concat(kind.CommandChanges ? [kind.Name + ".changed"] : []));
        Assert.All(events, name => Assert.Contains(name, schema));
    }

    // The interface adds no member to the JSON of a body, whose identifier is in its handle.
    [Fact]
    public void The_Json_Of_A_Body_Does_Not_Change()
        => Assert.DoesNotContain("\"Id\":", JsonSerializer.Serialize(new BodyRecord(new BodyHandle(Guid.Empty), "Box")).Replace("\"Handle\":{\"Id\":", "", StringComparison.Ordinal), StringComparison.Ordinal);

    // ADR-0031 item 5: the kinds in the order of the list, and for each kind the created, the removed and the changed records, also when
    // the handler gives them in another order.
    [Fact]
    public async Task The_Events_Of_A_Step_Have_One_Order()
    {
        SheetRecord Sheet(string name) => new(Guid.NewGuid(), name, "A4", true, false, [], []);
        var (kept, gone) = (Sheet("A"), Sheet("B"));
        var kit = DesignHosting.CreateDefault(NullGeometryBackend.Instance);
        var handler = new ChangesHandler { Changes = [RecordChange.Created(kept), RecordChange.Created(gone)] };
        kit.CommandRegistry.Register(handler);
        var session = new DocumentSession(kit);
        await Applied(session, new ChangesCommand());
        handler.Changes =
        [
            RecordChange.Created(new GroupRecord(Guid.NewGuid(), "G", [], true, [])),
            RecordChange.Changed(kept with { Name = "C" }),
            RecordChange.Removed<SheetRecord>(gone.Id),
            RecordChange.Created(Sheet("D")),
        ];

        await Applied(session, new ChangesCommand(), new UndoCommand());

        Assert.Equal(
            [
                "command.applied", "sheet.created", "sheet.removed", "sheet.changed", "group.created",
                "command.applied", "sheet.created", "sheet.removed", "sheet.changed", "group.removed",
            ],
            kit.Events.Snapshot().Skip(3).Select(record => record.Kind));
        Assert.Equal(["A", "B"], await session.Read((document, _) => document.Sheets.Select(sheet => sheet.Name).Order(StringComparer.Ordinal).ToArray()));
    }

    // The bus and the history name no kind: no record type, no collection of the Document and no event of a kind.
    [Theory]
    [InlineData("Design.Core/CommandBus.cs")]
    [InlineData("Design.Core/StepHistory.cs")]
    public void The_Bus_And_The_History_Name_No_Kind(string path)
        => Assert.Empty(KindNames(File.ReadAllText(RepositoryFiles.Path(path))));

    [Theory]
    [InlineData("var x = (BodyRecord)y;", "BodyRecord")]
    [InlineData("var x = document.Joints;", "Joints")]
    [InlineData("var x = \"sheet.created\";", "sheet.created")]
    public void The_Scan_Finds_The_Name_Of_A_Kind(string source, string found) => Assert.Equal([found], KindNames(source));

    private static List<string> KindNames(string source)
    {
        var names = typeof(IDocumentView).GetProperties()
            .Where(property => property.PropertyType.IsGenericType && typeof(IDesignRecord).IsAssignableFrom(property.PropertyType.GetGenericArguments()[0]))
            .Select(property => property.Name)
            .Concat(RecordKinds.All.List.SelectMany(kind => new[] { kind.Record.Name, kind.GetType().Name }))
            .ToHashSet();
        return CSharpSyntaxTree.ParseText(source).GetRoot().DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.IdentifierToken)
                ? names.Contains(token.ValueText)
                : token.IsKind(SyntaxKind.StringLiteralToken) && RecordKinds.All.List.Any(kind => token.ValueText.StartsWith(kind.Name + ".", StringComparison.Ordinal)))
            .Select(token => token.ValueText)
            .ToList();
    }

    // A kind that exists only in the tests: undo, redo, save, open, fork and preview work, with its file and one line in the list.
    [Fact]
    public async Task A_New_Kind_Needs_One_File_And_One_Line()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.3de");
        try
        {
            var kit = Kit(new InProcessMeshBackend());
            var session = new DocumentSession(kit);
            DocumentFile.Create(session, path);
            var first = new NoteCommand { Text = "one" };
            var second = new NoteCommand { Text = "two" };
            await Applied(session, first, second, new NoteCommand { NoteId = first.CommandId, Text = "uno" }, new NoteCommand { NoteId = second.CommandId });
            Assert.Equal(["uno"], await Notes(session));

            await Applied(session, new UndoCommand());
            Assert.Equal(["two", "uno"], await Notes(session));
            await Applied(session, new UndoCommand());
            Assert.Equal(["one", "two"], await Notes(session));
            await Applied(session, new UndoCommand(), new RedoCommand(), new RedoCommand());
            Assert.Equal(["two", "uno"], await Notes(session));
            Assert.Equal(
                ["note.created", "note.created", "note.changed", "note.removed", "note.created", "note.changed", "note.removed", "note.created", "note.changed"],
                kit.Events.Snapshot().Where(record => record.Kind.StartsWith("note.", StringComparison.Ordinal)).Select(record => record.Kind));

            // The fork and its preview: one note more, one changed and one removed.
            var added = new NoteCommand { Text = "three" };
            var source = await session.Read((document, _) => ForkSource.Of(document));
            var fork = await DocumentFork.Run(
                source,
                [added, new NoteCommand { NoteId = first.CommandId, Text = "ein" }, new NoteCommand { NoteId = second.CommandId }],
                () => new InProcessMeshBackend(), null, CancellationToken.None, 0, PreviewWork.Most, Kit);
            Assert.Null(fork.FailedIndex);
            var notes = fork.Records.Of<NoteRecord>();
            Assert.Equal([new NoteRecord(added.CommandId, "three")], notes.Added);
            Assert.Equal([new NoteRecord(second.CommandId, "two")], notes.Removed);
            Assert.Equal([(new NoteRecord(first.CommandId, "uno"), new NoteRecord(first.CommandId, "ein"))], notes.Changed);
            Assert.Empty(fork.Bodies.Changed);
            Assert.Equal(["two", "uno"], await Notes(session));
            session.Close();

            // The open gives the same notes, and its history undoes and redoes them.
            var opened = new DocumentSession(Kit(new InProcessMeshBackend()));
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(["two", "uno"], await Notes(opened));
            await Applied(opened, new UndoCommand());
            Assert.Equal(["one", "two"], await Notes(opened));
            await Applied(opened, new RedoCommand());
            Assert.Equal(["two", "uno"], await Notes(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // The rules of a list of changes that no earlier test holds. Until ADR-0297 a handler had no place to give the first four.
    [Theory]
    [InlineData("changes a group", "never changes")]
    [InlineData("removes a sketch", "only an Undo removes")]
    [InlineData("gives a kind with no description", "has no description")]
    [InlineData("gives a sheet two times", "two times")]
    [InlineData("creates a sheet again", "created before")]
    [InlineData("removes a sheet that is not live", "not live")]
    [InlineData("moves a sketch to another datum", "must keep")]
    public async Task The_Bus_Refuses_A_Wrong_Change_And_The_Document_Stays(string fault, string reason)
    {
        var id = Guid.NewGuid();
        var sheet = new SheetRecord(id, "A", "A4", true, false, [], []);
        var group = new GroupRecord(id, "A", [], true, []);
        var sketch = new SketchRecord(id, Guid.Empty, null, [], [], [], [], []);
        var (good, wrong) = fault switch
        {
            "changes a group" => (RecordChange.Created(group), new[] { RecordChange.Changed(group) }),
            "removes a sketch" => (RecordChange.Created(sketch), [RecordChange.Removed<SketchRecord>(id)]),
            "gives a kind with no description" => (RecordChange.Created(sheet), [RecordChange.Created(new NoteRecord(id, "one"))]),
            "gives a sheet two times" => (RecordChange.Created(sheet), [RecordChange.Changed(sheet), RecordChange.Removed<SheetRecord>(id)]),
            "creates a sheet again" => (RecordChange.Created(sheet), [RecordChange.Created(sheet)]),
            "removes a sheet that is not live" => (RecordChange.Created(sheet), [RecordChange.Removed<SheetRecord>(Guid.NewGuid())]),
            _ => (RecordChange.Created(sketch), [RecordChange.Changed(sketch with { DatumId = Guid.NewGuid() })]),
        };
        var kit = DesignHosting.CreateDefault(NullGeometryBackend.Instance);
        var handler = new ChangesHandler { Changes = [good] };
        kit.CommandRegistry.Register(handler);
        var session = new DocumentSession(kit);
        await Applied(session, new ChangesCommand());
        handler.Changes = wrong;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => session.Apply(new ChangesCommand()));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
        Assert.Equal(1, await session.Read((document, _) => document.Version));
        Assert.Equal(2, kit.Events.Count);
    }

    // The default engine with one more command and one more line in the list of the kinds.
    private static DesignKit Kit(IGeometryBackend backend)
    {
        var kit = DesignHosting.CreateDefault(backend) with { Kinds = new RecordKinds([.. RecordKinds.All.List, new NoteKind()]) };
        kit.CommandRegistry.Register(new NoteHandler());
        return kit;
    }

    private static async Task Applied(DocumentSession session, params Command[] commands)
    {
        foreach (var command in commands)
        {
            var result = await session.Apply(command);
            Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        }
    }

    private static Task<string[]> Notes(DocumentSession session)
        => session.Read((document, _) => document.Records<NoteRecord>().Select(note => note.Text).Order(StringComparer.Ordinal).ToArray());

    private sealed record ChangesCommand : Command
    {
        public override string Name => "Changes";

        public override int SchemaVersion => 1;
    }

    private sealed class ChangesHandler : ICommandHandler
    {
        public IReadOnlyList<RecordChange> Changes { get; set; } = [];

        public string CommandName => "Changes";

        public int SchemaVersion => 1;

        public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

        public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

        public Command Create(CommandInput input) => new ChangesCommand();

        public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
            => Task.FromResult(CommandHandlerResult.Success(Design.Contracts.Outputs.Empty, changes: Changes));
    }
}
