using Design.Values;

namespace Design.Making;

// One flat piece of the surface of a part. Normal goes out of the part and has the length 1. Face is the number of the face of the design that the piece is a
// part of. A piece of a round face is not flat: its true surface can be higher than its points.
public sealed record SurfacePiece(IReadOnlyList<(double X, double Y, double Z)> Points, (double X, double Y, double Z) Normal, int Face, bool IsFlat);

// ADR-0816 item 3 (row B7.3, TASK-1644; docs/design/sheets/nervures-fabrication.md, section 7.5): the face of a part that lies on the plate of the printer.
// Face has the largest area on the plate, and Area counts each flat face there. Unknown is a round face that can come under this plate, or null.
public sealed record StartFace((double X, double Y, double Z) Down, int Face, double Area, double Hanging, int? Unknown)
{
    // The face when nobody chose one: the whole part is on one side of it, the least area hangs, the largest area is on the plate, and then the face that is
    // the most down in the drawing. Highest gives the greatest height of the true surface of a round piece in one
    // direction, for the height of the plate in this direction. Null when the part has no such face.
    public static StartFace? Of(IReadOnlyList<SurfacePiece> pieces, Func<int, (double X, double Y, double Z), double, double> highest)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        var points = pieces.SelectMany(piece => piece.Points).Distinct().ToList();
        var found = pieces.Where(piece => piece.IsFlat)
            .GroupBy(piece => (Math.Round(piece.Normal.X, 9), Math.Round(piece.Normal.Y, 9), Math.Round(piece.Normal.Z, 9)))
            .Select(group => (Down: group.First().Normal, Plate: group.Max(piece => piece.Points.Max(point => Dot(point, group.First().Normal)))))
            .Where(side => points.TrueForAll(point => Dot(point, side.Down) <= side.Plate + FitTable.OnLimit))
            .Select(side => On(pieces, side.Down, highest)).OfType<StartFace>().ToList();
        if (found.Count == 0)
            return null;

        var nothing = 1e-6 * pieces.Sum(piece => SurfaceInAir.Area(piece.Points));
        var least = found.Min(face => face.Hanging);
        found.RemoveAll(face => face.Hanging > least + nothing);
        var largest = found.Max(face => face.Area);
        found.RemoveAll(face => face.Area < largest - nothing);
        return found.OrderBy(face => Math.Round(face.Down.Z, 9)).ThenBy(face => Math.Round(face.Down.X, 9)).ThenBy(face => Math.Round(face.Down.Y, 9)).First();
    }

    // The face for a direction that is known, or null when no flat face lies on the plate.
    public static StartFace? On(IReadOnlyList<SurfacePiece> pieces, (double X, double Y, double Z) down, Func<int, (double X, double Y, double Z), double, double> highest)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(highest);
        var plate = pieces.Max(piece => piece.Points.Max(point => Dot(point, down)));
        var faces = pieces.Where(piece => piece.IsFlat && Dot(piece.Normal, down) > 0.999 && piece.Points.All(point => Dot(point, down) >= plate - FitTable.OnLimit))
            .GroupBy(piece => piece.Face, (face, parts) => (Face: face, Area: parts.Sum(piece => SurfaceInAir.Area(piece.Points)))).OrderByDescending(face => face.Area).ToList();
        if (faces.Sum(face => face.Area) is not (> 0 and var area))
            return null;
        int? unknown = Enumerable.Range(0, pieces.Count).Where(piece => !pieces[piece].IsFlat && highest(piece, down, plate) > plate + FitTable.OnLimit).Select(piece => (int?)pieces[piece].Face).FirstOrDefault();
        return new StartFace(down, faces[0].Face, area, pieces.Sum(piece => SurfaceInAir.Area(piece.Points, piece.Normal, down, plate, FitTable.OnLimit)), unknown);
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
