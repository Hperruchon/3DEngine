using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row B7.7 (TASK-0687, sheet 7.11): what « Fabriquer » says of each part. The queries calculate off the thread of the frame, and again after each change of the
// project. No word of an older project shows. This class only puts their answers in words.
internal sealed class MakingChecks
{
    private const int StatesEach = 250;

    private (object Session, long Changes)? _key;
    private Task<(MakingCheckInfo? Check, IReadOnlyList<StrengthCheckInfo> Strength, IReadOnlyList<Guid> FlatLips)>? _reading;
    private Task<Known?>? _knowing;
    private Known? _known;
    private MakingCheckInfo? _info;
    private IReadOnlyList<StrengthCheckInfo> _strength = [];
    private IReadOnlyList<Guid> _flatLips = [];
    private IReadOnlyDictionary<Guid, MadeState> _files = new Dictionary<Guid, MadeState>();
    private long _restUntil, _filesAt;
    private bool _ended;
    private bool _open;
    private Guid? _asked;

    // For a test: the answer of the last frame.
    internal AnswerCard.Answer? Card { get; private set; }

    private sealed record Known(MakingInfo Making, IReadOnlyList<LibrarySheet> Library, IReadOnlyList<DataSheetRecord> Sheets);

    // The answer of a part opens in the card.
    public void Ask(Guid body) => _asked = body;

    // The commands that give a part its process or its material, as one group. The project first gets the sheet of the library when it has none.
    public IReadOnlyList<Command> Choose(ChooseMakingAction choice, Guid group)
    {
        ArgumentNullException.ThrowIfNull(choice);
        if (_known is not { } known)
            return [];
        var commands = new List<Command>();
        if (choice.Sheet is not { } sheet)
        {
            if (known.Library.FirstOrDefault(line => line.Family == choice.Family && line.Key == choice.Key) is not { } library)
                return [];
            sheet = Guid.NewGuid();
            commands.Add(new AddDataSheetCommand { CommandId = sheet, GroupId = group, Sheet = library.Text });
        }

        var now = known.Making.Bodies.FirstOrDefault(body => body.BodyId == choice.Body);
        commands.Add(choice.Family == DataSheetRecord.Process
            ? new SetBodyProcessCommand { CommandId = Guid.NewGuid(), GroupId = group, BodyId = choice.Body, ProcessId = sheet, DownX = now?.Down?.X, DownY = now?.Down?.Y, DownZ = now?.Down?.Z }
            : new SetBodyMaterialCommand { CommandId = Guid.NewGuid(), GroupId = group, BodyId = choice.Body, MaterialId = sheet, Filling = now?.Filling });
        return commands;
    }

    // One time in each frame.
    public void Show(WindowFrame pieces, DocumentSession session, long changes, IReadOnlyList<LiveBody> bodies, Guid? selected, MakingDialogs? files, Func<Guid, Vector4?> part)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(part);
        var card = pieces.AnswerCard;
        Card = null;
        if (pieces.SpaceBar.Current != Space.Make)
        {
            _asked = null;
            return;
        }

        Read(session, changes);
        if (files is not null && Environment.TickCount64 >= _filesAt)
            (_files, _filesAt) = (files.States(), Environment.TickCount64 + StatesEach);
        pieces.MakingPage.Show(PageOf(bodies, pieces.Texts));

        if (_asked is not { } body)
            return;
        if (selected != body || (_open && card.Body != body))
        {
            (_asked, _open) = (null, false);
            return;
        }

