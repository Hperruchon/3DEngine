using Design.Contracts.Geometry;
using Design.Contracts.Schema;

namespace Design.Contracts.Handlers;

public interface ICommandHandler
{
    string CommandName { get; }
    int SchemaVersion { get; }

    // Schema declarations per ADR-0013 §1. The handler is the single source
    // of truth; /schema/commands/{name}@{version} projects these directly.
    IReadOnlyDictionary<string, FieldSchema> Parameters { get; }
    IReadOnlyDictionary<string, FieldSchema> Outputs { get; }

    // Handle receives the active backend per ADR-0012 §2. Backends are
    // caches; the bus passes whatever the current backend is on each call.
    // Replay against a fresh backend is just a call with a different
    // backend argument. Handlers that don't need geometry ignore the
    // parameter; the bus always passes a non-null backend (typically
    // NullGeometryBackend when no real one is wired).
    Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct);

    // Per ADR-0016: the handler builds its own command from bound parameters.
    // The host finds the handler, binds the raw values against Parameters
    // above, then calls this. No host holds the name of a command.
    // ParameterBinder has already checked each required field and each type,
    // so an implementation reads the values directly.
    Command Create(CommandInput input);
}

// Per ADR-0016. A record, not three loose arguments, so a later field adds
// no second contract change.
public sealed record CommandInput(
    IReadOnlyDictionary<string, object?> Parameters,
    Guid CommandId,
    long? ExpectedDocumentVersion);

// ADR-0297 item 3 (P0.287, TASK-0657): what a command does to one record. The order of the values is the order of the events of one kind
// in a step (ADR-0031 item 5), so it never changes.
public enum RecordAction
{
    Created,
    Removed,
    Changed,
}

// ADR-0297 item 3: one change of one record of the design. Kind is the type of the record. Record is the new record, or null for a
// removal. A command gives the changes of each kind in this one form, so a new kind changes nothing here.
public sealed class RecordChange
{
    private RecordChange(RecordAction action, Type kind, Guid id, IDesignRecord? record)
        => (Action, Kind, Id, Record) = (action, kind, id, record);

    public RecordAction Action { get; }

    public Type Kind { get; }

    public Guid Id { get; }

    public IDesignRecord? Record { get; }

    public static RecordChange Created(IDesignRecord record) => Of(RecordAction.Created, record);

    public static RecordChange Changed(IDesignRecord record) => Of(RecordAction.Changed, record);

    public static RecordChange Removed<T>(Guid id) where T : class, IDesignRecord => new(RecordAction.Removed, typeof(T), id, null);

    private static RecordChange Of(RecordAction action, IDesignRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new(action, record.GetType(), record.Id, record);
    }
}

