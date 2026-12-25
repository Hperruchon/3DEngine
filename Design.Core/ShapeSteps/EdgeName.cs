using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 item 2 (row B3.1, TASK-0662): the name of an edge is its two faces, in the order of GetFaces, so the two orders of the text
// give one name. Each step that changes edges reads its list here.
internal sealed record EdgeName(FaceTag First, FaceTag Second)
{
    // The item of the face that a step puts in the place of the edge. It comes from the two names only, so the face keeps its name when
    // the list of the step changes.
    public Guid Item => GeometryKeys.Named(ToString());

    public override string ToString() => $"face:{First},face:{Second}";

    // The edges of the text, in their order, or the reason of the refusal.
    public static (IReadOnlyList<EdgeName> Edges, string? Fault) Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var edges = new List<EdgeName>();
        foreach (var raw in text.Split('|'))
        {
            var faces = raw.Split(',');
            if (faces.Length != 2 || Face(faces[0].Trim()) is not { } a || Face(faces[1].Trim()) is not { } b || a == b)
                return ([], $"'{raw.Trim()}' is not the name of an edge: two faces 'face:<featureId>:<element>' or 'face:<featureId>:<element>:<itemId>' with a comma between them.");
            var edge = GetFacesQueryHandler.Compare(a, b) < 0 ? new EdgeName(a, b) : new EdgeName(b, a);
            if (edges.Contains(edge))
                return ([], $"The edge '{raw.Trim()}' is in the list two times.");
            edges.Add(edge);
        }

        return (edges, null);
    }

    private static FaceTag? Face(string name)
    {
        var parts = name.Split(':');
        if (parts.Length is not (3 or 4) || parts[0] != "face" || !Guid.TryParse(parts[1], out var feature) || parts[2].Length == 0)
            return null;
        if (parts.Length == 3)
            return new FaceTag(feature, parts[2]);
        return Guid.TryParse(parts[3], out var item) ? new FaceTag(feature, parts[2], item) : null;
    }
}
