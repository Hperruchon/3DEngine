using System.Numerics;
using Client.Core.Models;
using Client.Vulkan;

namespace Client.App;

// The light of the scene (ADR-0838, row B7.12): one sun and the light of the sky. These values are the one place that a later
// tool changes. Toward is the direction to the sun in the world, with z up. Force is the darkness of its shadow, 0 to 1.
// Softness is the tangent of the half angle of the sun: the width of the soft edge for each millimetre between the part and its
// shadow. The sun of Work is high on the right of the first view: a shadow falls beside its part, and each face that the
// first view shows keeps its colour.
internal sealed record SunLight(Vector3 Toward, float Force, float Softness)
{
    public static readonly SunLight Work = new(new Vector3(0.17f, 0.68f, 0.71f), 0.8f, 0.09f);

    // ADR-0317 item 5: two more ready lights. Photo is a low side light with a clear shadow; Against comes from behind the part.
    public static readonly SunLight Photo = new(new Vector3(-0.62f, -0.45f, 0.64f), 0.9f, 0.04f);
    public static readonly SunLight Against = new(new Vector3(0.35f, 0.85f, 0.4f), 1f, 0.06f);

    // The values of one frame, and the square of the floor in the space of the view. The box holds each part that draws, in the
    // world. The floor lies on its lowest height. share is the part of the force that shows now, 0 while the shadow waits.
    public (SunValues Values, Vector3 Centre, Vector3 Right, Vector3 Up) Fit(
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, Camera camera, float share)
    {
        var (eye, view) = (camera.Eye(), camera.View());
        Vector3 InView(double x, double y, double z) => Vector3.Transform(new Vector3((float)(x - eye.X), (float)(y - eye.Y), (float)(z - eye.Z)), view);
        var toward = Vector3.Normalize(Toward);
        var sun = Vector3.TransformNormal(toward, view);
        var (right, up) = (Vector3.TransformNormal(Vector3.UnitX, view), Vector3.TransformNormal(Vector3.UnitZ, view));
        // A sun straight above has no side of its own, so the right of the world gives it.
        var side = Vector3.Normalize(MathF.Abs(toward.Z) > 0.9999f ? right : Vector3.Cross(up, sun));
        var top = Vector3.Cross(sun, side);

        // The box as the sun sees it, with the place on the floor where the shadow of each corner falls.
        var (low, high) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        for (var corner = 0; corner < 8; corner++)
        {
            var z = (corner & 4) == 0 ? box.Min.Z : box.Max.Z;
            var at = InView((corner & 1) == 0 ? box.Min.X : box.Max.X, (corner & 2) == 0 ? box.Min.Y : box.Max.Y, z);
            var seen = new Vector3(Vector3.Dot(at, side), Vector3.Dot(at, top), Vector3.Dot(at, sun));
            high = Vector3.Max(high, seen);
            low = Vector3.Min(low, seen with { Z = seen.Z - ((float)(z - box.Min.Z) / toward.Z) });
        }

        // Two texels and a small depth around it, so an edge of a part is inside the picture of the sun.
        var size = Vector3.Max(high - low, new Vector3(1e-3f)) * new Vector3(1 + (4f / SunShadow.Side), 1 + (4f / SunShadow.Side), 1.02f);
        var middle = (low + high) / 2;
        var toSun = new Matrix4x4(
            side.X * 2 / size.X, top.X * 2 / size.Y, sun.X / size.Z, 0,
            side.Y * 2 / size.X, top.Y * 2 / size.Y, sun.Y / size.Z, 0,
            side.Z * 2 / size.X, top.Z * 2 / size.Y, sun.Z / size.Z, 0,
            -middle.X * 2 / size.X, -middle.Y * 2 / size.Y, 0.5f - (middle.Z / size.Z), 1);

        var centre = InView((box.Min.X + box.Max.X) / 2, (box.Min.Y + box.Max.Y) / 2, box.Min.Z);
        var (wide, deep, tall) = ((float)(box.Max.X - box.Min.X), (float)(box.Max.Y - box.Min.Y), (float)(box.Max.Z - box.Min.Z));
        var radius = (1.4f * MathF.Sqrt((wide * wide) + (deep * deep))) + (1.5f * tall);
        var values = new SunValues(toSun, new Vector4(sun, Force * share), new Vector4(up, Softness), new Vector4(size, 1f / SunShadow.Side), new Vector4(centre, radius),
            new Vector4(Ui.Theme.GroundVector(Ui.Theme.FloorLit), 1), new Vector4(Ui.Theme.GroundVector(Ui.Theme.FloorShade), 1));
        return (values, centre, right * radius, Vector3.Cross(up, right) * radius);
    }
}

// When the shadow shows (ADR-0838). A frame with the shadow over 16 ms makes the shadow wait while the view or a part moves, and
// it comes back softly after the stop. Three frames over 100 ms one after the other end it: a card without the force for it keeps
// the working light. A card that cannot measure its time counts as slow.
internal sealed class ShadowPace(Func<long> milliseconds)
{
    internal const double LimitMs = 16, EndMs = 100;
    internal const int QuietMs = 250, FadeMs = 200;

    private double? _frame;
    private long _moved = long.MinValue / 2;
    private int _state;
    private int _over;

    // The part of the shadow that shows in this frame, 0 to 1. state is a number that changes when a matrix of the frame changes.
    // frame is the last measured time of a frame with the shadow, or null. canMeasure is false for a card without a clock.
    public float Share(int state, double? frame, bool canMeasure)
    {
        var now = milliseconds();
        if (state != _state)
            (_state, _moved) = (state, now);
        if (frame is { } known)
            (_frame, _over) = (known, _over >= 3 || known > EndMs ? _over + 1 : 0);
        if (_over >= 3)
            return 0;
        if (canMeasure && _frame is null or <= LimitMs)
            return 1;
        return Math.Clamp((now - _moved - QuietMs) / (float)FadeMs, 0, 1);
    }
}
