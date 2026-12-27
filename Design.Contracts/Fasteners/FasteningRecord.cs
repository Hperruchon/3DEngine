namespace Design.Contracts.Fasteners;

// ADR-0881 item 1 (row B11.6, TASK-1743): one fixing: the screw with its nut and washers, and the round holes that it needs in two bodies. It
// keeps only identities. The sizes are in the pieces of hardware and in the holes. HeadBodyId is the body under the head and HoldBodyId the body
// that holds the thread or the nut, each as the origin of its chain. Hold is one word of Holds.
public sealed record FasteningRecord(
    Guid Id,
    string Hold,
    Guid HeadBodyId,
    Guid HoldBodyId,
    IReadOnlyList<Guid> HardwareIds,
    IReadOnlyList<Guid> CutIds) : IDesignRecord
{
    // The screw cuts its thread in the plastic of the hold body.
    public const string Direct = "direct";

    // The screw goes through both bodies and a nut holds it.
    public const string Through = "through";

    public static readonly IReadOnlyList<string> Holds = [Direct, Through];
}
