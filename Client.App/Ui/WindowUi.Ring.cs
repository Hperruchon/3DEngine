using System.Numerics;
using ImGuiNET;
using Client.Core.Numeric;
using Client.Core.Sketching;

namespace Client.App.Ui;

// Row B2.8 (TASK-0673, ADR-0309): the ring of tools around a selected body, a sketch and a part (ADR-0081, ADR-0086, ADR-0174) went away.
// Window/ToolRing.cs opens around the finger in its place. This file keeps what other places still use: the tools by their label, until the
// commands leave the old window, and the circle that the arc of a proposal follows (ADR-0092), until row B2.13.
internal sealed unsafe partial class WindowUi
{
    // The width of the band of the arc of a proposal.
    public const float RingBand = 68f;

    // The circle of the arc of a proposal: its centre and its inner radius.
    internal sealed record RingLayout(Vector2 Centre, float Inner)
    {
        public float Outer => Inner + RingBand;
    }

    // The circle on a landscape display: its inner radius is a third of the height, at least 160 pixels, and less when the height between the
    // top and the anchors is small, but at least 100.
    internal static RingLayout Layout(Vector2 display, float middle, Vector4 inset = default, float anchorsTop = float.MaxValue)
    {
        var height = Math.Min(display.Y - inset.W, anchorsTop - 8f) - inset.Y;
        var inner = Math.Min(Math.Clamp(display.Y / 3f, 160f, 375f), Math.Max(100f, (height / 2f) - RingBand - 16f));
        var reach = inner + RingBand + 16f;
        return new RingLayout(new Vector2(middle, Math.Clamp(display.Y / 2f, reach, Math.Max(reach, display.Y - reach))), inner);
    }

    // Finding V135 of the codebase review of 2026-11-07 (c) (TASK-0281): a release over a window belongs to the window. While an
    // item of a window is active, ImGui counts the window as not hovered unless the flag says so, so until TASK-0281 the ring,
    // the rows and the chips took a release over a row of a window too, and one tap gave two actions.
    private static bool OverWindowAtRelease()
        => ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

    // ADR-0116 item 2: true while the host turns, pans or zooms the view (GestureFadeTimer); the host sets it before each frame.
    public bool CameraGesture { get; set; }

    // ADR-0086 (the redesign, slice f, TASK-0275): the tools of the active sketch, in the order of the window of the sketch,
    // and the kind of each one; Finish ends the sketch.
    internal static readonly IReadOnlyList<(string Label, SketchToolKind? Kind)> SketchRingTools =
    [
        ("Rectangle", SketchToolKind.Rectangle), (LineToolLabel, SketchToolKind.Line),
        (SelectToolLabel, SketchToolKind.Select),
        (CircleToolLabel, SketchToolKind.Circle),
        (ArcToolLabel, SketchToolKind.Arc),
        (FinishLabel, null),
    ];

    // The tool of the active sketch in this frame, or null with no active sketch.
    private SketchToolKind? _sketchTool;

    // The panel of the sketch of this frame, and the window of the sketch of the last frame.
    private SketchPanel? _sketchPanel;
    private Vector4? _sketchWindow;

    // ADR-0086 item 2: a tool of the sketch, as its button of the window of the sketch does.
    private void UseSketchTool(string label)
    {
        if (SketchRingTools.FirstOrDefault(tool => tool.Label == label) is not ({ } _, var kind))
            return;
        _actions.Add(kind is { } tool ? new SketchToolAction(tool) : new FinishSketchAction());
    }

