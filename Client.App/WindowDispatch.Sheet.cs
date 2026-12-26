using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Client.App.Ui;
using Client.Core.Models;
using Client.Core.Sketching;

namespace Client.App;

// Row B2.10 (TASK-0677; screens.md 2.1): the empty sheet of the start, the shapes of one gesture and the examples.
internal sealed partial class WindowDispatch
{
    // The half of the height or of the width of the sheet, the smaller one, in mm.
    private const double SheetHalf = 100.0;

    // The camera of the empty sheet: from above, X to the right. A turn by the person changes it, and then the view stays his.
    private const double SheetYaw = 0.0;
    private const double SheetPitch = Camera.MaximumPitchDegrees;

    private static readonly DatumFrame SheetPlane = new(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));

    private bool _sheetView;

    private bool EmptyDocument => _steps.Undo is null && _scene.LiveBodies.Count == 0 && _sketches.Live.Count == 0 && _images.Live.Count == 0 && _sheets.Live.Count == 0;

    // Before each frame: what the start shows, and the camera of the empty sheet.
    public void ShowSheet()
    {
        var start = _ui.Pieces.StartSheet;
        var empty = EmptyDocument;
        // The document got its first thing under the sheet. The next frame moves the camera, because the panels of the sheet still
        // take their part of the display in this one.
        if (start is { Shown: true, Empty: true } && !empty)
        {
            start.Hide();
            (start.Empty, start.InHand) = (false, false);
            return;
        }

        start.Empty = empty;
        start.InHand = empty && !start.Page && _sketchActions.Active is null && ProposalAccept is null && _ui.Pieces.NumberPad.Pad is null && !_ui.Pieces.PageOpen && !_ui.Pieces.FileMessages.Waits;
        // The arrow, Escape, an import or the first shape closed the start.
        if (_document is { Home: true } document && !start.Shown)
            document.Home = false;

        var window = _port.Extent;
        if (empty)
        {
            if (!_sheetView && window.width > 0 && window.height > 0)
            {
                _sheetView = true;
                Camera.LeaveFlat();
                (Camera.YawDegrees, Camera.PitchDegrees, Camera.Target) = (SheetYaw, SheetPitch, default);
                Camera.Distance = 1.0;
                Camera.Distance = SheetHalf / Math.Min(1.0, (double)window.width / window.height) / Camera.HalfHeight;
            }
        }
        else if (_sheetView && _sketchActions.Active is null && _scene.LiveBodies.Count > 0)
        {
            _sheetView = false;
            if (Camera is { Flat: null, YawDegrees: SheetYaw, PitchDegrees: SheetPitch })
            {
                SessionScene.ShowHomeView(Camera);
                FrameBodies();
            }
        }
    }

    // What a drag with one finger draws now, or null.
    public ShapeDrag.Target? ShapeTarget()
    {
        if (_ui.Pieces.StartSheet.InHand)
            return new ShapeDrag.Target(SketchToolKind.Rectangle, SheetPlane, null);
        if (_sketchActions.Tool.Kind is not (SketchToolKind.Rectangle or SketchToolKind.Circle) || ProposalAccept is not null || _ui.Pieces.NumberPad.Pad is not null || _ui.Pieces.PageOpen || _ui.Pieces.StartSheet.Page
            || _sketchActions.Active is not { } active || _sketches.Live.FirstOrDefault(sketch => sketch.SketchId == active) is not { } sketch)
            return null;
        return SketchOverlay.PlaneOf(_sketchActions.Lift?.Apply(sketch) ?? sketch) is { } plane ? new ShapeDrag.Target(_sketchActions.Tool.Kind, plane, active) : null;
    }

    // The places of the face where the outline sticks. The empty sheet has none.
    public IReadOnlyList<StickEdges.Place> StickPlaces(ShapeDrag.Target target) => target.Sketch is { } sketch ? _sketchActions.Places(sketch) : [];

    // The end of the drag. It gives the refusal or the note, or null.
    public string? DrawShape(ShapeDrag.Target target, ShapeDrag.Shape shape)
    {
        var text = WindowTexts.Say(target.Kind == SketchToolKind.Circle ? "step.circle" : "step.rectangle");
        var (refused, note) = _sketchActions.Draw(target.Kind, target.Sketch, shape, (command, group) => _steps.ExpectGroup([command], group, text));
        if (refused is not null)
            _steps.Forget();
        return refused ?? note;
    }

    // An example is a group of ordinary commands, so one Undo takes it back and each part can change.
    private string? AddExample(StartExample example)
    {
        var group = Guid.NewGuid();
        var commands = StartExamples.Of(example, group);
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say(example == StartExample.Axis ? "step.axis" : "step.arm"));
        if (_actions.SendGroup(commands) is not { } refused)
            return null;
        _steps.Forget();
        return refused;
    }
}
