using System.Numerics;
using Client.App.Ui;
using Client.Core.Models;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Contracts.View;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B7.13 (TASK-0695, ADR-0317): the camera in the hand and the saved views of the project.
internal sealed partial class WindowDispatch
{
    private ((object Session, long Version) Key, IReadOnlyList<SavedViewRecord> Views)? _views;

    private int _beside;

    private CameraAndLight CameraLight => _ui.Pieces.CameraAndLight;

    // One card at a time: a part in the hand or a sketch closes the tool.
    public void ShowCameraLight(long version)
    {
        // The card takes a part of the picture: the point in the middle of the free part stays there, when the card comes and when it goes.
        var beside = CameraLight.Rectangle is not null ? 1 : ColourCard.Rectangle is not null ? 2 : 0;
        if (beside != _beside)
        {
            _beside = beside;
            Camera.Shift = FreeMiddle();
        }

        if (!CameraLight.Open)
            return;
        if (Selection is not null || _scene.Bounds is null || _ui.Commands.SketchActive)
        {
            CameraLight.Open = false;
            return;
        }

        var key = ((object)_host.Session, version);
        if (_views is not { } read || read.Key != key)
            _views = read = (key, _host.Session.Query<SavedViewsInfo>(new GetSavedViewsQuery()).GetAwaiter().GetResult().Result?.Views ?? []);
        var (right, up, forward) = Camera.Axes();
        CameraLight.Show(read.Views, Camera.NoPerspective ? null : Camera.Lens(Aspect), Vector(right), Vector(up), Vector(forward), PartToFollow());
    }

    private float Aspect => _port.Extent is { height: > 0, width: > 0 } window ? (float)window.width / window.height : 1f;

    private static Vector3 Vector((double X, double Y, double Z) d) => new((float)d.X, (float)d.Y, (float)d.Z);

    private void OpenCameraLight()
    {
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        _toFollow = Selection is { } body ? _scene.LiveBodies.FirstOrDefault(live => live.Id == body)?.ShownId : null;
        _actions.Select(null);
        CameraLight.Open = true;
    }

    private void SetLens(double? lens)
    {
        Camera.SetLens(lens, Aspect);
        if (lens is not null || _scene.Bounds is not { } box)
            return;
        // With no perspective the distance changes no size, so the eye goes out of the part: the near plane cuts nothing.
        double Far(double low, double high, double at) => Math.Max(Math.Abs(low - at), Math.Abs(high - at));
        var (x, y, z) = (Far(box.Min.X, box.Max.X, Camera.Target.X), Far(box.Min.Y, box.Max.Y, Camera.Target.Y), Far(box.Min.Z, box.Max.Z, Camera.Target.Z));
        Camera.Distance = Math.Max(Camera.Distance, Math.Sqrt((x * x) + (y * y) + (z * z)) + (2.0 * Camera.NearPlane));
    }

    // The saved values place the camera at once, so the picture after « Garder » is the picture after each later opening.
    private string? KeepView(Guid? kept, string name)
    {
        var view = InHand(kept ?? Guid.Empty, name);
        var id = Guid.NewGuid();
        Command command = kept is null
            ? new AddSavedViewCommand { CommandId = id, GroupId = Guid.NewGuid(), View = view }
            : new SetSavedViewCommand { CommandId = id, GroupId = Guid.NewGuid(), View = view };
        if (SendLid([command], kept is null ? "step.add-saved-view" : "step.set-saved-view") is { } refused)
            return refused;
        var ended = kept is not null && _followed is not null && view.FollowsBodyId is null;
        Place(view with { Id = kept ?? id });
        return ended ? WindowTexts.Say("camera-light.follow-ended", name) : null;
    }

    private void ShowView(Guid id)
    {
        if (ViewOf(id) is { } view)
            Place(view);
    }

    private string? RenameView(Guid id, string name)
    {
        if (ViewOf(id) is not { } view)
            return null;
        var refused = SendLid([new SetSavedViewCommand { CommandId = Guid.NewGuid(), GroupId = Guid.NewGuid(), View = view with { Name = name } }], "step.set-saved-view");
        if (refused is null)
            CameraLight.Choose(id, name);
        return refused;
    }

    private string? RemoveView(Guid id)
        => SendLid([new RemoveSavedViewCommand { CommandId = Guid.NewGuid(), GroupId = Guid.NewGuid(), SavedViewId = id }], "step.remove-saved-view");

    private SavedViewRecord? ViewOf(Guid id) => _views?.Views.FirstOrDefault(view => view.Id == id);

    // Row B7.8 (TASK-0697): the saved view that the person chose last, as the Document has it now. With no such view, the view and the light of now.
    private FileOutcome MakePicture(ProjectFiles projects, Func<SavedViewRecord, byte[]> picture)
    {
        var views = _host.Session.Query<SavedViewsInfo>(new GetSavedViewsQuery()).GetAwaiter().GetResult().Result?.Views ?? [];
        var view = views.FirstOrDefault(view => view.Id == CameraLight.Chosen) ?? InHand(Guid.Empty, WindowTexts.Say("making.picture.now"));
        return projects.ExportPicture(picture(view), view.Name);
    }

    private SavedViewRecord InHand(Guid id, string name)
    {
        // The project keeps the camera for the followed part at rest (ADR-0852 item 1).
        var (eye, target, light) = (AtRest(Camera.Eye()), AtRest(Camera.Target), CameraLight.Light);
        // A sight along the vertical takes the level up of the picture. Each other sight has the vertical of the world.
        var up = Camera.Axes().Up;
        var level = Math.Abs(up.Z) < 1e-3;
        return new SavedViewRecord(id, name, Point(level ? (target.X, target.Y, eye.Z) : eye), Point(target), level ? new DatumAxis(up.X, up.Y, 0) : new DatumAxis(0, 0, 1),
            Camera.NoPerspective ? null : Camera.Lens(Aspect), Camera.NoPerspective ? Camera.ShortSide(Aspect) : null,
            new DatumAxis(light.Toward.X, light.Toward.Y, light.Toward.Z), light.Force, light.Softness, FollowedLive);
    }

    private (double X, double Y) FreeMiddle()
    {
        var free = _ui.FreePart();
        return ((free.X0 + free.X1) / 2.0, (free.Y0 + free.Y1) / 2.0);
    }

    private static DatumPoint Point((double X, double Y, double Z) at) => new(at.X, at.Y, at.Z);

    private void Place(SavedViewRecord view)
    {
        ViewPicture.Place(Camera, view, Aspect, FreeMiddle());
        _followed = view.FollowsBodyId is not { } body ? null : _followed is { } same && same.Body == body ? same with { Told = false } : new(_host.Session, body, default(Vector3), false);
        WithFollowed();
        CameraLight.Light = ViewPicture.LightOf(view);
        CameraLight.Choose(view.Id, view.Name);
    }
}
