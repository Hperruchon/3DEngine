using Design.Contracts;
using Design.Contracts.Handlers;

namespace Design.Core.HistoryKinds;

// ADR-0297 item 5 (P0.287, TASK-0657): the list of the kinds of record. The order of the list is the order of the events of one step,
// so a new kind goes to the end of the list, and no line moves. RecordKindsTests fails when a kind of the contracts is not here.
internal sealed class RecordKinds
{
    public static RecordKinds All { get; } = new(
    [
        new BodyKind(),
        new SketchKind(),
        new ImageKind(),
        new DatumKind(),
        new ReferenceKind(),
        new SheetKind(),
        new JointKind(),
        new RequirementKind(),
        new GroupKind(),
        new ContactKind(),
        new ScrewKind(),
        new FitKind(),
        new DataSheetKind(),
        new MakingKind(),
        new MotorKind(),
        new SpringKind(),
        new TransmissionKind(),
        new MotionKind(),
        new FloorKind(),
        new ContactShapeKind(),
        new ComponentKind(),
        new ConnectionKind(),
        new PinOrderKind(),
        new WirePathKind(),
        new ElectricConditionsKind(),
        new StrengthCheckKind(),
        new SavedViewKind(),
        new MotionConditionsKind(),
        new MotionTrialKind(),
        new HardwareKind(),
        new NamedSizeKind(),
        new SizeLinkKind(),
        new LookKind(),
        new FasteningKind(),
    ]);

    private readonly Dictionary<Type, (RecordKind Kind, int Place)> _kinds;

    public RecordKinds(IReadOnlyList<RecordKind> list)
    {
        List = list;
        _kinds = list.Select((kind, place) => (kind, place)).ToDictionary(item => item.kind.Record, item => item);
    }

    public IReadOnlyList<RecordKind> List { get; }

    public RecordKind Of(Type record) => _kinds.TryGetValue(record, out var item)
        ? item.Kind
        : throw new InvalidOperationException($"The record {record.Name} has no description in RecordKinds (ADR-0297 item 5).");

    // The edits in the order of their events: the kinds in the order of the list, and for each kind the created records, then the
    // removed ones, then the changed ones (ADR-0031 item 5). Two edits of one group keep their order.
    public IReadOnlyList<RecordEdit> InOrder(IReadOnlyList<RecordEdit> edits)
        => edits.Count < 2 ? edits : [.. edits.OrderBy(edit => (_kinds[edit.Kind.Record].Place, edit.Action))];
}

// ADR-0297 item 4: one change of one record, with the record before it and after it. Before is null for a created record, and After is
// null for a removed one. So the history can reverse the change and can apply it again.
internal readonly record struct RecordEdit(RecordKind Kind, Guid Id, IDesignRecord? Before, IDesignRecord? After)
{
    public RecordAction Action => Before is null ? RecordAction.Created : After is null ? RecordAction.Removed : RecordAction.Changed;

    // ADR-0031 item 4: the change that an Undo gives.
    public RecordEdit Reversed => new(Kind, Id, After, Before);
}
