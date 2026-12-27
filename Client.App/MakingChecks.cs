using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Numeric;
using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Data;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row B7.7 (TASK-0687, sheet 7.11): what « Fabriquer » says of each part. The queries calculate off the thread of the frame, and again after each change of the
// project. No word of an older project shows. This class only puts their answers in words.
internal sealed class MakingChecks
{
    // The fields of a part in the page.
    public const string FillingKey = "filling", PlateKey = "plate", CornerKey = "corner", WallKey = "wall", GapKey = "gap";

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

    private sealed record Known(MakingInfo Making, IReadOnlyList<LibrarySheet> Library, IReadOnlyList<DataSheetEntry> Entries, IReadOnlyList<RequirementRecord> Requirements,
        IReadOnlyDictionary<Guid, IReadOnlySet<Guid>> Chains)
    {
        public IEnumerable<DataSheetRecord> Sheets => Entries.Select(entry => entry.Sheet);
    }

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

    // The pad of a value, with what the project has now.
    public NumericPad Pad(SetMakingAction set)
    {
        ArgumentNullException.ThrowIfNull(set);
        var now = set.Key switch
        {
            FillingKey => [Making(set.Body)?.Filling is { } filling ? filling == MakingRecord.Full ? "100" : filling : null],
            WallKey or GapKey => [Limit(set) is { } limit ? SessionDrives.Text(limit) : null],
            _ => Sizes(set.Body, set.Key),
        };
        string[] names = now.Length == 1 ? [string.Empty] : ["X", "Y", "Z"];
        return new(WindowTexts.Say(TextOf(set.Key)), set.Key == FillingKey ? "%" : "mm", [.. now.Select((text, index) => new PadField(names[index], text ?? string.Empty))]);
    }

