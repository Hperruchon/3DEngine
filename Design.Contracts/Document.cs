namespace Design.Contracts;

public sealed class Document : IDocumentView
{
    public Guid DocumentId { get; }
    public Guid? ProjectId { get; }
    public int SchemaVersion { get; }
    public DateTime CreatedAt { get; }
    public DateTime UpdatedAt { get; private set; }

    // ADR-0015 item 7 (KD4): the one length unit of the Document. Each number of a
    // command is a double in this unit, and no code converts a number.
    public const string Millimetre = "mm";

    public string LengthUnit { get; }

    // ADR-0071 item 1 (phase P8b1, TASK-0202): the kind of the Document. A part holds the bodies, the sketches,
    // the images and the datums of one part. An assembly holds references to parts at a fixed version only. The
    // kind is fixed when the Document is made; a document file of an earlier version is a part.
    public const string Part = "part";

    public const string Assembly = "assembly";

    public string Kind { get; }

    private readonly List<LogEntry> _log = new();

    // Finding E26 of the codebase review of 2026-10-08 (TASK-0135): Log returned the list itself, and a
    // cast to List and a Clear moved the version from 2 to 0. Log is a read-only view of the list; the
    // public shape does not change.
    private readonly System.Collections.ObjectModel.ReadOnlyCollection<LogEntry> _logView;

    // The version counts applied commands: it is the count of entries in Log
    // (ADR-0020). A rejected command and a cancelled command do not change it,
    // so a replay of the log rebuilds it. Seq, the identity of an event, is a
    // separate counter that the command bus keeps (ADR-0005), and no code
    // computes one from the other. The version cannot go back, because no code
    // can set it (finding E10 of the codebase review of 2026-09-30).
    public long Version => _log.Count;

    // ADR-0015 item 5: each entry holds the command and the backend that applied it.
    public IReadOnlyList<LogEntry> Log => _logView;

    // Body projection per ADR-0012 §3. The Document holds handles + minimum
    // metadata; the backend owns the geometry data (ADR-0001 §3).
    // Mutation goes only through CommandBus's commit section. Since ADR-0021 the
    // collection holds the live bodies only: a command that consumes a body
    // removes it. A consumed body becomes live again only by an Undo of the step
    // that consumed it (ADR-0031 item 9).
    public IReadOnlyCollection<BodyRecord> Bodies => View<BodyRecord>();

    // ADR-0033 item 4: one record for each live sketch. Mutation goes only through the
    // commit section of the CommandBus, as for a body. An Undo of the step that created
    // a sketch removes it, and a Redo makes it live again.
    public IReadOnlyCollection<Sketch.SketchRecord> Sketches => View<Sketch.SketchRecord>();

    // ADR-0045 item 3: one record for each live image, as for a sketch.
    public IReadOnlyCollection<Images.ImageRecord> Images => View<Images.ImageRecord>();

    // ADR-0051 item 4: one record for each datum in effect, as for a sketch. The three origin
    // planes of ADR-0033 item 1 are not in this collection. The collection gives no order: a
    // rebuild takes the datums in the order of the log.
    public IReadOnlyCollection<Sketch.DatumRecord> Datums => View<Sketch.DatumRecord>();

    // ADR-0071 item 3: one record for each reference of an assembly, as for an image. A part holds none.
    public IReadOnlyCollection<Assembly.PartReference> References => View<Assembly.PartReference>();

    // ADR-0153 item 1 (phase P10.1, TASK-0389): one record for each live drawing sheet, as for an image.
    public IReadOnlyCollection<Drawing.SheetRecord> Sheets => View<Drawing.SheetRecord>();

    // ADR-0193 item 1 (phase P11a, TASK-0479): one record for each joint between two bodies of a part, as for a sheet.
    public IReadOnlyCollection<Joints.JointRecord> Joints => View<Joints.JointRecord>();

    // ADR-0226 item 1 (phase P13a, TASK-0538): one record for each requirement of the design, as for a joint.
    public IReadOnlyCollection<Requirements.RequirementRecord> Requirements => View<Requirements.RequirementRecord>();

