using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Commands;
using Engine.Core.Drawing;
using Engine.Core.Features;

namespace Engine.Core.Queries;

// ADR-0203 items 4 and 5 (phase R22d, TASK-0504). The query reads the Document and the owned kernel, so it needs no capability
// of the backend, and it changes nothing: the places are presentation until a PlaceSheetDimension records one.
public sealed class ProposeSheetDimensionsQueryHandler : IQueryHandler
{
    // Item 5: the first dimension line is Offset millimetres of paper from its edge, and each next one that would be nearer than
    // Spacing to an earlier proposal goes Spacing farther out (ISO 129-1: at least 10 mm from the outline, about 7 mm apart).
    public const double Offset = 10;
    public const double Spacing = 7;

    public string QueryName => "ProposeSheetDimensions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheetId"] = new("guid", Required: true),
            ["viewId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheetId"] = new("guid"),
            ["viewId"] = new("guid"),
            ["proposals"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new ProposeSheetDimensionsQuery
    {
        QueryId = input.QueryId,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        ViewId = (Guid)input.Parameters["viewId"]!,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var propose = (ProposeSheetDimensionsQuery)query;
        if (document.Sheets.FirstOrDefault(sheet => sheet.Id == propose.SheetId) is not { } sheet)
        {
            return Task.FromResult(QueryHandlerResult.Failure(
                new ErrorDetail(DiagnosticCodes.SheetNotFound, $"No live sheet with id '{propose.SheetId}' exists in the document.")));
        }

        if (sheet.Views.FirstOrDefault(view => view.Id == propose.ViewId) is not { } view || SheetLayout.Frame(view.Direction) is not { } frame)
        {
            return Task.FromResult(QueryHandlerResult.Failure(
                new ErrorDetail(DiagnosticCodes.SheetViewNotFound, $"The sheet '{sheet.Id}' has no view with id '{propose.ViewId}'.")));
        }

        var centre = SheetLayout.Place(document, sheet, view).Centre;
        var features = FeatureList.Of(document);
        var measured = new DimensionLines(document, features);
        var shown = sheet.Dimensions.Select(dimension => dimension.Source).ToHashSet();

        // Item 4: the sources in the order of the sketches and of their constraints, then the extrudes in the order of the log.
        var sources = document.Sketches.SelectMany(sketch => sketch.Constraints)
            .Where(constraint => SheetSources.Label(constraint.Kind) is not null)
            .Select(constraint => (Source: constraint.Id, Kind: SheetSources.Constraint))
            .Concat(features.Steps.OfType<ExtrudeCommand>().Select(extrude => (Source: extrude.CommandId, Kind: SheetSources.Distance)));

        var proposals = new List<SheetDimensionProposal>();
        foreach (var (source, kind) in sources)
        {
            ct.ThrowIfCancellationRequested();
            if (shown.Contains(source) || SheetSources.Value(document, features, source, kind) is not { } value)
                continue;
            if (measured.Line(view, frame, centre, source, kind, value.Label, view.X, view.Y) is not { TrueLength: true } line)
                continue;
            var (x, y) = Place(line, value.Label, (view.X, view.Y), proposals);
            if (measured.Line(view, frame, centre, source, kind, value.Label, x, y) is { } placed)
                proposals.Add(new SheetDimensionProposal(source, kind, value.Label, value.Value, x, y, placed));
        }

        return Task.FromResult(QueryHandlerResult.Success(new SheetDimensionProposals(sheet.Id, view.Id, proposals)));
    }

    // Item 5: the proposed place of a line. A length goes Offset from the middle of its edge, across the edge, on the side away
    // from the centre of the view. A radius or a diameter goes Offset past its circle, on the line from the centre of the view
    // through the centre of the circle. A place nearer than Spacing to an earlier proposal goes Spacing farther out, until it is
    // free. The code uses + - * / and sqrt only.
    internal static (double X, double Y) Place(SheetDimensionLine line, string label, (double X, double Y) view, IReadOnlyList<SheetDimensionProposal> earlier)
    {
        double ox, oy, dx, dy, start;
        if (label is "radius" or "diameter")
        {
            (ox, oy) = label == "radius" ? (line.FromX, line.FromY) : ((line.FromX + line.ToX) / 2, (line.FromY + line.ToY) / 2);
            (dx, dy) = Unit(ox - view.X, oy - view.Y) ?? (Math.Sqrt(0.5), Math.Sqrt(0.5));
            start = Math.Sqrt(((line.ToX - ox) * (line.ToX - ox)) + ((line.ToY - oy) * (line.ToY - oy))) + Offset;
        }
        else
        {
            (ox, oy) = ((line.FromX + line.ToX) / 2, (line.FromY + line.ToY) / 2);
            var (ex, ey) = Unit(line.ToX - line.FromX, line.ToY - line.FromY) ?? (1.0, 0.0);
            (dx, dy) = (-ey, ex);
            if (((ox - view.X) * dx) + ((oy - view.Y) * dy) < 0)
                (dx, dy) = (-dx, -dy);
            start = Offset;
        }

        var distance = start;
        while (earlier.Any(other => ((other.X - (ox + (distance * dx))) * (other.X - (ox + (distance * dx)))) + ((other.Y - (oy + (distance * dy))) * (other.Y - (oy + (distance * dy)))) < Spacing * Spacing))
            distance += Spacing;
        return (ox + (distance * dx), oy + (distance * dy));
    }

    private static (double X, double Y)? Unit(double x, double y)
    {
        var length = Math.Sqrt((x * x) + (y * y));
        return length == 0 ? null : (x / length, y / length);
    }
}
