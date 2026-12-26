namespace Client.Core.Input;

// What the person asks for, with no kind of device (ADR-0026 item 2). The host applies
// each intent to the state of the client: in R7, the camera and the selection.
public abstract record Intent;

// Turn the camera about its target by these angles.
public sealed record OrbitIntent(double YawDegrees, double PitchDegrees) : Intent;

// Move the camera and its target in the plane of the view, by these pixels of the window.
public sealed record PanIntent(double DxPixels, double DyPixels) : Intent;

// Multiply the distance of the camera by this factor; a factor below 1 comes closer.
public sealed record ZoomIntent(double Factor) : Intent;

// Select what is at this point of the window, in pixels.
public sealed record SelectIntent(double X, double Y) : Intent;

// Hide the body at this point of the window, or the selected body when the point is null
// (ADR-0029 items 4 and 5).
public sealed record HideIntent(double? X, double? Y) : Intent;

// Show each hidden body (ADR-0029 items 4 and 5).
public sealed record ShowAllIntent : Intent;

// Row B2.8 (TASK-0673, ADR-0309 item 1): a long press opens the ring of tools at this point, a slide of the same press aims at a
// direction, and its release ends the slide. A right click gives the first only.
public sealed record RingIntent(double X, double Y) : Intent;

public sealed record RingAimIntent(double X, double Y) : Intent;

public sealed record RingEndIntent(double X, double Y) : Intent;

// Row B2.8 (ADR-0309 item 4): show only the body at this point, or go back to each body.
public sealed record IsolateIntent(double X, double Y) : Intent;

// Stop the gesture in progress: a pointer was lost, or the key Escape came with no press on a handle of the gizmo.
// Finding V108 of the codebase review of 2026-11-06 (d) (TASK-0243): ByKey is true for the key Escape only, so a lost
// pointer does not go back from a selected face (ADR-0075 item 2).
public sealed record CancelIntent(bool ByKey = false) : Intent;

// Undo the last step of the document, or redo the last undone step (ADR-0032 item 9).
public sealed record UndoIntent : Intent;

public sealed record RedoIntent : Intent;

// A point of the active sketch at this point of the window, in pixels (ADR-0034 item 1). Only the
// mode Sketch gives it; the host gives it to the active tool.
public sealed record SketchPointIntent(double X, double Y) : Intent;

// Phase R11b (TASK-0134, ADR-0041 item 6): in the mode Sketch, the mouse at this point of the window
// with no button down or at the press of the left button, and the first contact of a touch or a pen
// while it is down. The host shows there the mark of the point that a tap would take. Finding V67 of
// the codebase review of 2026-10-31 (c) (TASK-0151): until then this comment said that a touch gives
// none.
public sealed record SketchHoverIntent(double X, double Y) : Intent;

// A handle of the translate gizmo (ADR-0038 item 4): an arrow along one axis, or a square in
// one plane.
public enum GizmoHandle
{
    X,
    Y,
    Z,
    XY,
    YZ,
    ZX,

    // ADR-0240 item 3 (phase R38b1, TASK-0553): the ring of a turn, for the turn handle of a pivot and of a planar joint.
    Turn,

    // ADR-0241 item 1 (phase R38b2, TASK-0554): a press on the selected body that a joint holds, which moves it along its free
    // motions.
    Body,

    // ADR-0266 item 2 (phase R29, TASK-0582): the arrow of the selected face, whose drag changes the value that owns the face.
    Face,

    // Row B2.10 (TASK-0677): a press anywhere with a rectangle or a circle in hand, whose drag draws the shape.
    Draw,

    // Row S5.15 (TASK-1690): a press on a point of the path of a wire, whose drag moves the point.
    Wire,
}

// ADR-0038 item 5: a drag of a handle of the gizmo. The start gives the handle and the point of
// the press, each motion and the release give the point of the pointer, in pixels of the
// window, and a cancel ends the drag with no command.
public sealed record GizmoStartIntent(GizmoHandle Handle, double X, double Y) : Intent;

public sealed record GizmoMoveIntent(double X, double Y) : Intent;

public sealed record GizmoEndIntent(double X, double Y) : Intent;

public sealed record GizmoCancelIntent : Intent;

