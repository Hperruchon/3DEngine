using System.Numerics;

namespace Client.Core.Models;

/// <summary>
/// ADR-0137 (phase R21a, TASK-0369): a flat view of the camera, along an axis of the world, with no perspective. Front looks
/// from the side of negative y with z up (the yaw of 0), Right from positive x, Back from positive y, Left from negative x,
/// Top from above and Bottom from below.
/// </summary>
public enum FlatView
{
    Front,
    Right,
    Back,
    Left,
    Top,
    Bottom,
}

/// <summary>
/// The orbit camera of a host that draws (ADR-0023 item 2). It is render state: a
/// person moves it, it never enters the Document, and two hosts may hold different
/// cameras (ADR-0007, ADR-0009 §3).
/// </summary>
/// <remarks>
/// The camera looks at <see cref="Target"/> from <see cref="Distance"/>, turned by a
/// yaw about the up axis and a pitch above the plane under it: the y axis and the plane of x and z, or with
/// <see cref="ZUp"/> the z axis and the plane of x and y (V151, TASK-0311). The renderer works
/// relative to the eye: the eye is at the origin of each matrix, and each position is
/// first moved by minus the eye in double precision, then narrowed to float.
/// </remarks>
public sealed class Camera : Entity
{
    public const double MinimumPitchDegrees = -89.0;
    public const double MaximumPitchDegrees = 89.0;

    // Each parameter is checked when it is set (finding V11 of the codebase review of
    // 2026-10-13, TASK-0074). Until then a near plane of 0 gave depth 0 to each point,
    // so nothing was drawn, with no message. The far plane must also be beyond the near
    // plane; Projection checks that pair, because a caller can set the two in each order.
    private float _fieldOfViewDegrees = 60.0f;
    private float _nearPlane = 0.1f;
    private float _farPlane = DefaultFarPlane;
    private double _distance = 10.0;
    private float _frameFill = 1.0f;

    /// <summary>The vertical field of view, greater than 0 and less than 180 degrees.</summary>
    public float FieldOfViewDegrees
    {
        get => _fieldOfViewDegrees;
        set => _fieldOfViewDegrees = float.IsFinite(value) && value > 0 && value < 180
            ? value
            : throw new ArgumentOutOfRangeException(nameof(FieldOfViewDegrees), value, "A field of view is greater than 0 and less than 180 degrees.");
    }