// Changes holds each record that the command creates, removes or changes (ADR-0297 item 3). A handler gives a record one time. It
// creates a record with a new identifier, and it removes or changes only a live record. The description of the kind in
// Design.Core/HistoryKinds says which changes a kind permits and what a change must keep. The bus refuses a list that breaks a rule.
public sealed record CommandHandlerResult(
    Outputs Outputs,
    IReadOnlyList<Diagnostic> Diagnostics,
    ErrorDetail? Error,
    IReadOnlyList<RecordChange> Changes)
{
    public bool IsSuccess => Error is null;

    // ADR-0031 item 7: Undo or Redo asks the bus to reverse the last step, or to apply
    // again the last undone step. The bus computes the changes from its history, so a
    // result with a move gives no change; the bus refuses one that does. None
    // by default: the command is a step.
    public HistoryMove History { get; init; } = HistoryMove.None;

    // ADR-0297 item 3: the named lists are a short form for the eleven kinds that existed before ADR-0297. A new kind gets no list
    // here: its handler gives its changes in the list "changes".
    public static CommandHandlerResult Success(
        Outputs outputs,
        IReadOnlyList<Diagnostic>? diagnostics = null,
        IReadOnlyList<BodyRecord>? createdBodies = null,
        IReadOnlyList<BodyHandle>? consumedBodies = null,
        IReadOnlyList<BodyRecord>? changedBodies = null,
        IReadOnlyList<Sketch.SketchRecord>? createdSketches = null,
        IReadOnlyList<Sketch.SketchRecord>? changedSketches = null,
        IReadOnlyList<Images.ImageRecord>? createdImages = null,
        IReadOnlyList<Images.ImageRecord>? changedImages = null,
        IReadOnlyList<Sketch.DatumRecord>? createdDatums = null,
        IReadOnlyList<Sketch.DatumRecord>? changedDatums = null,
        IReadOnlyList<Assembly.PartReference>? createdReferences = null,
        IReadOnlyList<Drawing.SheetRecord>? createdSheets = null,
        IReadOnlyList<Drawing.SheetRecord>? changedSheets = null,
        IReadOnlyList<Guid>? removedSheets = null,
        IReadOnlyList<Joints.JointRecord>? createdJoints = null,
        IReadOnlyList<Joints.JointRecord>? changedJoints = null,
        IReadOnlyList<Guid>? removedJoints = null,
        IReadOnlyList<Requirements.RequirementRecord>? createdRequirements = null,
        IReadOnlyList<Requirements.RequirementRecord>? changedRequirements = null,
        IReadOnlyList<Guid>? removedRequirements = null,
        IReadOnlyList<Groups.GroupRecord>? createdGroups = null,
        IReadOnlyList<Guid>? removedGroups = null,
        IReadOnlyList<Requirements.IntendedContactRecord>? createdContacts = null,
        IReadOnlyList<Guid>? removedContacts = null,
        IReadOnlyList<Fasteners.ScrewRecord>? createdScrews = null,
        IReadOnlyList<Guid>? removedScrews = null,
        IReadOnlyList<RecordChange>? changes = null)
    {
        var all = new List<RecordChange>();
        Add(all, createdBodies, RecordChange.Created);
        Add(all, consumedBodies, handle => RecordChange.Removed<BodyRecord>(handle.Id));
        Add(all, changedBodies, RecordChange.Changed);
        Add(all, createdSketches, RecordChange.Created);
        Add(all, changedSketches, RecordChange.Changed);
        Add(all, createdImages, RecordChange.Created);
        Add(all, changedImages, RecordChange.Changed);
        Add(all, createdDatums, RecordChange.Created);
        Add(all, changedDatums, RecordChange.Changed);
        Add(all, createdReferences, RecordChange.Created);
        Add(all, createdSheets, RecordChange.Created);
        Add(all, removedSheets, RecordChange.Removed<Drawing.SheetRecord>);
        Add(all, changedSheets, RecordChange.Changed);
        Add(all, createdJoints, RecordChange.Created);
        Add(all, removedJoints, RecordChange.Removed<Joints.JointRecord>);
        Add(all, changedJoints, RecordChange.Changed);
        Add(all, createdRequirements, RecordChange.Created);
        Add(all, removedRequirements, RecordChange.Removed<Requirements.RequirementRecord>);
        Add(all, changedRequirements, RecordChange.Changed);
        Add(all, createdGroups, RecordChange.Created);
        Add(all, removedGroups, RecordChange.Removed<Groups.GroupRecord>);
        Add(all, createdContacts, RecordChange.Created);
        Add(all, removedContacts, RecordChange.Removed<Requirements.IntendedContactRecord>);
        Add(all, createdScrews, RecordChange.Created);
        Add(all, removedScrews, RecordChange.Removed<Fasteners.ScrewRecord>);
        if (changes is not null)
            all.AddRange(changes);
        return new(outputs, diagnostics ?? Array.Empty<Diagnostic>(), null, all);

        static void Add<T>(List<RecordChange> all, IReadOnlyList<T>? items, Func<T, RecordChange> change)
        {
            for (var i = 0; i < (items?.Count ?? 0); i++)
                all.Add(change(items![i]));
        }
    }

    public static CommandHandlerResult Failure(
        ErrorDetail error,
        IReadOnlyList<Diagnostic>? diagnostics = null)
        => new(
            Outputs.Empty,
            diagnostics ?? Array.Empty<Diagnostic>(),
            error,
            Array.Empty<RecordChange>());
}

// ADR-0031 item 7: the move in the history of the Document that a result asks for.
public enum HistoryMove
{
    None,
    Undo,
    Redo,
}