    // A tool of the selected body, by its label.
    private void Use(string label, LiveBody body)
    {
        // ADR-0199 item 2 (phase R23, TASK-0497): "Turn" opens the pad of the angle of the pivot.
        if (label == JointControls.TurnLabel && Pieces.JointControls.Turns(body.Id) && Pieces.JointControls.Joint is { } joint)
            OpenPad(new NumericPad(_texts.Get("joint.turn"), JointControls.DegreeUnit, new PadField(_texts.Get("joint.angle"), SketchText.Number(Math.Round(TurnHandle.Degrees(joint.Value), 2, MidpointRounding.AwayFromZero) + 0.0))),
                values => { var value = TurnHandle.FromDegrees(values[0])!; return new SetJointValueAction(joint.JointId, value.Cos, value.Sin); }, scope: PadScope.Body);
        // ADR-0202 items 2 and 3 (phase R27, TASK-0503): "Turn" of a body that no joint holds opens the pad of a turn about the axis
        // of the view, and "Snap" arms the next tap.
        else if (label == JointControls.TurnLabel && !Pieces.JointControls.Held(body.Id))
        {
            var axis = Pieces.PlaceControls.ViewAxis;
            OpenPad(new NumericPad(Pieces.PlaceControls.TurnTitle, JointControls.DegreeUnit, new PadField(_texts.Get("joint.angle"), "0")), values => new TurnBodyAction(body.Id, axis, values[0]), scope: PadScope.Body);
        }
        // ADR-0240 item 5 (phase R38b1, TASK-0553): "Status" opens the card of the body, and closes it.
        else if (label == ConstraintCard.Label(_texts) && Pieces.JointControls.Held(body.Id)) Pieces.AnswerCard.Toggle(body.Id); else if (label == FunctionTool.Label(_texts)) _actions.Add(new StartFunctionAction(body.Id));
        else if (label == BendingTool.Label(_texts)) OpenPad(new NumericPad(BendingTool.Label(_texts), _texts.Get("strength.newton"), new PadField(_texts.Get("strength.force"), SketchText.Number(Pieces.BendingTool.ForceN))), values => new AskBendingAction(body.Id, values[0]), scope: PadScope.Body);
        else if (label == PlaceControls.SnapLabel && !Pieces.JointControls.Held(body.Id))
            _actions.Add(new SnapBodyAction(body.Id));
        // ADR-0212 item 5 (phase R36, TASK-0520): "Joint" arms the six taps, and a kind after them sends the joint.
        else if (label == PlaceControls.JointLabel && !Pieces.JointControls.Held(body.Id))
            _actions.Add(new JointArmAction(body.Id));
        // ADR-0233 items 2 and 3 (phase R38c, TASK-0545): "Fix here" and "Face on face" arm their taps.
        else if (label == PlaceControls.FixHereLabel && !Pieces.JointControls.Held(body.Id))
            _actions.Add(new FixHereAction(body.Id));
        else if (label == PlaceControls.FaceOnFaceLabel && !Pieces.JointControls.Held(body.Id))
            _actions.Add(new FaceOnFaceAction(body.Id));
        else if (Pieces.PlaceControls.Chooses(body.Id) && PlaceControls.JointKinds.FirstOrDefault(kind => kind.Label == label) is { Kind: { } jointKind })
            _actions.Add(new JointKindAction(jointKind));
        else if (label == MoveLabel)
            OpenPad(new NumericPad(MoveLabel, _unit, new("dx", "0"), new("dy", "0"), new("dz", "0")), values => new MoveBodyAction(body.Id, values[0], values[1], values[2]), scope: PadScope.Body);
        else if (label == SetDistanceLabel)
            _actions.Add(new EditDistanceAction(body.Id));
        else if (label == SetSizeLabel && _face?.Primitive is { } primitive)
            _actions.Add(new EditSizeAction(primitive.Feature));
        else if (label == HideLabel || label == ShowLabel)
            _actions.Add(new SetVisibleAction(body.Id, !body.Visible));
        // ADR-0246 item 8: the host reads the dependants, and removes the body or opens the card.
        else if (label == RemoveCard.Label)
            _actions.Add(new RemoveBodyAction(body.Id));
        // ADR-0101 items 3 and 5: "Focus" starts a focus on the body, or ends it.
        else if (label == FocusLabel)
            _actions.Add(new FocusAction());
        // ADR-0119 item 1: "Edit sketch" opens the sketch that made the body, as the row "Made from" does; "Rename" opens the
        // name field of the rows, as a tap on the first row does.
        else if (label == EditSketchLabel && SketchStep is { } sketch)
            _actions.Add(new EditSketchAction(sketch.Id));
        else if (label == RenameLabel)
            StartRename(body);
        // ADR-0122 item 1: "Dimensions" turns the dimensions on or off, as the toggle of the panel does.
        else if (label == DimensionsLabel)
            _dimensions = !_dimensions;
    }
}