    /// <summary>
    /// The part of the smaller half angle of the field of view that a framed sphere fills, greater than 0 and at most 1.
    /// ADR-0094 (the redesign, slice k, TASK-0305): the camera of the session frames a part at 0.45, as the render of the
    /// designer brief draws it; 1 is the frame of ADR-0025 item 6, the sphere at the edge of the picture.
    /// </summary>
    public float FrameFill
    {
        get => _frameFill;
        set => _frameFill = float.IsFinite(value) && value > 0 && value <= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(FrameFill), value, "A frame fill is greater than 0 and at most 1.");
    }

    /// <summary>
    /// True when the z axis is up. ADR-0096 (the redesign, slice m, TASK-0307): the camera of the session has z up, as the
    /// render of the designer brief draws a part, so a sketch on the plane of x and y lies flat. The yaw then turns about
    /// the z axis, a yaw of 0 puts the eye on the negative y side of the target, and the pitch is above the plane of x and
    /// y. False keeps y up. The orbit, the pan and the view use the frame of y up and turn it by a quarter turn about x.
    /// </summary>
    public bool ZUp { get; set; }

    /// <summary>A direction of the frame of y up, in the world: the quarter turn about x when z is up.</summary>
    public (double X, double Y, double Z) ToWorld((double X, double Y, double Z) d)
        => ZUp ? (d.X, -d.Z, d.Y) : d;

    /// <summary>A direction of the world, in the frame of y up: the inverse of <see cref="ToWorld"/>.</summary>
    public (double X, double Y, double Z) FromWorld((double X, double Y, double Z) d)
        => ZUp ? (d.X, d.Z, -d.Y) : d;

    /// <summary>The distance of the near plane, finite and greater than 0.</summary>
    public float NearPlane
    {
        get => _nearPlane;
        set => _nearPlane = float.IsFinite(value) && value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(NearPlane), value, "A near plane is finite and greater than 0.");
    }

    /// <summary>The far plane of a new camera.</summary>
    public const float DefaultFarPlane = 1000.0f;

    /// <summary>
    /// Register entry R-0051 (TASK-0179): the far plane that holds a box of the scene. The
    /// far plane of 1000 cut a model in millimetres larger than about 1000 mm, because
    /// Frame and Zoom keep the distance at half the far plane. The far plane is a distance
    /// from the eye, so the radius of the box sets it. Sixteen times the radius keeps a
    /// framed box whole for an aspect down to 0.3: there Frame puts the eye at about 5.9
    /// times the radius, which is less than half the far plane, and the far side of the box
    /// at about 6.9 times the radius. The far plane is never less than the default.
    ///
    /// Finding V78 of the codebase review of 2026-11-05 (TASK-0181): the rule held each point
    /// only while the target was inside the box, so a hide of a body near the target put a
    /// visible body far from it beyond the far plane. The far plane now also holds two times
    /// the distance from the eye to the far side of the box, the distance from the eye to its
    /// centre plus its radius, wherever the target is. Zoom keeps the eye at half the far
    /// plane, so the person can still zoom out from a box.
    /// </summary>
    public float FarPlaneFor((double X, double Y, double Z) min, (double X, double Y, double Z) max)
    {
        var (dx, dy, dz) = (max.X - min.X, max.Y - min.Y, max.Z - min.Z);
        var radius = Math.Sqrt(dx * dx + dy * dy + dz * dz) / 2.0;
        var eye = Eye();
        var (cx, cy, cz) = ((min.X + max.X) / 2.0 - eye.X, (min.Y + max.Y) / 2.0 - eye.Y, (min.Z + max.Z) / 2.0 - eye.Z);
        var reach = Math.Sqrt(cx * cx + cy * cy + cz * cz) + radius;
        // Finding V189 of the codebase review of 2026-11-14 (d) (TASK-0374): the depth of a flat view is linear, and the edge
        // lines pull by 0.002 of the distance to the far plane, so a flat view has its far plane just behind the box. Until
        // TASK-0374 the far plane of at least 1000 gave a pull of about 2 mm on a part of 20 mm.
        if (NoPerspective)
        {
            var behind = Math.Max(reach * 1.05, NearPlane * 4.0);
            return double.IsFinite(behind) && behind < float.MaxValue ? (float)behind : float.MaxValue;
        }

        // A long lens stands further away for the same picture, in the ratio of the tangents (ADR-0317 item 4).
        var longer = Math.Max(1.0, Math.Tan(Math.PI / 6.0) / Math.Tan(FieldOfViewDegrees * Math.PI / 360.0));
        var far = Math.Max(DefaultFarPlane, Math.Max(16.0 * radius * longer, Math.Max(2.0 * reach, 2.0 * Distance)));
        return double.IsFinite(far) && far < float.MaxValue ? (float)far : float.MaxValue;
    }

    /// <summary>The distance of the far plane, finite and greater than 0.</summary>
    public float FarPlane
    {
        get => _farPlane;
        set => _farPlane = float.IsFinite(value) && value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(FarPlane), value, "A far plane is finite and greater than 0.");
    }

    /// <summary>The point that the camera looks at, in the space of the scene, with finite coordinates.</summary>
    // Finding V38 of the second codebase review of 2026-10-28 (TASK-0099): a target of NaN gave
    // a view of NaN. The setter refuses it, as the setter of the distance does.
    public (double X, double Y, double Z) Target
    {
        get => _target;
        set => _target = double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Target), value, "A target has finite coordinates.");
    }

    private (double X, double Y, double Z) _target;

    /// <summary>The distance from the eye to the target, finite and greater than 0.</summary>
    /// <remarks>
    /// Finding V22 of the codebase review of 2026-10-17 (TASK-0079): a distance of 0 put
    /// the eye on the target, and the view had no direction and gave NaN.
    /// </remarks>
    public double Distance
    {
        get => _distance;
        set => _distance = double.IsFinite(value) && value > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Distance), value, "A distance is finite and greater than 0.");
    }

    /// <summary>
    /// The turn about the up axis. With y up, 0 puts the eye on the positive z side of the target; with <see cref="ZUp"/>, on
    /// the negative y side (V151, TASK-0311).
    /// </summary>
    // V38: a yaw of NaN or of an infinity gave a view of NaN. The setter gives 0 for a value that
    // is not finite, as the setter of the pitch does for NaN.
    public double YawDegrees
    {
        get => _yawDegrees;
        set => _yawDegrees = double.IsFinite(value) ? value : 0.0;
    }

    private double _yawDegrees;

    /// <summary>
    /// The angle of the eye above the plane through the target under the up axis: the plane of x and z, or with
    /// <see cref="ZUp"/> the plane of x and y (V151, TASK-0311).
    /// </summary>
    // Finding V30 of the codebase review of 2026-10-28 (TASK-0090): a pitch of 90 degrees put
    // the forward vector on the up vector, and the view was NaN. The setter clamps to the
    // range of Orbit.
    public double PitchDegrees
    {
        get => _pitchDegrees;
        set => _pitchDegrees = double.IsNaN(value) ? 0.0 : Math.Clamp(value, MinimumPitchDegrees, MaximumPitchDegrees);
    }

    private double _pitchDegrees;

    /// <summary>
    /// ADR-0137 item 1 (phase R21a, TASK-0369): the flat view of the camera, or null for the view with perspective. A flat
    /// view has its exact axes, a pitch of 90 or -90 degrees for Top and Bottom, and a projection with no perspective, at
    /// the scale that the perspective gives at the target, so the part keeps its size on the screen.
    /// </summary>
    public FlatView? Flat => _flat;

    private FlatView? _flat;

    // The yaw and the pitch of the view with perspective before the first flat view, which the return to it gives back.
    private (double Yaw, double Pitch)? _perspective;

    /// <summary>ADR-0137 item 1: shows the flat view. The target and the distance do not change.</summary>
    public void ShowFlat(FlatView view)
    {
        _perspective ??= (YawDegrees, PitchDegrees);
        if (!NoPerspective)
            _flatScale = Distance;
        _flat = view;
        YawDegrees = view switch { FlatView.Right => 90.0, FlatView.Back => 180.0, FlatView.Left => 270.0, _ => 0.0 };
        PitchDegrees = view switch { FlatView.Top => MaximumPitchDegrees, FlatView.Bottom => MinimumPitchDegrees, _ => 0.0 };
    }

    /// <summary>ADR-0137 item 2: the return to the view with perspective, with the yaw and the pitch before the flat views.</summary>
    public void ShowPerspective()
    {
        if (_perspective is { } before)
            (YawDegrees, PitchDegrees) = before;
        LeaveFlat();
    }

    /// <summary>
    /// Finding V185 of the codebase review of 2026-11-14 (d) (TASK-0373): leaves a flat view, with the yaw and the pitch of
    /// that view, as an orbit does. A writer of the yaw and the pitch, as the view of a sketch, calls it first.
    /// </summary>
    public void LeaveFlat() => (_flat, _perspective, _free) = (null, null, false);

    /// <summary>
    /// ADR-0317 item 4: true when the picture has no perspective, in a flat view or from each other direction. An orbit leaves
    /// the flat view and keeps the picture without perspective that the person asked for.
    /// </summary>
    public bool NoPerspective => _flat is not null || _free;

    private bool _free;

    /// <summary>ADR-0317 item 4: half the short side of the picture on the film of a lens, in millimetres. A lens of 50 mm is the usual 50 mm.</summary>
    public const double HalfFilm = 12.0;

    /// <summary>The lens of the field of view for a picture of this aspect, in millimetres. The short side of the picture sets it.</summary>
    public double Lens(float aspect) => HalfFilm / (Math.Tan(FieldOfViewDegrees * Math.PI / 360.0) * Math.Min(1.0, aspect));

    /// <summary>The size in the scene of the short side of the picture, at the target.</summary>
    public double ShortSide(float aspect) => 2.0 * HalfHeight * Math.Min(1.0, aspect);

    /// <summary>ADR-0317 item 4: a lens, or null for no perspective. The part keeps its size at the target.</summary>
    public void SetLens(double? lens, float aspect)
    {
        if (lens is not { } length)
        {
            if (!NoPerspective)
                _flatScale = Distance;
            _free = true;
            return;
        }

        var half = HalfHeight;
        LeaveFlat();
        FieldOfViewDegrees = FieldOf(length, aspect);
        Distance = Math.Max(NearPlane * 2.0, half / Math.Tan(FieldOfViewDegrees * Math.PI / 360.0));
    }

    private static float FieldOf(double lens, float aspect) => (float)(Math.Atan(HalfFilm / (lens * Math.Min(1.0, aspect))) * 360.0 / Math.PI);

    /// <summary>
    /// ADR-0317 item 4: puts the camera at a saved view: the eye, the target, the up of the picture, and a lens, or the size of
    /// the short side for no perspective. The target shows at the shift, the centre of the free part of the picture.
    /// </summary>
    public void Place((double X, double Y, double Z) eye, (double X, double Y, double Z) target, (double X, double Y, double Z) up, double? lens, double shortSide,
        float aspect, (double X, double Y) shift)
    {
        var way = FromWorld((eye.X - target.X, eye.Y - target.Y, eye.Z - target.Z));
        var top = FromWorld(up);
        var length = Math.Sqrt((way.X * way.X) + (way.Y * way.Y) + (way.Z * way.Z));
        LeaveFlat();
        (Target, Distance, Shift) = (target, length, shift);
        // A sight along the vertical has no yaw of its own: the up of the picture gives it, away from the eye from above.
        var upright = Math.Sqrt((way.X * way.X) + (way.Z * way.Z)) <= 1e-3 * length;
        var side = Math.Sign(way.Y);
        YawDegrees = (upright ? Math.Atan2(-side * top.X, -side * top.Z) : Math.Atan2(way.X, way.Z)) * 180.0 / Math.PI;
        // The exact pitch, past the 89 degrees of an orbit.
        _pitchDegrees = upright ? side * 90.0 : Math.Asin(Math.Clamp(way.Y / length, -1.0, 1.0)) * 180.0 / Math.PI;
        if (lens is { } millimetres)
        {
            FieldOfViewDegrees = FieldOf(millimetres, aspect);
            return;
        }

        if (Named() is { } view)
            ShowFlat(view);
        else
            _free = true;
        _flatScale = shortSide / (2.0 * Math.Min(1.0, aspect) * Math.Tan(FieldOfViewDegrees * Math.PI / 360.0));
    }

    // The flat view with this direction, or null.
    private FlatView? Named()
    {
        bool Yaw(double degrees) => Math.Abs(Math.IEEERemainder(YawDegrees - degrees, 360.0)) < 1e-6;
        if (Math.Abs(PitchDegrees) == 90.0)
            return !Yaw(0) ? null : PitchDegrees > 0 ? FlatView.Top : FlatView.Bottom;
        return Math.Abs(PitchDegrees) >= 1e-6 ? null : Yaw(0) ? FlatView.Front : Yaw(90) ? FlatView.Right : Yaw(180) ? FlatView.Back : Yaw(270) ? FlatView.Left : null;
    }

    // The exact pitch of the view: 90 or -90 degrees for Top and Bottom, else the pitch.
    private double ViewPitchDegrees => _flat switch { FlatView.Top => 90.0, FlatView.Bottom => -90.0, _ => PitchDegrees };

    /// <summary>
    /// ADR-0137 item 3: the right, the up and the forward direction of the screen in the world, from the yaw and the pitch
    /// of the view. The view, the ray of a pick, the overlay of a sketch and the gizmo take their axes from here; at a pitch
    /// of 90 degrees the up of the screen is the direction away from the eye of the front view.
    /// </summary>
    public ((double X, double Y, double Z) Right, (double X, double Y, double Z) Up, (double X, double Y, double Z) Forward) Axes()
    {
        var yaw = YawDegrees * Math.PI / 180.0;
        var pitch = ViewPitchDegrees * Math.PI / 180.0;
        var forward = ToWorld((-Math.Cos(pitch) * Math.Sin(yaw), -Math.Sin(pitch), -Math.Cos(pitch) * Math.Cos(yaw)));
        var right = ToWorld((Math.Cos(yaw), 0.0, -Math.Sin(yaw)));
        var up = ToWorld((-Math.Sin(pitch) * Math.Sin(yaw), Math.Cos(pitch), -Math.Sin(pitch) * Math.Cos(yaw)));
        return (right, up, forward);
    }

    /// <summary>
    /// ADR-0137 item 3: the size in the world of one unit of the screen at the target, the tangent of the half field of view
    /// times the distance. A flat view projects each point at this scale, whatever its depth.
    /// </summary>
    public double HalfHeight => ScaleDistance * Math.Tan(FieldOfViewDegrees * Math.PI / 360.0);

    /// <summary>
    /// Finding V188 of the codebase review of 2026-11-14 (d) (TASK-0374): the distance whose field of view gives the scale of the
    /// picture: the distance with perspective, and in a flat view a scale of its own, which a zoom changes while the eye stays
    /// where Frame put it. Until TASK-0374 a zoom of ten times in a flat view put the eye inside the part.
    /// </summary>
    public double ScaleDistance => NoPerspective ? _flatScale : Distance;

    private double _flatScale = 10.0;

    /// <summary>
    /// Turns the camera about its target. The pitch stays between -89 and 89 degrees. ADR-0137 item 2: an orbit leaves a
    /// flat view and turns from its direction.
    /// </summary>
    public void Orbit(double yawDegrees, double pitchDegrees)
    {
        (_flat, _perspective) = (null, null);
        YawDegrees = (YawDegrees + yawDegrees) % 360.0;
        PitchDegrees = Math.Clamp(PitchDegrees + pitchDegrees, MinimumPitchDegrees, MaximumPitchDegrees);
    }

    /// <summary>Multiplies the distance by the factor, and keeps the eye between the near plane and the far plane.</summary>
    public void Zoom(double factor)
    {
        if (!(double.IsFinite(factor) && factor > 0))
            throw new ArgumentOutOfRangeException(nameof(factor), factor, "A zoom factor is finite and positive.");

        // Finding V188: in a flat view a zoom changes the scale only.
        if (NoPerspective)
        {
            _flatScale = Math.Max(_flatScale * factor, NearPlane * 0.01);
            return;
        }

        Distance = ClampDistance(Distance * factor);
    }

    /// <summary>
    /// Moves the target, and the eye with it, in the plane of the view (ADR-0026, TASK-0082):
    /// a pointer that moves by these pixels of a picture of this height moves the scene with
    /// it, at the depth of the target. The yaw, the pitch and the distance do not change.
    /// </summary>
    public void Pan(double dxPixels, double dyPixels, double pictureHeight)
    {
        if (!(pictureHeight > 0))
            throw new ArgumentOutOfRangeException(nameof(pictureHeight), "A picture height is positive.");

        // The size of one pixel at the depth of the target.
        var scale = 2.0 * HalfHeight / pictureHeight;

        // The right and up directions of the view, from the eye toward the target (ADR-0137 item 3: from Axes, so a flat
        // view from the top pans along its exact axes).
        var (right, up, _) = Axes();

        // A drag to the right moves the scene to the right, so the target moves to the left;
        // a drag down (y down on the screen) moves the target up.
        var (mx, my) = (-dxPixels * scale, dyPixels * scale);
        Target = (
            Target.X + right.X * mx + up.X * my,
            Target.Y + right.Y * mx + up.Y * my,
            Target.Z + right.Z * mx + up.Z * my);
    }

    /// <summary>
    /// Frames a box (ADR-0025 item 6): the target goes to the centre of the box, and the
    /// distance puts the sphere around the box inside the smaller half angle of the field
    /// of view, for the aspect of the picture, or the part FrameFill of it (ADR-0094). The yaw and the pitch do not change.
    /// </summary>
    /// <returns>
    /// False when the sphere around the box is not between the near plane and the far
    /// plane at that distance, so that a part of the box is not drawn. The caller reports
    /// it (finding V22 of the codebase review of 2026-10-17, TASK-0079). Until TASK-0079 a
    /// box of 3,000 units gave a distance clamped to 500, with the eye inside the body, and
    /// nothing said so.
    /// </returns>
    public bool Frame((double X, double Y, double Z) min, (double X, double Y, double Z) max, float aspect)
        => Frame(min, max, aspect, (-1.0, -1.0, 1.0, 1.0));

    /// <summary>
    /// ADR-0140 item 1 (phase R21c, TASK-0372): the centre of the picture in normalized coordinates, from -1 to 1 with y up.
    /// The projection, the ray of a pick, the overlay and the gizmo move the picture by it, so the target shows there. Frame
    /// sets it, and a card that takes a part of the picture; it is 0 for a frame of the whole picture.
    /// </summary>
    public (double X, double Y) Shift { get; set; }

    /// <summary>
    /// ADR-0140 item 1: frames a box in a part of the picture, a rectangle in normalized coordinates (left, bottom, right,
    /// top), as Frame does in the whole picture: the target shows at the centre of the part, and the sphere around the box
    /// fills FrameFill of the smaller half of the part.
    /// </summary>
    public bool Frame((double X, double Y, double Z) min, (double X, double Y, double Z) max, float aspect, (double X0, double Y0, double X1, double Y1) part)
    {
        // NaN passed the old check "aspect <= 0" and gave a distance of NaN (V22).
        if (!(float.IsFinite(aspect) && aspect > 0))
            throw new ArgumentOutOfRangeException(nameof(aspect), aspect, "An aspect is finite and positive.");
        if (!(part.X0 >= -1 && part.X1 <= 1 && part.Y0 >= -1 && part.Y1 <= 1 && part.X1 > part.X0 && part.Y1 > part.Y0))
            throw new ArgumentOutOfRangeException(nameof(part), part, "A part of the picture is a rectangle inside it.");

        Target = ((min.X + max.X) / 2.0, (min.Y + max.Y) / 2.0, (min.Z + max.Z) / 2.0);
        Shift = ((part.X0 + part.X1) / 2.0, (part.Y0 + part.Y1) / 2.0);

        var (dx, dy, dz) = (max.X - min.X, max.Y - min.Y, max.Z - min.Z);
        var radius = Math.Sqrt(dx * dx + dy * dy + dz * dz) / 2.0;
        var tangent = Math.Tan(FieldOfViewDegrees * Math.PI / 360.0);
        // The tangent of the smaller half angle of the part: its half height and its half width, in units of the half picture.
        var half = Math.Min(tangent * (part.Y1 - part.Y0) / 2.0, tangent * aspect * (part.X1 - part.X0) / 2.0);
        // ADR-0094: the sphere fills FrameFill of the half picture: its tangent is that part of the tangent of the half angle.
        var filled = Math.Atan(half * FrameFill);

        Distance = ClampDistance(radius / Math.Sin(filled));
        // ADR-0166 item 4 (phase R30a, TASK-0406): in a flat view the box as the view shows it fills the part. Until TASK-0406 a
        // flat view took the sphere of the perspective, so a plate of 60 x 40 x 10 filled about a quarter of the part.
        _flatScale = NoPerspective && FlatScale(min, max, aspect, part, tangent) is { } flat ? flat : Distance;
        return Distance - radius >= NearPlane && Distance + radius <= FarPlane;
    }

    /// <summary>
    /// ADR-0166 item 4 (phase R30a, TASK-0406): the part of a part of the picture that a box in a flat view fills, on its tighter
    /// side: its width along the right of the view or its height along the up.
    /// </summary>
    public const double FlatFill = 0.9;

    // ADR-0166 item 4: the scale of a flat view that puts the box, along the right and the up of the view, inside FlatFill of the
    // part. Null for a box of no size on the screen.
    private double? FlatScale((double X, double Y, double Z) min, (double X, double Y, double Z) max, float aspect, (double X0, double Y0, double X1, double Y1) part, double tangent)
    {
        var (right, up, _) = Axes();
        double Extent((double X, double Y, double Z) axis)
        {
            var (low, high) = (double.PositiveInfinity, double.NegativeInfinity);
            foreach (var x in new[] { min.X, max.X })
            {
                foreach (var y in new[] { min.Y, max.Y })
                {
                    foreach (var z in new[] { min.Z, max.Z })
                    {
                        var along = (x * axis.X) + (y * axis.Y) + (z * axis.Z);
                        (low, high) = (Math.Min(low, along), Math.Max(high, along));
                    }
                }
            }

            return high - low;
        }

        var half = Math.Max(Extent(right) / (FlatFill * aspect * (part.X1 - part.X0)), Extent(up) / (FlatFill * (part.Y1 - part.Y0)));
        return half > 0 && double.IsFinite(half) ? Math.Max(half / tangent, NearPlane * 0.01) : null;
    }

    // Keeps the eye between two times the near plane and half the far plane. When the
    // two planes are close, the lower limit wins; until TASK-0074 Math.Clamp threw
    // there, and the throw in the event loop ended the desktop (V11).
    private double ClampDistance(double distance)
        => NoPerspective ? Math.Max(NearPlane * 2.0, distance) : Math.Max(NearPlane * 2.0, Math.Min(distance, FarPlane / 2.0));

    /// <summary>The position of the eye, in double precision.</summary>
    public (double X, double Y, double Z) Eye()
    {
        var forward = Axes().Forward;
        return (Target.X - Distance * forward.X, Target.Y - Distance * forward.Y, Target.Z - Distance * forward.Z);
    }

    /// <summary>
    /// The view matrix with the eye at the origin: it turns the space so that the camera
    /// looks along negative z, with y up. The matrices of System.Numerics act on row
    /// vectors, so a shader that reads one as a column-major matrix gets the transpose,
    /// which acts on column vectors.
    /// </summary>
    public Matrix4x4 View()
    {
        // ADR-0137 item 3: the up of the screen from Axes, so a flat view from the top has a view.
        var (_, up, forward) = Axes();
        return Matrix4x4.CreateLookAt(Vector3.Zero, new Vector3((float)forward.X, (float)forward.Y, (float)forward.Z), new Vector3((float)up.X, (float)up.Y, (float)up.Z));
    }

    /// <summary>
    /// The reversed perspective projection (ADR-0023 item 1): a point on the near plane
    /// gets depth 1, and a point on the far plane gets depth 0.
    /// </summary>
    public Matrix4x4 Projection(float aspect)
    {
        if (!float.IsFinite(aspect) || aspect <= 0)
            throw new ArgumentOutOfRangeException(nameof(aspect), aspect, "An aspect is finite and greater than 0.");
        if (FarPlane <= NearPlane)
            throw new InvalidOperationException($"The far plane ({FarPlane}) must be beyond the near plane ({NearPlane}).");

        var yScale = 1.0f / MathF.Tan(FieldOfViewDegrees * MathF.PI / 360.0f);
        var near = NearPlane;
        var far = FarPlane;

        // ADR-0137 item 3: a flat view has no perspective. The half height of the picture at each depth is HalfHeight, and
        // the depth is reversed as in the perspective: 1 on the near plane and 0 on the far plane.
        if (NoPerspective)
        {
            var half = (float)HalfHeight;
            return new Matrix4x4(
                1f / (half * aspect), 0, 0, 0,
                0, 1f / half, 0, 0,
                0, 0, 1f / (far - near), 0,
                (float)Shift.X, (float)Shift.Y, far / (far - near), 1);
        }

        return new Matrix4x4(
            yScale / aspect, 0, 0, 0,
            0, yScale, 0, 0,
            // ADR-0140 item 1: the shift moves each point of the picture; w is minus z, so the third row carries it.
            -(float)Shift.X, -(float)Shift.Y, near / (far - near), -1,
            0, 0, near * far / (far - near), 0);
    }
}