// The mode of the intent layer, which the host sets (ADR-0034 item 1). In the mode Sketch the
// entries of IntentSettings.SketchMap replace the entries of IntentSettings.Map.
public enum IntentMode
{
    Scene,
    Sketch,
}

// A gesture that the IntentMachine recognises (ADR-0026 item 3).
public enum Gesture
{
    OneFingerDrag,
    TwoFingerDrag,
    Pinch,
    Tap,
    LeftDrag,
    MiddleDrag,
    ShiftLeftDrag,
    Wheel,
    Click,
    ArrowKeys,
    ShiftArrowKeys,
    PlusMinusKeys,

    // ADR-0029 item 4: a press of a finger or a pen with no motion that lasts at least
    // LongPressNanoseconds, a click of the right button, a tap of two fingers, the key H, and
    // Shift and H.
    LongPress,
    RightClick,
    TwoFingerTap,
    HKey,
    ShiftHKey,

    // ADR-0032 item 9 (Q1 A): a tap of three fingers, a tap of four fingers, Control and Z,
    // Control and Y, and Control, Shift and Z.
    ThreeFingerTap,
    FourFingerTap,
    ControlZKey,
    ControlYKey,
    ControlShiftZKey,

    // Row B2.8 (ADR-0309 item 4): a second tap, or a second click, at the place of the first.
    DoubleTap,
    DoubleClick,
}

// The action that a gesture gives.
public enum IntentAction
{
    None,
    Orbit,
    Pan,
    Zoom,
    Select,
    Hide,
    ShowAll,
    Undo,
    Redo,

    // ADR-0034 item 1: a point of the active sketch.
    SketchPoint,

    // Row B2.8 (ADR-0309 items 1 and 4).
    Ring,
    Isolate,
}

// The settings of the intent layer: the map from each gesture to an action, and the
// numbers of the gestures. The map is a user setting of the client (ADR-0007, ADR-0026
// item 3, decision D4). A gesture of motion (a drag or the arrow keys) gives orbit, pan,
// zoom or nothing; a gesture of scale (a pinch, the wheel, plus and minus) gives zoom or
// nothing; a gesture of a point (a tap, a click, a long press, a right click) gives select,
// hide or nothing; a gesture with no point (a tap of two, three or four fingers, H, Shift and
// H, and the keys of undo and redo) gives hide of the selection, show all, undo, redo or
// nothing (ADR-0029 item 4, ADR-0032 item 9). A gesture of a point can also give a point of a
// sketch (ADR-0034 item 1).
public sealed record IntentSettings
{
    public static IntentSettings Default { get; } = new();

    public IReadOnlyDictionary<Gesture, IntentAction> Map { get; init; } = new Dictionary<Gesture, IntentAction>
    {
        [Gesture.OneFingerDrag] = IntentAction.Orbit,
        [Gesture.LeftDrag] = IntentAction.Orbit,
        [Gesture.ArrowKeys] = IntentAction.Orbit,
        [Gesture.TwoFingerDrag] = IntentAction.Pan,
        [Gesture.MiddleDrag] = IntentAction.Pan,
        [Gesture.ShiftLeftDrag] = IntentAction.Pan,
        [Gesture.ShiftArrowKeys] = IntentAction.Pan,
        [Gesture.Pinch] = IntentAction.Zoom,
        [Gesture.Wheel] = IntentAction.Zoom,
        [Gesture.PlusMinusKeys] = IntentAction.Zoom,
        [Gesture.Tap] = IntentAction.Select,
        [Gesture.Click] = IntentAction.Select,
        [Gesture.DoubleTap] = IntentAction.Isolate,
        [Gesture.DoubleClick] = IntentAction.Isolate,
        [Gesture.LongPress] = IntentAction.Ring,
        [Gesture.RightClick] = IntentAction.Ring,
        [Gesture.HKey] = IntentAction.Hide,
        [Gesture.TwoFingerTap] = IntentAction.ShowAll,
        [Gesture.ShiftHKey] = IntentAction.ShowAll,
        [Gesture.ThreeFingerTap] = IntentAction.Undo,
        [Gesture.ControlZKey] = IntentAction.Undo,
        [Gesture.FourFingerTap] = IntentAction.Redo,
        [Gesture.ControlYKey] = IntentAction.Redo,
        [Gesture.ControlShiftZKey] = IntentAction.Redo,
    };

