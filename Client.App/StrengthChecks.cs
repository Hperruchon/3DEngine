using Client.App.Ui;
using Client.Core.Picking;
using Design.Contracts;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Queries;
using Design.Mechanics.Solid;

namespace Client.App;

// The bent shape that the window draws: presentation only (ADR-0007). The engine gave each number of it.
internal sealed record BentDrawing(Guid Body, BentPart Part, double Factor);

// Row S8.11 (TASK-1691): the calculation of a whole part, that the card « Ça tient ? » starts. The engine calculates and this class follows the run: each
// frame while it runs, and after its end only when the document changed. An answer of an older document never shows.
internal sealed class StrengthChecks
{
    public const double MostFactor = 50;

    private DocumentSession? _session;
    private int? _version;
    private Task<(CalculationRun? Run, ErrorDetail? Refusal)>? _starting;
    private Task<CalculationRun?>? _looking;
    private CalculationRun? _run;
    private ErrorDetail? _refusal;
    private BentPiece? _read;

    public Guid? Check { get; private set; }

    public bool Detail { get; private set; }

    public BentDrawing? Drawing { get; private set; }

    // True when the answer, or the reason of its absence, is the one of the document of this moment.
    public bool Settled { get; private set; }

    public void Ask(Guid check)
    {
        End();
        Check = check;
    }

    public void End()
    {
        if (_session is { } session && _run is { State: RunState.Waiting or RunState.Running } run)
            session.Runs.Stop(run.Id);
        else if (_session is { } other && _starting is { } starting)
            starting.ContinueWith(done => done.Result.Run is { } late ? other.Runs.Stop(late.Id) : null, TaskContinuationOptions.OnlyOnRanToCompletion);
        (Check, _session, _version, _starting, _looking, _run, _refusal, _read, Drawing, Detail, Settled) = (null, null, null, null, null, null, null, null, null, false, false);
    }

    public void Turn() => Detail = !Detail;

    public void Exaggerate(double factor)
    {
        if (Drawing is { } drawing)
            Drawing = drawing with { Factor = Math.Clamp(factor, 1, MostFactor) };
    }

    // One tap reads the value of the piece that shows under it, on the shape as it is drawn.
    public string? Tap(Ray ray)
    {
        _read = Drawing is not { } drawing ? null : drawing.Part.Pieces
            .Select(piece => (Piece: piece, Hit: Picker.Nearest(ray, [new PickBody(drawing.Body, [.. Corners(piece, drawing.Factor)], [0, 1, 2], true)])))
            .Where(one => one.Hit is not null).OrderBy(one => one.Hit!.Value.Distance).FirstOrDefault().Piece;
        return _read is null ? WindowTexts.Say("strength.other-part") : null;
    }

    // The three corners of a piece, moved by the factor, as nine numbers.
    internal static IEnumerable<double> Corners(BentPiece piece, double factor)
    {
        for (var i = 0; i < 3; i++)
        {
            var (place, movement) = (piece.PlacesMm[i], piece.MovementsMm[i]);
            yield return place.X + (factor * movement.X);
            yield return place.Y + (factor * movement.Y);
            yield return place.Z + (factor * movement.Z);
        }
    }

    // One frame: the card and the band of the answer of this moment.
    public AnswerCard.Answer Show(WindowFrame pieces, DocumentSession session, int? version, LiveBody body)
    {
        Follow(session, version);
        var part = Settled ? _run?.Result?.Answer.Picture : null;
        if (part is null)
            (Drawing, _read) = (null, null);
        else if (!ReferenceEquals(Drawing?.Part, part))
            (Drawing, _read) = (new(body.Id, part, Drawing?.Factor ?? 1), null);
        pieces.StrengthTool.Show(Drawing is { } drawing ? new(drawing.Factor, StrengthCard.Point(_read, pieces.Texts)) : null);
        // An ended run that is not yet compared with the document of this moment is « Calcul… ».
        var shown = Settled || _run is { State: RunState.Waiting or RunState.Running } ? _run : null;
        return StrengthCard.Of(body, shown, Settled ? _refusal : null, Detail, pieces.Texts);
    }

    private void Follow(DocumentSession session, int? version)
    {
        if (Check is not { } check || _starting is { IsCompleted: false } || _looking is { IsCompleted: false })
            return;
        if (_starting is { } started)
            (_run, _refusal) = started.IsCompletedSuccessfully ? started.Result : (null, new(DiagnosticCodes.StrengthInvalid, "The calculation did not start."));
        else if (_looking is { } looked)
            _run = looked.IsCompletedSuccessfully ? looked.Result : null;
        (_starting, _looking) = (null, null);

        var old = _session != session || _version != version;
        var runs = _run is { State: RunState.Waiting or RunState.Running };
        if ((_run is null && (_refusal is null || old)) || _run?.Stale == true)
            _starting = Task.Run(() => session.Runs.Start(session, new CheckStrengthQuery { StrengthCheckId = check }));
        else if (runs || (old && _run is not null))
            _looking = Task.Run(() => session.Runs.Get(_run!.Id));
        Settled = _starting is null && _looking is null;
        (_session, _version) = (session, version);
    }
}
