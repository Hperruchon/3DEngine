using Design.Contracts.Joints;

namespace Client.App.Ui;

// ADR-0202, ADR-0212 and ADR-0233, a piece of the window since row B2.8 (TASK-0673): what a person can do to place a part. A part that no
// joint holds turns about the axis of the document nearest to the view, snaps with a face, and takes a joint. The host gives the axis of the
// view and the part that waits for the kind of its joint before each frame. The piece draws nothing: the ring and the bar show its tools.
internal sealed class PlaceControls(WindowTexts texts)
{
    // The names of the commands. The bar, the ring and the command field find a command by its name.
    public const string SnapLabel = "tool.snap", JointLabel = "tool.joint", FixedLabel = "tool.fixed", PivotLabel = "tool.pivot", SliderLabel = "tool.slider", TurningSlideLabel = "tool.turning-slide", BallLabel = "tool.ball";

    // ADR-0233 item 1: the two short ways to a joint.
    public const string FixHereLabel = "tool.fix-here", FaceOnFaceLabel = "tool.face-on-face";

    // ADR-0212 item 5: the name of each kind of the choice, and the kind of the joint that it sends.
    public static readonly IReadOnlyList<(string Label, string Kind)> JointKinds =
        [(FixedLabel, JointRecord.Fixed), (PivotLabel, JointRecord.Pivot), (SliderLabel, JointRecord.Slider), (TurningSlideLabel, JointRecord.TurningSlide), (BallLabel, JointRecord.Ball)];

    private Guid? _chooses;

    // The index of the axis of the document nearest to the direction of the view (BodyTurn.ViewAxis).
    public int ViewAxis { get; private set; } = 2;

    // The title of the pad of a turn about the axis of the view.
    public string TurnTitle => string.Format(System.Globalization.CultureInfo.CurrentUICulture, texts.Get("place.turn-about"), BodyTurn.AxisNames[ViewAxis]);

    // The axis of the view, and the child of a joint after its sixth tap, or null.
    public void Show(int axis, Guid? chooses) => (ViewAxis, _chooses) = (axis is >= 0 and <= 2 ? axis : 2, chooses);

    // ADR-0212 item 5: true when the body waits for the kind of its joint.
    public bool Chooses(Guid body) => _chooses == body;

    // ADR-0212 item 1: a mesh takes no move (E-MESH-UNSUPPORTED), and snaps with no selected face.
    public static bool Mesh(LiveBody body) => !Design.Core.ExactSolid.HasExactSolid(body.Kind);
}
