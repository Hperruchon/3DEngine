using System.Diagnostics;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Queries;

namespace Client.App;

// ADR-0307 items 5 to 7 (row B2.4, TASK-0671): the thinnest wall of each printed part, for the list of the checks, the card and the marks. The
// words are the words of CheckWallsAndGaps: this class selects no limit and calculates no verdict. One query for each part, off the thread of the
// frame, so a part that has no answer takes the answer of no other part.
internal sealed class WallChecks
{
    // The answer of one part, or null for a part whose check stopped.
    private sealed record Line(Guid Body, WallMeasure? Wall, LimitCheck? Limit);

    // The walls, and the gap that « Fabriquer » asked. Limit is null when its check gave no answer.
    private sealed record Found(IReadOnlyList<Line> Lines, bool AsksGap, LimitCheck? Gap);

    private (object Session, long Changes)? _key;
    private Task<Found>? _reading;
    private CancellationTokenSource _stop = new();
    private long _restUntil;
    private Found? _found;
    private IReadOnlyList<Line>? _lines => _found?.Lines;

    // For a test: the number of calculations that started.
    internal int Computed { get; private set; }

    // True when the check of this document ended.
    public bool Ended { get; private set; }

    // Each command changes the count, thus a new limit too. The read starts after the check of the gaps, and it rests as that one does (ADR-0306 item 3).
    public void Read(DocumentSession session, long changes, bool start)
    {
        var key = (session, changes);
        if (_key != key && _reading is { IsCompleted: false })
            _stop.Cancel();
        if (_key != key && start && _reading is not { IsCompleted: false } && Environment.TickCount64 >= Interlocked.Read(ref _restUntil))
        {
            (_key, _stop) = (key, new CancellationTokenSource());
            var stop = _stop.Token;
            _reading = Task.Run(async () =>
            {
                var time = Stopwatch.StartNew();
                var parts = await session.Read((document, _) => LogOrder.Bodies(document).Where(body => body.RoleOrPrint == BodyRecord.Print).Select(body => body.Handle.Id).ToList()).ConfigureAwait(false);
                var lines = new List<Line>();
                foreach (var part in parts)
                {
                    stop.ThrowIfCancellationRequested();
                    var answer = (await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{part}" }, stop).ConfigureAwait(false)).Result;
                    // The limit that decides: a refused one, then one with no answer, and the largest of them.
                    lines.Add(new Line(part, answer?.Walls.FirstOrDefault(), answer?.Limits.OrderBy(limit => limit.Outcome switch { LimitCheck.Fail => 0, LimitCheck.Pass => 2, _ => 1 }).ThenByDescending(limit => limit.Limit).FirstOrDefault()));
                }

                var asked = (await session.Query<RequirementsInfo>(new GetRequirementsQuery(), stop).ConfigureAwait(false)).Result?.Requirements.Where(MakingChecks.AsksGap).MaxBy(requirement => requirement.Value);
                // Each body counts, also a bought one: with no list, the check reads each body that is not excluded.
                var several = await session.Read((document, _) => LogOrder.Bodies(document).Count(body => body.RoleOrPrint != BodyRecord.Excluded) > 1).ConfigureAwait(false);
                // An estimated limit gives no word, as for a wall (WallLimit.Confirmed).
                var confirmed = asked is { Status: RequirementRecord.Measured } or { Verification.Result: RequirementVerification.Pass };
                var gaps = !confirmed || !several ? null
                    : (await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { GapRequirementId = asked!.Id }, stop).ConfigureAwait(false)).Result;
                Interlocked.Exchange(ref _restUntil, Environment.TickCount64 + Math.Min(time.ElapsedMilliseconds, 5000));
                return new Found(lines, asked is not null && several, gaps?.Limits.FirstOrDefault(limit => limit.Measure == LimitCheck.Gap));
            }, stop);
            Computed++;
        }

        Ended = _key == key && _reading is { IsCompleted: true };
        _found = Ended && _reading!.IsCompletedSuccessfully ? _reading.Result : null;
        _ = Ended ? _reading!.Exception : null;
    }

    public bool Has(Guid body) => _lines?.Any(line => line.Body == body) == true;

