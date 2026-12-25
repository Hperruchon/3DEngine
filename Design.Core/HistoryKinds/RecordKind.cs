using Design.Contracts;
using Design.Contracts.Handlers;

namespace Design.Core.HistoryKinds;

// ADR-0297 item 4 (P0.287, TASK-0657): the description of one kind of record. The command bus, the history, the fork and the
// differences of a preview read it, and they name no kind. The document file holds the commands and no record, so it reads no
// description. To add a kind, write its record with IDesignRecord, write one file with its description, and add one line to RecordKinds.
internal abstract class RecordKind
{
    // The type of the record.
    public abstract Type Record { get; }

    // The first word of each event of the kind, for example "sketch" of sketch.created.
    public abstract string Name { get; }

    // The field of the payload that names the record.
    public virtual string IdField => Name + "Id";

    // ADR-0604 item 6: true when a record is the one value of a thing and has the identifier of this thing, for example the making of a body.
    // A command can then give the value again after a removal, and its first value gives the event <Name>.changed.
    public virtual bool OneForEachThing => false;

    // The event of a record that was not live.
    public string CreatedEvent => Name + (OneForEachThing ? ".changed" : ".created");

    // The decisions that give the rules of the changes, for the message of a refusal.
    public abstract string Decisions { get; }

    // True when a command can remove a record. An Undo always removes the record that its step created.
    public virtual bool CommandRemoves => true;

    // True when a command can give a new record with the same identifier.
    public virtual bool CommandChanges => true;

    // The event of a removal by a command or by its Redo. An Undo always gives <Name>.removed.
    public virtual string RemovedByCommand => Name + ".removed";

    // True when the new record keeps each part that a change must not touch.
    public abstract bool Keeps(IDesignRecord before, IDesignRecord after);

    // The payload of <Name>.created or <Name>.changed.
    public abstract Dictionary<string, object?> Fields(RecordAction action, IDesignRecord record);

    // The live records of the kind, copied, so the list stays valid after the read.
    public abstract IReadOnlyList<IDesignRecord> Copy(IDocumentView document);
}

internal abstract class RecordKind<T> : RecordKind
    where T : class, IDesignRecord
{
    public override Type Record => typeof(T);

    public override bool Keeps(IDesignRecord before, IDesignRecord after) => Keeps((T)before, (T)after);

    public override Dictionary<string, object?> Fields(RecordAction action, IDesignRecord record)
        => action == RecordAction.Changed ? ChangedFields((T)record) : CreatedFields((T)record);

    public override IReadOnlyList<IDesignRecord> Copy(IDocumentView document) => document.Records<T>().ToArray();

    protected abstract Dictionary<string, object?> CreatedFields(T record);

    protected virtual Dictionary<string, object?> ChangedFields(T record) => CreatedFields(record);

    protected virtual bool Keeps(T before, T after) => true;

    // True when a preview shows no difference between the two records. The equality of a record compares a list by reference, so a
    // kind whose record holds a list and whose preview needs the content gives its own comparison.
    public virtual bool Same(T before, T after) => before.Equals(after);
}