        if (card.Body != body)
            card.Toggle(body);
        _open = true;
        card.Show(Card = CardOf(body, bodies, pieces.Texts), part(body));
    }

    private void Read(DocumentSession session, long changes)
    {
        if (_key != (session, changes) && _reading is not { IsCompleted: false } && Environment.TickCount64 >= Interlocked.Read(ref _restUntil))
        {
            _key = (session, changes);
            _knowing = Task.Run(async () =>
            {
                var making = (await session.Query<MakingInfo>(new GetMakingQuery()).ConfigureAwait(false)).Result;
                var library = (await session.Query<LibraryInfo>(new GetLibraryQuery()).ConfigureAwait(false)).Result;
                var sheets = (await session.Query<DataSheetsInfo>(new GetDataSheetsQuery()).ConfigureAwait(false)).Result;
                return making is null ? null : new Known(making, library?.Sheets ?? [], [.. (sheets?.Sheets ?? []).Select(sheet => sheet.Sheet)]);
            });
            _reading = Task.Run(async () =>
            {
                var time = Stopwatch.StartNew();
                var check = (await session.Query<MakingCheckInfo>(new CheckMakingQuery()).ConfigureAwait(false)).Result;
                var strength = check?.Catches.Count > 0 ? (await session.Query<StrengthChecksInfo>(new GetStrengthChecksQuery()).ConfigureAwait(false)).Result : null;
                // After a long check the next one waits as long, so a joint that turns does not use a processor alone.
                Interlocked.Exchange(ref _restUntil, Environment.TickCount64 + Math.Min(time.ElapsedMilliseconds, 5000));
                IReadOnlyList<Guid> flatLips = [.. (check?.Parts ?? []).Where(part => part.InAir is { Area: > 0 }).Select(part => part.BodyId)
                    .Where(body => LidPlan.Read(session, body) is { Slanted: not null } plan && plan.Body == body)];
                return (check, strength?.Checks ?? [], flatLips);
            });
        }

        if (_knowing is { IsCompletedSuccessfully: true } known)
            _known = known.Result;
        _ended = _key == (session, changes) && _reading is { IsCompleted: true };
        (_info, _strength, _flatLips) = _ended && _reading!.IsCompletedSuccessfully ? _reading.Result : (null, [], []);
        _ = _ended ? _reading!.Exception : null;
    }

    private MakingPage.State PageOf(IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var parts = bodies.Where(body => _info is null || _info.Parts.Any(part => part.BodyId == body.Id) || Bought(body.Id)).Select(body =>
        {
            var making = Making(body.Id);
            var word = Word(body.Id);
            return new MakingPage.Part(body.Id, body.Label, Sheet(making?.ProcessId), Sheet(making?.MaterialId), word is { } known ? Say(known, texts) : null,
                word == Verdict.Refused, word == Verdict.Good, _files.GetValueOrDefault(body.Id) == MadeState.Stale);
        }).ToList();
        return new(!_ended, _ended && _info is null, parts, parts.Count(part => Word(part.Id) is Verdict.NotVerified), Choices(DataSheetRecord.Process));
    }

    // The sheets of the project first, then those of the library that the project does not have.
    private List<MakingPage.Choice> Choices(string family)
    {
        if (_known is not { } known)
            return [];
        var own = known.Sheets.Where(sheet => sheet.Family == family).ToList();
        return
        [
            .. own.Select(sheet => new MakingPage.Choice(Named(family, sheet.Key, sheet.Name), family, sheet.Key, sheet.Id)),
            .. known.Library.Where(sheet => sheet.Family == family && own.All(other => other.Key != sheet.Key)).Select(sheet => new MakingPage.Choice(Named(family, sheet.Key, sheet.Name), family, sheet.Key, null)),
        ];
    }

    private BodyMaking? Making(Guid body) => _known?.Making.Bodies.FirstOrDefault(making => making.BodyId == body);

    private string? Sheet(Guid? id) => id is not null && _known?.Sheets.FirstOrDefault(sheet => sheet.Id == id) is { } found ? Named(found.Family, found.Key, found.Name) : null;

    private string Named(string family, string key, string name)
        => family == DataSheetRecord.Material ? MaterialNames.Of(key, name, _known?.Library.FirstOrDefault(sheet => sheet.Family == family && sheet.Key == key)?.Name) : name;

    // A bought part has no plate and no wall, so the check of the parts has no line for it.
    private bool Bought(Guid body) => _info?.Parts.Any(part => part.BodyId == body) == false && Making(body)?.ProcessId is not null;

    private IEnumerable<MakingLine> Lines(Guid body) => _info!.Lines.Where(line => line.BodyIdA == body || line.BodyIdB == body || line.SurfaceBodyId == body);

    private IEnumerable<MadeCatch> Catches(Guid body)
        => _info!.Catches.Where(line => _strength.FirstOrDefault(check => check.Check.Id == line.StrengthCheckId) is not { } check || check.LiveBodyId == body || check.LiveOtherBodyId == body);

    // The least good word of the part, or null while the check runs and for a bought part with no gap.
    private Verdict? Word(Guid body)
    {
        if (_info is null)
            return null;
        var part = _info.Parts.FirstOrDefault(line => line.BodyId == body);
        Verdict[] words = [.. new[] { part?.Plate.Verdict, part?.Wall.Verdict }.OfType<string>().Concat(Lines(body).Select(line => line.Verdict)).Concat(Catches(body).Select(line => line.Verdict)).Select(Verdicts.Of)];
        return words.Length == 0 ? null : Verdicts.Worst(words);
    }

    private static string Say(Verdict word, WindowTexts texts) => texts.Get(word switch
    {
        Verdict.Good => "making.good",
        Verdict.Depends => "making.depends",
        Verdict.Refused => "making.refused",
        _ => "making.not-verified",
    });

    private AnswerCard.Answer CardOf(Guid body, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var name = FitCard.NameOf(body, bodies, texts);
        if (_info is null)
            return new(name, texts.Get(_ended ? "making.stopped" : "making.running"), []);
        var part = _info.Parts.FirstOrDefault(line => line.BodyId == body);
        var word = Word(body);
        if (part is { ProcessId: null })
            return new(name, texts.Get("making.choose"), []);
        var rows = new List<(Verdict Word, string Text)>();
        if (part is not null)
        {
            rows.Add(Row(texts.Get("making.plate"), part.Plate.Verdict, part.Plate.Reason, part.Plate.Missing,
                part.Plate is { Length: { } length, Width: { } width, Height: { } height } ? FitCard.With(texts.Get("making.size"), FitCard.Length(length), FitCard.Length(width), FitCard.Length(height)) : null));
            rows.Add(Row(texts.Get("making.wall"), part.Wall.Verdict, part.Wall.Reason, part.Wall.Missing,
                part.Wall is { Thickness: { } thick, Limit: { } limit } ? FitCard.With(texts.Get("making.wall-size"), FitCard.Down(thick), FitCard.Up(limit)) : null));
        }

        foreach (var line in Lines(body))
        {
            var other = line.BodyIdA == body ? line.BodyIdB : line.BodyIdA;
            var title = line.SurfaceBodyId is not null ? texts.Get("making.surface") : FitCard.With(texts.Get("making.gap"), FitCard.NameOf(other, bodies, texts), line.Function is { } function ? FitCard.Name(function, texts) : "?");
            rows.Add(Row(title, line.Verdict, line.Reason, line.Missing, string.Join(' ', Numbers(line, texts))));
        }

        rows.AddRange(Catches(body).Select(line => Row(texts.Get("making.catch"), line.Verdict, line.Reason, [], null)));
        var shown = rows.OrderBy(row => row.Word switch { Verdict.Refused => 0, Verdict.NotVerified => 1, Verdict.Depends => 2, _ => 3 }).Select(row => new AnswerCard.Row(row.Text, row.Word == Verdict.Refused)).ToList();
        if (part?.InAir is { Area: > 0 } air)
            shown.Add(new(FitCard.With(texts.Get("making.air"), FitCard.Length(air.Area)), false));
        if (_files.GetValueOrDefault(body) == MadeState.Stale)
            shown.Insert(0, new(texts.Get("making.old"), false));
        return new(name, word is { } known ? FitCard.With(texts.Get("making.answer"), Say(known, texts)) : texts.Get("making.bought"), shown)
        {
            Does = _flatLips.Contains(body) ? (texts.Get("making.slant"), new SlantLipAction(body)) : null,
        };

        (Verdict, string) Row(string title, string verdict, string? reason, IReadOnlyList<MissingValue> missing, string? numbers)
        {
            var absent = missing.Select(value => value.Key).Distinct().Select(Reason).ToList();
            string?[] sentences =
            [
                FitCard.With(texts.Get("making.row"), title, Say(Verdicts.Of(verdict), texts).ToLower(CultureInfo.CurrentUICulture)),
                absent.Count > 0 ? FitCard.With(texts.Get("making.missing"), string.Join(", ", absent)) : reason is not null ? FitCard.With(texts.Get("making.why"), Reason(reason)) : null,
                numbers,
            ];
            return (Verdicts.Of(verdict), string.Join(' ', sentences.Where(sentence => !string.IsNullOrEmpty(sentence))));
        }
    }

    // The words of the sheet of making, with the signs of the window.
    private static string Reason(string word)
        => string.Join("\u00A0:", MakingFiles.WordOf(word, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == MakingFiles.English ? MakingFiles.English : MakingFiles.French)
            .Replace('\'', '’').Split(" :"));

    private static IEnumerable<string> Numbers(MakingLine line, WindowTexts texts)
    {
        if (line.TotalGap is { } drawn)
            yield return FitCard.With(texts.Get("making.drawn"), FitCard.Length(drawn));
        if (line.Worst is { } made)
            yield return FitCard.With(texts.Get("making.made"), FitCard.Down(made.Low), FitCard.Up(made.High));
        if (line is { TotalGap: not null, Minimum: { } low, Maximum: { } high })
            yield return FitCard.With(texts.Get("making.needs"), FitCard.Up(low), FitCard.Down(high));
        if (line.Verdict != Verdicts.Token(Verdict.Good) && line.Sizes.Select(size => size.PermittedError).OfType<double>().DefaultIfEmpty(0).Min() is > 0 and var error)
            yield return FitCard.With(texts.Get("making.permitted"), Hundredth(error));
        if (line.NoHeightWorks)
            yield return texts.Get("making.no-height");
        if (line.Layers.FirstOrDefault(layer => layer.Verdict == Verdicts.Token(Verdict.Good)) is { } layer)
            yield return FitCard.With(texts.Get("making.try-layer"), FitCard.Length(layer.Layer));
        if (line.Better is { } better)
            yield return FitCard.With(texts.Get("making.try-class"), better.Class, FitCard.Length(better.Layer));
        if (line.PermittedDrop is { } drop)
            yield return FitCard.With(texts.Get("making.drop"), Hundredth(Math.Max(drop, 0)));
    }

    // What is permitted is never rounded up.
    private static string Hundredth(double value) => FitCard.Down(Math.Floor(Math.Round(value, 7) * 100) / 100);
}
