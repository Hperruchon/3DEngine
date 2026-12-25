using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0617 item 1 (row B6.6, TASK-1227): the plane of a mirror. Exactly one of the three is there: the name of a plane of the project, a datum, or a
// flat face of the body that the mirror copies.
public interface IMirrorPlane
{
    string? Plane { get; }

    Guid? DatumId { get; }

    Guid? FeatureId { get; }

    string? Element { get; }

    Guid? ItemId { get; }
}

internal static class MirrorPlane
{
    public const string Xy = "xy";
    public const string Xz = "xz";
    public const string Yz = "yz";

    // The plane in the frame of the shape of the body, or the reason of the refusal. The numbers are exact fractions.
    public static (PlaneR? Plane, string? Reason) Of(
        IMirrorPlane named, KernelWalk walk, BodyPlacement placement, Func<(KernelSolid? Solid, string? Reason)> solid, Func<IReadOnlyDictionary<FaceTag, SideCurve>> curves)
    {
        if (named.FeatureId is not { } feature)
        {
            var datum = named.DatumId ?? named.Plane switch { Xy => Datums.XY.Id, Xz => Datums.XZ.Id, _ => Datums.YZ.Id };
            if (KernelProjection.ExactFrame(walk, datum) is not { } frame)
                return (null, $"No datum has the id '{datum}'.");

            // The place of the body is p' = R p + t, so n . p' = d is (R^T n) . p = d - n . t.
            return (new PlaneR(Placements.Direction(Placements.Inverse(placement), frame.Normal),
                frame.Normal.Dot(frame.Origin) - frame.Normal.Dot(Placements.Offset(placement))), null);
        }

        var tag = new FaceTag(feature, named.Element!, named.ItemId);
        var (shape, reason) = solid();
        if (shape is null)
            return (null, reason);
        var face = shape.Polygons.Where(polygon => polygon.Tag == tag).ToList();
        if (face.Count == 0)
            return (null, $"The body has no face '{tag}'.");
        return curves().ContainsKey(tag) || face.Any(piece => piece.Plane != face[0].Plane)
            ? (null, $"The face '{tag}' is curved, and a mirror needs a flat face.")
            : (face[0].Plane, null);
    }

    // The fault of the words, or null: one plane, in one of the three forms.
    public static string? Fault(IMirrorPlane named)
    {
        var face = named.FeatureId is not null || named.Element is not null || named.ItemId is not null;
        if ((named.Plane is null ? 0 : 1) + (named.DatumId is null ? 0 : 1) + (face ? 1 : 0) != 1)
            return "Give one plane: 'plane', or 'datumId', or the face with 'featureId' and 'element'.";
        if (named.Plane is not (null or Xy or Xz or Yz))
            return $"The plane '{named.Plane}' is not '{Xy}', '{Xz}' or '{Yz}'.";
        return face && (named.FeatureId is null || named.Element is null) ? "A face needs its 'featureId' and its 'element'." : null;
    }
}
