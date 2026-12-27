using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Preview;
using Design.Core.Queries;
using Client.App.Ui;

namespace Client.App.Tests;

// Row S11.1 (TASK-0837), case JNT-09: a kind of a joint that nobody knows stops at each place of the window that decides on a kind.
// Design.Tests/Joints/JointKindTests.cs holds the places of the calculation and the search of the two projects.
public sealed class JointKindTests
{
    private static readonly DatumFrame Frame = new(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));

    private static readonly JointValue Rest = new(1, 0, 0);

    private static readonly JointLimits Limits = new(Rest, new JointValue(0, 1, 10));

    private static JointRecord Joint(string kind) => new(Guid.NewGuid(), kind, Guid.NewGuid(), new JointConnector(null, null, Frame), Guid.NewGuid(), new JointConnector(null, null, Frame), Rest, Limits);

    private static JointGizmo.Shown Shown(string kind) => Joint(kind) is var joint ? JointGizmo.Of(joint, TurnHandle.Of(joint, BodyPlacement.Identity), []) : null!;

    private static LiveBody Body(Guid id) => new(id, "box", null, true, null, null);

    private static readonly Dictionary<string, Action<string>> Places = new()
    {
        ["ConstraintMarks"] = kind => ConstraintMarks.SymbolOf(kind),
        ["ConstraintTree"] = kind => ConstraintTree.Free([Joint(kind) is var joint ? joint : null!], [Body(joint.ParentBodyId), Body(joint.ChildBodyId)], joint.ChildBodyId),
        ["ConstraintCard"] = kind =>
        {
            var joint = Joint(kind);
            var known = new BodyMotions(joint.ChildBodyId, [], BodyMotions.Fixed, [new ConstraintState(joint.Id, ConstraintStates.Places)]);
            ConstraintCard.Of(joint.ChildBodyId, [joint], [], new FreeMotionsInfo([known]), "mm", WindowTexts.Of(System.Globalization.CultureInfo.GetCultureInfo("fr")));
        },
        ["JointGizmo.Ring"] = kind => JointGizmo.Ring(Joint(kind), Shown(kind).Connector, []),
        ["JointGizmo.TurnAxis"] = kind => JointGizmo.TurnAxis(Joint(kind), Shown(kind).Connector),
        ["JointGizmo.Moved"] = kind => JointGizmo.Moved(Shown(kind), (1, 0, 0)),
        ["JointGizmo.Shift"] = kind => JointGizmo.Shift(Shown(kind), Rest),
        ["JointGizmo.Text"] = kind => JointGizmo.Text(Joint(kind), Rest, "mm"),
        ["PreviewTexts"] = kind => PreviewTexts.LimitText(new LimitChange(Guid.NewGuid(), kind, Guid.NewGuid(), Limits, null), "", "mm"),
        ["JointControls"] = kind =>
        {
            var (controls, body) = (new JointControls(), Guid.NewGuid());
            controls.Show(new JointShown(body, Guid.NewGuid(), kind, Rest));
            controls.Turns(body);
        },
    };

    public static TheoryData<string> Names => [.. Places.Keys];

    [Theory]
    [MemberData(nameof(Names))]
    public void A_Kind_That_Nobody_Knows_Stops_And_Each_Other_Kind_Has_Its_Answer(string place)
    {
        Assert.Equal(JointKinds.Unknown("nothing").Message, Assert.Throws<ArgumentException>(() => Places[place]("nothing")).Message);
        foreach (var kind in JointRecord.Kinds)
            Places[place](kind);
    }
}
