using Design.Contracts;
using Design.Contracts.Fits;

namespace Design.Core.HistoryKinds;

// The functions of the gaps (ADR-0298 item 1).
internal sealed class FitKind : RecordKind<FitRecord>
{
    public override string Name => "fit";

    public override string Decisions => "ADR-0298 item 1";

    protected override Dictionary<string, object?> CreatedFields(FitRecord fit) => new()
    {
        ["fitId"] = fit.Id,
        ["function"] = fit.Function,
        ["faceA"] = fit.FaceA,
        ["faceB"] = fit.FaceB,
        ["oppositeA"] = fit.OppositeA,
        ["oppositeB"] = fit.OppositeB,
        ["minimum"] = fit.Minimum,
        ["maximum"] = fit.Maximum,
        ["source"] = fit.Source,
    };
}