    // The commands of a typed value, as one group; none for a number that is not possible. A limit of zero would pass each part, so it is not possible.
    public IReadOnlyList<Command> Set(SetMakingAction set, Guid group)
    {
        ArgumentNullException.ThrowIfNull(set);
        if (_known is not { } known || Making(set.Body) is not { } now || set.Values is not { } values
            || values.Any(value => !double.IsFinite(value) || value < 0 || (value == 0 && set.Key != CornerKey) || (value > 100 && set.Key == FillingKey)))
            return [];
        switch (set.Key)
        {
            case FillingKey:
                return now.MaterialId is not { } material ? []
                    : [new SetBodyMaterialCommand { CommandId = Guid.NewGuid(), GroupId = group, BodyId = set.Body, MaterialId = material, Filling = values[0] == 100 ? MakingRecord.Full : SessionDrives.Text(values[0]) }];
            case PlateKey or CornerKey:
                return now.ProcessId is not { } process ? []
                    : [.. Enumerable.Range(0, values.Length).Where(at => Typed(set.Body, KeysOf(set.Key)[at]) != SessionDrives.Text(values[at])).Select(at => new SetDataValueCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, SheetId = process, Key = KeysOf(set.Key)[at], Value = SessionDrives.Text(values[at]), Unit = "mm", State = "typed",
                        Source = WindowTexts.Say("making.field-source"), Date = SessionDrives.Today(),
                    })];
            default:
                // An old limit that another part still needs stays, and a limit that was not typed here stays too.
                var old = Asked(set).Where(requirement => Says(requirement.Source, "making.field-source") && (set.Key == GapKey || known.Chains.All(part => part.Key == set.Body || !part.Value.Contains(requirement.References[0].Id))));
                return
                [
                    .. old.Select(requirement => new RemoveRequirementCommand { CommandId = Guid.NewGuid(), GroupId = group, RequirementId = requirement.Id }),
                    new AddRequirementCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, Text = WindowTexts.Say(TextOf(set.Key)), Value = values[0], Unit = "mm", Status = RequirementRecord.Measured,
                        Measure = set.Key == WallKey ? RequirementRecord.Wall : null, References = set.Key == WallKey ? $"{RequirementReference.Body}:{set.Body}" : null, Source = WindowTexts.Say("making.field-source"),
                    },
                ];
        }
    }

    // The gap that « Fabriquer » asked for the whole project. The project has no mark for it, so its text in one of the two languages tells it (ADR-0870).
    public static bool AsksGap(RequirementRecord requirement)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        return requirement is { Kind: RequirementRecord.Requirement, Measure: null, Unit: "mm", Value: not null } && requirement.References is null or { Count: 0 } && Says(requirement.Text, "making.field-gap");
    }

    private static bool Says(string? text, string key)
        => new[] { "fr", "en" }.Any(language => WindowTexts.Of(CultureInfo.GetCultureInfo(language)).Get(key) == text);

    // The limits that the person typed for this part, or for the gaps of the project.
    private IEnumerable<RequirementRecord> Asked(SetMakingAction set)
        => (_known?.Requirements ?? []).Where(requirement => set.Key == GapKey ? AsksGap(requirement)
            : requirement is { Kind: RequirementRecord.Requirement, Measure: RequirementRecord.Wall, Unit: "mm", References: [{ Kind: RequirementReference.Body } part] }
                && _known!.Chains.GetValueOrDefault(set.Body)?.Contains(part.Id) == true);

    // The largest one, because it decides.
    private double? Limit(SetMakingAction set) => Asked(set).Max(requirement => requirement.Value);

    public static string TextOf(string field) => field switch
    {
        FillingKey => "making.field-filling",
        PlateKey => "making.field-plate",
        CornerKey => "making.field-corner",
        WallKey => "making.field-wall",
        _ => "making.field-gap",
    };

    private string?[] Sizes(Guid body, string field)
        => field == PlateKey ? [Typed(body, "plateX"), Typed(body, "plateY"), Typed(body, "plateZ")] : [Typed(body, "cornerX"), Typed(body, "cornerY")];

    private static string[] KeysOf(string field) => field == PlateKey ? ["plateX", "plateY", "plateZ"] : ["cornerX", "cornerY"];

    // A value of the process that holds with no condition: the checks read no other one for each printer.
    private string? Typed(Guid body, string key)
        => _known?.Entries.FirstOrDefault(entry => entry.Sheet.Id == Making(body)?.ProcessId)?.Values.LastOrDefault(value => value.Key == key && value.Condition is null)?.Value;

    private List<MakingPage.Field> Fields(Guid body, WindowTexts texts)
    {
        var (fields, unknown, making) = (new List<MakingPage.Field>(), texts.Get("making.not-verified"), Making(body));
        if (making is { MaterialId: not null })
            fields.Add(new(FillingKey, making.Filling is not { } filling ? null : filling == MakingRecord.Full ? texts.Get("making.full") : $"{WindowTexts.Number(filling)} %", texts.Get("making.none")));
        if (making is { ProcessId: not null })
        {
            fields.AddRange(new[] { PlateKey, CornerKey }.Select(field => new MakingPage.Field(field,
                Sizes(body, field) is var sizes && sizes.All(size => size is not null) ? $"{string.Join(" × ", sizes.Select(size => WindowTexts.Number(size!)))} {WindowTexts.Say("drive.unit.mm")}" : null,
                texts.Get("making.to-measure"))));
        }

        fields.AddRange(new[] { WallKey, GapKey }.Select(field => new MakingPage.Field(field, Limit(new(body, field)) is { } limit ? $"{WindowTexts.Number(SessionDrives.Text(limit))} {WindowTexts.Say("drive.unit.mm")}" : null, unknown)));
        return fields;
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
                var requirements = (await session.Query<RequirementsInfo>(new GetRequirementsQuery()).ConfigureAwait(false)).Result;
                var chains = await session.Read((document, _) => FeatureList.Of(document) is var list ? LogOrder.Bodies(document).ToDictionary(body => body.Handle.Id, body => Dependants.Chain(list, body.Handle.Id)) : []).ConfigureAwait(false);
                return making is null ? null : new Known(making, library?.Sheets ?? [], sheets?.Sheets ?? [], requirements?.Requirements ?? [], chains);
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
                word == Verdict.Refused, word == Verdict.Good, _files.GetValueOrDefault(body.Id) == MadeState.Stale)
            {
                Fields = Bought(body.Id) ? [] : Fields(body.Id, texts),
            };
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
                missing.Any(value => KeysOf(PlateKey).Concat(KeysOf(CornerKey)).Contains(value.Key)) ? texts.Get("making.measure-plate") : null,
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
