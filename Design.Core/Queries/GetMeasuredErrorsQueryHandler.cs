using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0827 (row B7.9, TASK-1660): MeasuredSizes has the calculation. This class reads the measures and writes the commands. No check waits for this answer.
public sealed class GetMeasuredErrorsQueryHandler : IQueryHandler
{
    // The drawn length of each slot and of each tongue of the piece, in mm.
    private const double PieceSize = MeasuredSizes.Piece;

    // The boxes of the piece, as x, y, width and depth in mm: two bars, four tongues along x, and three along y. Five slots are between the tongues.
    private static readonly (double X, double Y, double Width, double Depth)[] Boxes =
        [(-10, 0, 80, 10), (-10, 10, 10, 40), (0, -20, 10, 20), (20, -20, 10, 20), (40, -20, 10, 20), (60, -20, 10, 20), (-30, 0, 20, 10), (-30, 20, 20, 10), (-30, 40, 20, 10)];

    public string QueryName => "GetMeasuredErrors";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["processId"] = new("guid", Required: true),
        ["slots"] = new("string"),
        ["tongues"] = new("string"),
        ["size"] = new("number", Unit: UnitKinds.Length),
        ["calliper"] = new("number", Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["sides"] = new("array"), ["steps"] = new("array"), ["piece"] = new("array") };

    public Query Create(QueryInput input) => new GetMeasuredErrorsQuery
    {
        QueryId = input.QueryId,
        ProcessId = (Guid)input.Parameters["processId"]!,
        Slots = input.Parameters.GetValueOrDefault("slots") as string,
        Tongues = input.Parameters.GetValueOrDefault("tongues") as string,
        Size = input.Parameters.GetValueOrDefault("size") as double?,
        Calliper = input.Parameters.GetValueOrDefault("calliper") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Answer((GetMeasuredErrorsQuery)query, document));

    private static QueryHandlerResult Answer(GetMeasuredErrorsQuery asked, Document document)
    {
        if (DataSheetResults.Find(document, asked.ProcessId) is not { } sheet)
            return Refused(DiagnosticCodes.DataNotFound, $"The project has no data sheet with the id '{asked.ProcessId}'.");
        if (sheet.Family != DataSheetRecord.Process)
            return Refused(DiagnosticCodes.DataSheetInvalid, $"The data sheet '{sheet.Name}' has the family '{sheet.Family}', and the errors of a process need the family 'process'.");
        var (size, calliper) = (asked.Size ?? PieceSize, asked.Calliper ?? MeasuredSizes.Calliper);
        if (!IsLength(size) || size < PieceSize || !IsLength(calliper))
            return Refused(DiagnosticCodes.DataValueInvalid, "'size' is a length of 10 mm or more, and 'calliper' is a length above 0 mm.");

        var (sides, steps, piece) = (new List<MeasuredSide>(), new StepList(asked.QueryId), new StepList(GeometryKeys.Derive(asked.QueryId, asked.ProcessId)));
        foreach (var (feature, text, name) in new[] { (MadePart.Inside, asked.Slots, "slots"), (MadePart.Outside, asked.Tongues, "tongues") })
        {
            if (Lengths(text) is not { } lengths)
                return Refused(DiagnosticCodes.DataValueInvalid, $"'{name}' has at most {MeasuredSizes.Most} lengths above 0 mm, with a comma between two of them and a point in each number, such as '9.94, 9.96'.");
            var measured = new MeasuredSizes(size, lengths, calliper);
            sides.Add(new(feature, measured.Count, measured.More, measured.Limits?.Mean, measured.Limits?.Spread, measured.Limits?.Factor, measured.Limits?.Low, measured.Limits?.High));
            if (measured.Limits is not { } limits)
                continue;
            var source = string.Create(CultureInfo.InvariantCulture,
                $"Measuring piece: {measured.Count} {name} of {size:0.####} mm, mean error {limits.Mean:0.####} mm, spread {limits.Spread:0.####} mm, calliper {calliper:0.####} mm.");
            // The rounding goes to the outside, so a saved limit is never tighter than its measures.
            Write("Low", Math.Floor((decimal)limits.Low * 10000) / 10000);
            Write("High", Math.Ceiling((decimal)limits.High * 10000) / 10000);

            // The command refuses a value that the sheet has already.
            void Write(string end, decimal number)
            {
                var value = new DataValue(feature + end, number.ToString("0.####", CultureInfo.InvariantCulture), null, null, null, "mm",
                    size > PieceSize ? MadePart.UpTo(size) : null, ValueStates.Words[(int)ValueState.Measured], source, null);
                if (!sheet.Changes.Contains(value))
                    steps.Add(new SetDataValueCommandHandler(), id => new SetDataValueCommand { CommandId = id, SheetId = sheet.Id, Key = value.Key, Value = value.Value, Unit = value.Unit, Condition = value.Condition, State = value.State, Source = source });
            }
        }

        if (sides.All(side => side.Count == 0))
            Draw(piece);
        return QueryHandlerResult.Success(new MeasuredErrorsInfo(sides, steps.All, piece.All));
    }

    private static void Draw(StepList steps)
    {
        Guid? body = null;
        foreach (var (x, y, width, depth) in Boxes)
        {
            var box = steps.Add(new CreateBoxCommandHandler(), id => new CreateBoxCommand { CommandId = id, SizeX = width, SizeY = depth, SizeZ = PieceSize });
            var placed = steps.Add(new TranslateCommandHandler(), id => new TranslateCommand { CommandId = id, BodyId = box, Dx = x + (width / 2), Dy = y + (depth / 2), Dz = PieceSize / 2 });
            body = body is { } first ? steps.Add(new UnionCommandHandler(), id => new UnionCommand { CommandId = id, FirstBodyId = first, SecondBodyId = placed }) : placed;
        }
    }

    // Null for a text that is not a list of lengths, or that is too long.
    private static List<double>? Lengths(string? text)
    {
        var lengths = new List<double>();
        foreach (var item in string.IsNullOrWhiteSpace(text) ? [] : text.Split(','))
        {
            if (!double.TryParse(item, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var length) || !IsLength(length))
                return null;
            lengths.Add(length);
        }

        return lengths.Count <= MeasuredSizes.Most ? lengths : null;
    }

    // One metre is more than each plate, and it keeps each number inside the decimal numbers.
    private static bool IsLength(double length) => length is > 0 and <= 1000;

    private static QueryHandlerResult Refused(string code, string message) => QueryHandlerResult.Failure(new ErrorDetail(code, message));
}