    // ADR-0235 item 1 (phase P18, TASK-0547): one record for each group of bodies, as for a requirement.
    public IReadOnlyCollection<Groups.GroupRecord> Groups => View<Groups.GroupRecord>();

    // ADR-0254 item 3 (row P13b, TASK-0570): one record for each intended contact that no joint declares, as for a group.
    public IReadOnlyCollection<Requirements.IntendedContactRecord> IntendedContacts => View<Requirements.IntendedContactRecord>();

    // ADR-0255 item 2 (row P19, TASK-0571): one record for each screw, as for an intended contact.
    public IReadOnlyCollection<Fasteners.ScrewRecord> Screws => View<Fasteners.ScrewRecord>();

    public Document(Guid? projectId = null, int schemaVersion = 1, string lengthUnit = Millimetre, string kind = Part)
    {
        if (lengthUnit != Millimetre)
            throw new ArgumentException($"The length unit {lengthUnit} is not permitted; the millimetre ({Millimetre}) is the only permitted unit (ADR-0015 item 7).", nameof(lengthUnit));
        if (kind is not (Part or Assembly))
            throw new ArgumentException($"The kind {kind} is not permitted; a Document is a {Part} or an {Assembly} (ADR-0071 item 1).", nameof(kind));

        LengthUnit = lengthUnit;
        Kind = kind;
        _logView = _log.AsReadOnly();
        DocumentId = Guid.NewGuid();
        ProjectId = projectId;
        SchemaVersion = schemaVersion;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    // Finding E24 part 2 of the codebase review of 2026-10-04, answer 3 of 2026-12-20 (TASK-0628, ADR-0281): the command bus of
    // this Document, which its session makes and owns. The first bus claims the Document for its whole life, because the bus
    // holds the sequence of the events (finding E10); a second bus is refused. Until TASK-0628 a static table of Design.Core held
    // the bus of each Document. The type is object, because Design.Contracts does not reference Design.Core.
    private object? _bus;

    internal object? Bus => Volatile.Read(ref _bus);

    // True when the bus claimed this Document, false when another bus has it.
    internal bool Claim(object bus)
    {
        ArgumentNullException.ThrowIfNull(bus);
        return Interlocked.CompareExchange(ref _bus, bus, null) is null;
    }

    internal void AppendCommand(LogEntry entry)
    {
        _log.Add(entry);
        UpdatedAt = DateTime.UtcNow;
    }

    // ADR-0297 item 2 (P0.287, TASK-0657): the records of each kind, by their identifiers. The type of the record is the key of the
    // kind, so a new kind needs no member here. A replaced record keeps its place in its collection.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Dictionary<Guid, IDesignRecord>> _records = new();

    private Dictionary<Guid, IDesignRecord> Records(Type kind) => _records.GetOrAdd(kind, _ => []);

    private RecordView<T> View<T>() where T : class, IDesignRecord => new(Records(typeof(T)));

    IReadOnlyCollection<T> IDocumentView.Records<T>() => View<T>();

    // The live record, or null.
    internal IDesignRecord? FindRecord(Type kind, Guid id) => Records(kind).GetValueOrDefault(id);

    internal void AddRecord(IDesignRecord record) => Records(record.GetType())[record.Id] = record;

    internal void RemoveRecord(Type kind, Guid id) => Records(kind).Remove(id);

    internal void ReplaceRecord(IDesignRecord record)
    {
        var records = Records(record.GetType());
        if (!records.ContainsKey(record.Id))
            throw new InvalidOperationException($"No live {record.GetType().Name} {record.Id} to replace.");
        records[record.Id] = record;
    }

    // The live records of one kind: the view shows each later change, as the values of a dictionary do.
    private sealed class RecordView<T>(Dictionary<Guid, IDesignRecord> records) : IReadOnlyCollection<T>
        where T : class, IDesignRecord
    {
        public int Count => records.Count;

        public IEnumerator<T> GetEnumerator()
        {
            foreach (var record in records.Values)
                yield return (T)record;
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
