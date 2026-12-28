using Design.Contracts.Joints;
using Design.Mechanics.Motion;

namespace Design.Core.Commands;

// Row S11.1 (TASK-0837): what a place of the code takes for each kind of a joint. The place names each kind, so a new kind is a new
// parameter here, and each place that did not decide on it does not compile. A kind that does not exist throws. Before this row, such a
// kind was inside each limit, had no free motion or counted as a slider, and each of these can give a false "good".
public static class JointKinds
{
    public static T Of<T>(string kind, T @fixed, T pivot, T slider, T planar, T ball, T turningSlide) => kind switch
    {
        JointRecord.Fixed => @fixed,
        JointRecord.Pivot => pivot,
        JointRecord.Slider => slider,
        JointRecord.Planar => planar,
        JointRecord.Ball => ball,
        JointRecord.TurningSlide => turningSlide,
        _ => throw Unknown(kind),
    };

    // The same for the kinds of a motion, where a planar joint counts as fixed (MachineTree.Values).
    public static T Of<T>(JointKind kind, T @fixed, T pivot, T slider) => kind switch
    {
        JointKind.Fixed => @fixed,
        JointKind.Pivot => pivot,
        JointKind.Slider => slider,
        _ => throw Unknown(kind.ToString()),
    };

    public static ArgumentException Unknown(string kind) => new($"The kind '{kind}' is not a kind of a joint.", nameof(kind));
}