    // ADR-0034 item 1: the entries that replace the entries of Map in the mode Sketch. A tap or a
    // click gives a point of the sketch, and the gestures of a hide and of a show all give
    // nothing, so a gesture never hides a body during a sketch.
    public IReadOnlyDictionary<Gesture, IntentAction> SketchMap { get; init; } = new Dictionary<Gesture, IntentAction>
    {
        [Gesture.Tap] = IntentAction.SketchPoint,
        [Gesture.Click] = IntentAction.SketchPoint,
        [Gesture.DoubleTap] = IntentAction.None,
        [Gesture.DoubleClick] = IntentAction.None,
        [Gesture.LongPress] = IntentAction.Ring,
        [Gesture.RightClick] = IntentAction.Ring,
        [Gesture.TwoFingerTap] = IntentAction.None,
        [Gesture.HKey] = IntentAction.None,
        [Gesture.ShiftHKey] = IntentAction.None,
    };

    // The degrees of orbit for each pixel of a drag.
    public double OrbitDegreesPerPixel { get; init; } = 0.3;

    // The factor of the distance for one step of zoom (a turn of the wheel, a key).
    public double ZoomPerStep { get; init; } = 0.9;

    // The pixels of a vertical drag that give one step of zoom, when a drag gives zoom.
    public double PixelsPerZoomStep { get; init; } = 50;

    // The pixels of motion that one press of an arrow key gives.
    public double PixelsPerKey { get; init; } = 16;

    // A press that moves less than this, in pixels, is not a drag yet.
    public double DragSlopPixels { get; init; } = 4;

    // A tap or a click: shorter than this time, and with less motion than the slop.
    public ulong TapMaxNanoseconds { get; init; } = 300_000_000;

    // A long press: at least this time, and with less motion than the slop. The state machine decides it during the press, when
    // the host gives the time of the frame, or at the next sample (ADR-0309 item 1).
    public ulong LongPressNanoseconds { get; init; } = 280_000_000;

    // Row B2.8 (ADR-0309 item 4): the most time from the end of a tap to the start of the second, and the most distance.
    public ulong DoubleTapNanoseconds { get; init; } = 300_000_000;

    public double DoubleTapPixels { get; init; } = 24;

    public IntentAction ActionOf(Gesture gesture) => Map.TryGetValue(gesture, out var action) ? action : IntentAction.None;

    // The action of a gesture in a mode: in the mode Sketch, an entry of SketchMap wins.
    public IntentAction ActionOf(Gesture gesture, IntentMode mode)
        => mode == IntentMode.Sketch && SketchMap.TryGetValue(gesture, out var action) ? action : ActionOf(gesture);

    // Throws when a map gives a gesture an action that it cannot give.
    public IntentSettings Validated()
    {
        foreach (var (gesture, action) in Map.Concat(SketchMap))
        {
            var permitted = gesture switch
            {
                Gesture.Pinch or Gesture.Wheel or Gesture.PlusMinusKeys => action is IntentAction.None or IntentAction.Zoom,
                Gesture.Tap or Gesture.Click or Gesture.LongPress or Gesture.RightClick
                    => action is IntentAction.None or IntentAction.Select or IntentAction.Hide or IntentAction.SketchPoint or IntentAction.Ring,
                Gesture.DoubleTap or Gesture.DoubleClick => action is IntentAction.None or IntentAction.Isolate,
                Gesture.TwoFingerTap or Gesture.HKey or Gesture.ShiftHKey or Gesture.ThreeFingerTap or Gesture.FourFingerTap
                    or Gesture.ControlZKey or Gesture.ControlYKey or Gesture.ControlShiftZKey
                    => action is IntentAction.None or IntentAction.Hide or IntentAction.ShowAll or IntentAction.Undo or IntentAction.Redo,
                _ => action is IntentAction.None or IntentAction.Orbit or IntentAction.Pan or IntentAction.Zoom,
            };
            if (!permitted)
                throw new ArgumentException($"The gesture {gesture} cannot give the action {action}.", nameof(Map));
        }

        return this;
    }
}
