using System.Numerics;
using Client.App.Ui;

namespace Client.App;

// Row B7.14 (TASK-0698, ADR-0852): the camera goes with a part while its motion plays. Only the point that the camera looks at moves, so the hand turns and
// zooms as before. Shift is the way of the part that the camera has already made.
internal sealed partial class WindowDispatch
{
    private FollowedPart? _followed;

    // The part that the person had chosen when the tool opened.
    private Guid? _toFollow;

    // Shift null: the follow starts here, where the part is now. Told: the window said that the part left. Lost: the way of the part when it left, which the camera
    // still has.
    private sealed record FollowedPart(object Session, Guid Body, Vector3? Shift, bool Told, Vector3 Lost = default);

    private Guid? FollowedLive => _followed is { } part && LiveOf(part.Body) is not null ? part.Body : null;

    private void SetFollowed(Guid? body) => _followed = body is { } part ? new(_host.Session, part, null, false) : null;

    // Each writer of the point that the camera looks at gives it for the part at rest.
    private void WithFollowed()
    {
        _followed = _followed is { } part ? part with { Lost = default } : null;
        Move(_followed?.Shift ?? default);
    }

    private void Move(Vector3 way)
        => Camera.Target = (Camera.Target.X + way.X, Camera.Target.Y + way.Y, Camera.Target.Z + way.Z);

    private (double X, double Y, double Z) AtRest((double X, double Y, double Z) at)
        => _followed?.Shift is { } way ? (at.X - way.X, at.Y - way.Y, at.Z - way.Z) : at;

    private IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? Follow(IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? poses)
    {
        if (_followed is not { } part)
            return poses;
        if (!ReferenceEquals(part.Session, _host.Session))
            _followed = null;
        else if (LiveOf(part.Body) is not { } live)
        {
            // The part left: the camera stays where it is, and an undo that brings the part back continues the follow.
            if (part.Told)
                return poses;
            _followed = part with { Shift = default(Vector3), Told = true, Lost = part.Shift ?? default };
            _line.Text = WindowTexts.Say("camera-light.follow-gone");
        }
        else
        {
            var way = Way(live, poses) ?? part.Shift ?? default;
            Move(way - (part.Shift ?? way) - part.Lost);
            _followed = part with { Shift = way, Told = false, Lost = default };
        }

        return poses;
    }

    // The way of the middle of the part from its rest. Null for a hidden part that moves: the scene does not know its box.
    private Vector3? Way(Guid live, IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? poses)
    {
        if (poses is null || !poses.TryGetValue(live, out var at))
            return default(Vector3);
        if (_scene.RestBoxOf(live) is not { } box)
            return null;
        var middle = new Vector3((float)(box.Min.X + box.Max.X), (float)(box.Min.Y + box.Max.Y), (float)(box.Min.Z + box.Max.Z)) / 2f;
        return at.Turn.Of(middle) + at.Shift - middle;
    }

    // Only the space Animer has parts that move.
    private CameraAndLight.FollowLine? PartToFollow()
    {
        if (_ui.Pieces.SpaceBar.Current != Space.Animate)
            return null;
        var body = _followed?.Body ?? _toFollow;
        var live = body is { } id ? LiveOf(id) : null;
        // A part that left before the follow started is no part to follow.
        return new(_followed is null && live is null ? null : body, live is null ? null : _scene.LiveBodies.First(part => part.Id == live).Label, _followed is not null);
    }
}