    // The lines of the list, after the end. A check that stopped has one line that is not good.
    public IReadOnlyList<CheckList.Row> Rows(IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => _lines is not { } lines ? [new(CheckList.Sign.NotVerified, texts.Get("walls.stopped"), null)]
            : [.. lines.Select(line => new CheckList.Row(SignOf(line),
                string.Join(" ", new[] { $"{Title(line.Body, bodies, texts)}.", Sentence(line, texts) }.Concat(Numbers(line, texts))),
                bodies.Any(body => body.Id == line.Body && body.Visible) ? new OpenWallAction(line.Body) : null)), .. GapRow(texts)];

    private IEnumerable<CheckList.Row> GapRow(WindowTexts texts)
    {
        if (_found is not { AsksGap: true } found)
            yield break;
        var sign = SignOf(found.Gap);
        var least = found.Gap?.Items.Where(item => item.Outcome == LimitCheck.Fail).Min(item => item.Value);
        yield return new(sign, string.Join(" ", new[]
        {
            $"{texts.Get("making.field-gap")}.",
            texts.Get(sign switch { CheckList.Sign.Good => "fit.good", CheckList.Sign.Refused => "fit.refused", _ => "fit.not-verified" }),
            least is { } gap ? FitCard.With(texts.Get("making.wall-size"), FitCard.Down(gap), FitCard.Up(found.Gap!.Limit)) : null,
        }.Where(text => text is not null)), null);
    }

    public AnswerCard.Answer CardOf(Guid body, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => _lines?.FirstOrDefault(line => line.Body == body) is not { } found ? new(Title(body, bodies, texts), texts.Get(Ended ? "walls.stopped" : "strength.running"), [])
            : new(Title(body, bodies, texts), Sentence(found, texts), [.. Numbers(found, texts).Select((text, index) => new AnswerCard.Row(text, index == 0 && SignOf(found) == CheckList.Sign.Refused))]);

    // The two ends of the thinnest wall, in the frame of the Document, and true when the wall is refused.
    public IEnumerable<((double X, double Y, double Z) At, bool Fails)> Marks(Guid body)
        => _lines?.FirstOrDefault(line => line.Body == body) is { Wall: { PointA: { } a, PointB: { } b } } found
            ? new[] { a, b }.Select(point => ((point.X, point.Y, point.Z), SignOf(found) == CheckList.Sign.Refused)) : [];

    private static CheckList.Sign SignOf(Line line) => SignOf(line.Limit);

    private static CheckList.Sign SignOf(LimitCheck? limit) => limit?.Outcome switch
    {
        LimitCheck.Pass => CheckList.Sign.Good,
        LimitCheck.Fail => CheckList.Sign.Refused,
        _ => CheckList.Sign.NotVerified,
    };

    private static string Title(Guid body, IReadOnlyList<LiveBody> bodies, WindowTexts texts) => FitCard.With(texts.Get("walls.of"), FitCard.NameOf(body, bodies, texts));

    private static string Sentence(Line line, WindowTexts texts) => SignOf(line) switch
    {
        CheckList.Sign.Good => $"{texts.Get("fit.good")} {texts.Get("walls.good")}",
        CheckList.Sign.Refused => $"{texts.Get("fit.refused")} {FitCard.With(texts.Get("walls.thin"), FitCard.Up(line.Limit!.Limit - line.Wall!.Thickness!.Value))}",
        _ => $"{texts.Get("fit.not-verified")} {texts.Get(line switch
        {
            { Wall: null } => "walls.why-stopped",
            { Wall.Thickness: null } => "walls.why-none",
            { Limit: null } => "walls.why-no-limit",
            { Wall.Complete: false } => "walls.why-work",
            { Limit.Guess: true } => "walls.why-guess",
            _ => "walls.why-round",
        })}",
    };

    // The wall, the limit and its source. A refused wall rounds down and its limit up, so the two never show one number.
    private static IEnumerable<string> Numbers(Line line, WindowTexts texts)
    {
        var refused = SignOf(line) == CheckList.Sign.Refused;
        if (line.Wall?.Thickness is { } thickness)
            yield return FitCard.With(texts.Get("walls.thickness"), refused ? FitCard.Down(thickness) : FitCard.Length(thickness));
        if (line.Limit is not { } limit)
            yield break;
        yield return FitCard.With(texts.Get("walls.least"), refused ? FitCard.Up(limit.Limit) : FitCard.Length(limit.Limit));
        yield return limit.Source is { } source ? FitCard.With(texts.Get("walls.source"), source) : texts.Get("walls.no-source");
    }
}
