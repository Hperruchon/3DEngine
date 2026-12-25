using System.Collections;
using Design.Contracts;

namespace Design.Core;

// ADR-0279 item 3 (P0.251, TASK-0619; finding E19 of the codebase review of 2026-10-04): the view of the Document and of the
// events that DocumentSession.Read gives. Each member, each collection and each enumerator checks that the section is still
// open, so a reference that leaves the section throws at its next use. A record that a reader copied out stays valid: the
// records are immutable.
internal sealed class SectionView : IDocumentView, IEventLog
{
    private readonly Document _document;
    private readonly IEventSink _events;
    private volatile bool _closed;

    public SectionView(Document document, IEventSink events)
    {
        _document = document;
        _events = events;
    }

    // The Document under a view, for a cache of the engine that has the Document as its key. A closed view throws.
    internal static Document Live(IDocumentView view) => view switch
    {
        Document document => document,
        SectionView section => section.Open(section._document),
        _ => throw new ArgumentException("The view is not a view of the engine.", nameof(view)),
    };

    // The session calls it when its section ends.
    public void Close() => _closed = true;

    private void Open()
    {
        if (_closed)
            throw new InvalidOperationException(
                "A reference to the Document or to the events left the section of DocumentSession.Read (ADR-0279). Copy the values that you need in the function.");
    }

    private T Open<T>(T value)
    {
        Open();
        return value;
    }

    public Guid DocumentId => Open(_document.DocumentId);
    public Guid? ProjectId => Open(_document.ProjectId);
    public int SchemaVersion => Open(_document.SchemaVersion);
    public DateTime CreatedAt => Open(_document.CreatedAt);
    public DateTime UpdatedAt => Open(_document.UpdatedAt);
    public string LengthUnit => Open(_document.LengthUnit);
    public string Kind => Open(_document.Kind);
    public long Version => Open(_document.Version);
    public IReadOnlyList<LogEntry> Log => new List(this, Open(_document.Log));
    public IReadOnlyCollection<BodyRecord> Bodies => new Collection<BodyRecord>(this, Open(_document.Bodies));
    public IReadOnlyCollection<Contracts.Sketch.SketchRecord> Sketches => new Collection<Contracts.Sketch.SketchRecord>(this, Open(_document.Sketches));
    public IReadOnlyCollection<Contracts.Images.ImageRecord> Images => new Collection<Contracts.Images.ImageRecord>(this, Open(_document.Images));
    public IReadOnlyCollection<Contracts.Sketch.DatumRecord> Datums => new Collection<Contracts.Sketch.DatumRecord>(this, Open(_document.Datums));
    public IReadOnlyCollection<Contracts.Assembly.PartReference> References => new Collection<Contracts.Assembly.PartReference>(this, Open(_document.References));
    public IReadOnlyCollection<Contracts.Drawing.SheetRecord> Sheets => new Collection<Contracts.Drawing.SheetRecord>(this, Open(_document.Sheets));
    public IReadOnlyCollection<Contracts.Joints.JointRecord> Joints => new Collection<Contracts.Joints.JointRecord>(this, Open(_document.Joints));
    public IReadOnlyCollection<Contracts.Requirements.RequirementRecord> Requirements => new Collection<Contracts.Requirements.RequirementRecord>(this, Open(_document.Requirements));
    public IReadOnlyCollection<Contracts.Groups.GroupRecord> Groups => new Collection<Contracts.Groups.GroupRecord>(this, Open(_document.Groups));
    public IReadOnlyCollection<Contracts.Requirements.IntendedContactRecord> IntendedContacts => new Collection<Contracts.Requirements.IntendedContactRecord>(this, Open(_document.IntendedContacts));
    public IReadOnlyCollection<Contracts.Fasteners.ScrewRecord> Screws => new Collection<Contracts.Fasteners.ScrewRecord>(this, Open(_document.Screws));
    public IReadOnlyCollection<T> Records<T>() where T : class, IDesignRecord => new Collection<T>(this, Open(((IDocumentView)_document).Records<T>()));

    public IReadOnlyList<EventRecord> Snapshot() => Open(_events.Snapshot());
    public int Count => Open(_events.Count);

    private class Collection<T>(SectionView view, IReadOnlyCollection<T> inner) : IReadOnlyCollection<T>
    {
        protected SectionView View => view;

        public int Count => view.Open(inner.Count);

        public IEnumerator<T> GetEnumerator() => new Enumerator(view, view.Open(inner.GetEnumerator()));

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Enumerator(SectionView view, IEnumerator<T> inner) : IEnumerator<T>
        {
            public T Current => inner.Current;
            object? IEnumerator.Current => Current;
            public bool MoveNext() => view.Open(inner.MoveNext());
            public void Reset() => inner.Reset();
            public void Dispose() => inner.Dispose();
        }
    }

    private sealed class List(SectionView view, IReadOnlyList<LogEntry> inner) : Collection<LogEntry>(view, inner), IReadOnlyList<LogEntry>
    {
        public LogEntry this[int index] => View.Open(inner[index]);
    }
}
