using System.Diagnostics;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Annex 4, "Window" (row B1.6, TASK-0669, ADR-0306): the function of a gap as a person gives it, and the counts of the gaps. It is a state of
// the client (ADR-0007). The person touches two faces and chooses a function; the command is the one that an agent sends. CheckFits runs off the
// thread of the frame after each change of a shape, a place or a function, and no count of an older document shows.
internal sealed class FitChecks
{
    private enum Step
    {
        None,
        First,
        Second,
        Choose,
        Answer,
        OppositeA,
        OppositeB,
        Contacts,
        Wall,
        Kept,
    }

    // More outlines than this only cover the picture.
    private const int MostOutlines = 32;

    private Step _step;

    // The body of the question, which is the selected body, or null.
    public Guid? Body => _body;

    // The selected body, the other body, and the two faces. For the opposite faces they are the bodies A and B of the line.
    private Guid? _body, _other;
    private DatumReference? _faceA, _faceB;

    // The line whose answer shows: its function, or the two bodies when it has none.
    private (Guid? Fit, Guid? BodyA, Guid? BodyB) _shown;

    // The function that the two faces have, with the count of the changes at its read.
    private (string? Function, long Changes)? _present;

    // The places that the person touched, and the count of the changes at the last touch.
    private readonly List<(double X, double Y, double Z)> _touched = [];
    private long _changes, _touchedAt;

    // True until the first frame of a question.
    private bool _started, _ended;

    // The body whose card this question opened.
    private Guid? _card;

    // The session and its count of changes at the last read.
    private (object Session, long Changes)? _key;
    private Task<(QueryResult<FitsCheckInfo> Lines, IReadOnlyList<ContactEntry>? Kept)>? _reading;
    private long _restUntil;

    // The answer for the document of this frame, or null while it is calculated or when it stopped.
    private FitsCheckInfo? _info;

    // The pairs that a person keeps, and null when the app did not read them (ADR-0309 item 5).
    private IReadOnlyList<ContactEntry>? _kept;

    // The walls of the parts, which have their lines in the same list (ADR-0307).
    internal WallChecks Walls { get; } = new();

    // For a test: the marks of the last frame, in the frame of the Document.
    internal IReadOnlyList<((double X, double Y, double Z) At, bool Fails)> Marks { get; private set; } = [];

    // For a test: the number of calculations that started.
    internal int Computed { get; private set; }

    // The two faces of the question start with the selected face, or with a tap.
    public void Start(Guid body, DatumReference? face)
    {
        End();
        (_body, _faceA, _step, _started) = (body, face, face is null ? Step.First : Step.Second, true);
    }

    public void End()
    {
        (_step, _body, _other, _faceA, _faceB, _shown) = (Step.None, null, null, null, null, default);
        _touched.Clear();
    }

    // The answer of a line of the list. It gives the body to select, or null when the document changed after the touch.
    public Guid? Open(int line, IReadOnlyList<LiveBody> bodies)
    {
        if (_info is null || line < 0 || line >= _info.Lines.Count || BodyOf(_info.Lines[line], bodies) is not { } body)
            return null;
        End();
        var shown = _info.Lines[line];
        (_step, _started, _body, _shown) = (Step.Answer, true, body, (shown.FitId, shown.BodyIdA, shown.BodyIdB));
        return body;
    }

    // The thinnest wall of a part, or false when the document changed after the touch.
    public bool OpenWall(Guid body)
    {
        if (!Walls.Has(body))
            return false;
        End();
        (_step, _started, _body) = (Step.Wall, true, body);
        return true;
    }

    // The answer of a pair that a person keeps. It gives the body to select, or null when the pair is gone.
    public Guid? OpenKept(Guid a, Guid b, IReadOnlyList<LiveBody> bodies)
    {
        if (!Keeps(a, b) || new[] { a, b }.FirstOrDefault(id => bodies.Any(live => live.Id == id && live.Visible)) is var body && body == default)
            return null;
        End();
        (_step, _started, _body, _shown) = (Step.Kept, true, body, (null, a, b));
        return body;
    }

    // The commands that report a pair again: each contact that a person kept for these two parts goes away.
    public IReadOnlyList<Command> Report(Guid a, Guid b, Guid group)
        => [.. (_kept ?? []).Where(contact => Same(contact, a, b)).Select(contact => new RemoveIntendedContactCommand { CommandId = Guid.NewGuid(), GroupId = group, ContactId = contact.Id })];

    // The parts that go one into the other, for their red outline. No part of an older document is in it.
    public IReadOnlyList<ProposalTarget> Collided(IReadOnlyList<LiveBody> bodies)
        => [.. (_info?.Lines ?? []).Where(FitCard.Collides).SelectMany(line => new[] { line.BodyIdA!.Value, line.BodyIdB!.Value }).Distinct()
            .Where(id => bodies.Any(body => body.Id == id && body.Visible)).Take(MostOutlines).Select(id => new ProposalTarget(id, null, null))];

    private bool Keeps(Guid a, Guid b) => _kept?.Any(contact => Same(contact, a, b)) == true;

    private static bool Same(ContactEntry contact, Guid a, Guid b) => (contact.BodyIdA, contact.BodyIdB) == (a, b) || (contact.BodyIdA, contact.BodyIdB) == (b, a);

    public void ListContacts()
    {
        End();
        (_step, _started) = (Step.Contacts, true);
    }

    // True when the question takes the intent, as BendingChecks.Take.
    public bool Take(Intent intent, out SelectIntent? tap)
    {
        ArgumentNullException.ThrowIfNull(intent);
        tap = intent as SelectIntent;
        if (_step != Step.None && intent is CancelIntent { ByKey: true })
        {
            End();
            return true;
        }

        return tap is not null && _step is (Step.First or Step.Second or Step.OppositeA or Step.OppositeB);
    }

    // A face of the question, or the text of the message for a tap that gives none.
    public string? Tap(PickHit? hit, Func<PickHit, DatumReference?> faceAt, DocumentSession session, Func<Command, string?> send)
    {
        ArgumentNullException.ThrowIfNull(faceAt);
        if (hit is not { } on || (_step == Step.Second ? on.Id == _body : on.Id != _body))
            return WindowTexts.Say(_step == Step.Second ? "fit.touch-another" : "fit.touch-right");
        if (faceAt(on) is not { } face)
            return WindowTexts.Say("fit.no-face");
        if (_step is Step.First or Step.OppositeA)
        {
            _touched.Clear();
            (_body, _other, _faceA, _step) = _step == Step.First ? (_body, _other, face, Step.Second) : (_other, _body, face, Step.OppositeB);
        }
        else if (_step == Step.Second)
        {
            (_faceB, _other, _step, _present) = (face, on.Id, Step.Choose, null);
        }
        else
        {
            return Opposite(_faceA!, face, session, send);
        }

        _touched.Add((on.Point.X, on.Point.Y, on.Point.Z));
        _touchedAt = _changes;
        return null;
    }

    // One AddFit, or one SetFit when the two faces have a function. The same function again opens its answer and sends nothing.
    public string? Choose(string function, DocumentSession session, Func<Command, string?> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        if (_step != Step.Choose || _faceA is not { } a || _faceB is not { } b)
            return null;
        var present = Fits(session).FirstOrDefault(fit => Same(fit, a, b));
        var id = present?.Id ?? Guid.NewGuid();
        if (present?.Function != function)
        {
            Command command = present is null
                ? new AddFitCommand { CommandId = id, Function = function, Faces = Names(a, b) }
                : new SetFitCommand { FitId = id, Function = function, Faces = FitCard.TwoFaces(function) ? Names(present.FaceA, present.FaceB) : Names(present.FaceA, present.FaceB, present.OppositeA, present.OppositeB) };
            if (send(command) is { } refused)
                return refused;
        }

        (_step, _shown) = (Step.Answer, (id, null, null));
        return null;
    }

    // The person takes the two opposite faces that the check found and that the window showed with their widths.
    public string? UseOpposite(DocumentSession session, Func<Command, string?> send)
        => _step == Step.Answer && Line() is { Opposite: { } found } ? Opposite(found.FaceA, found.FaceB, session, send) : null;

    // The next two taps give the opposite faces, first on the body of the first face.
    public Guid? TouchOpposite()
    {
        if (_step != Step.Answer || Line() is not { BodyIdA: { } a, BodyIdB: { } b })
            return null;
        (_step, _body, _other) = (Step.OppositeA, a, b);
        return a;
    }

    // "rest" for each contact that takes it, as one group.
    public IReadOnlyList<Command> Rest(Guid group)
        => _step != Step.Contacts ? []
            : [.. Contacts().Select(contact => contact.Faces).OfType<string>().Distinct().Select(faces => new AddFitCommand { CommandId = Guid.NewGuid(), GroupId = group, Function = FitRecord.Rest, Faces = faces })];

    // The frame of the window: the counts, then the step of the question on the card or in the window of the choices, and its marks.
    public void Show(WindowFrame pieces, DocumentSession session, long changes, IReadOnlyList<LiveBody> bodies, Guid? selected, Camera camera, uint width, uint height, Func<Guid, Vector4?> part)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(part);
        _changes = changes;
        var ended = _ended = Read(session, changes);
        Walls.Read(session, changes, ended);
        var texts = pieces.Texts;
        pieces.CheckList.Show(bodies.Count > 0 || _info?.Lines.Count > 0 ? ListOf(ended, bodies, texts) : null);

        // The question takes the scene, so its first frame closes the lines.
        if (_started)
            pieces.CheckList.Fold();
        _started = false;
        if (_body is { } asked && (selected != asked || (_card == asked && pieces.AnswerCard.Body != asked)))
            End();
        var line = Line();
        if (ended && ((_step == Step.Answer && line is null) || (_step == Step.Contacts && Contacts().Count == 0) || (_step == Step.Wall && Walls.Ended && !Walls.Has(_body!.Value)) || (_step == Step.Kept && !Keeps(_shown.BodyA!.Value, _shown.BodyB!.Value))))
            End();
        var sheet = SheetOf(line, session, bodies, texts);
        if (_body is { } body && sheet is null)
        {
            if (pieces.AnswerCard.Body != body)
                pieces.AnswerCard.Toggle(body);
            pieces.AnswerCard.Show(CardOf(line, bodies, texts), part(body));
            _card = body;
        }
        else if (_card is { } old)
        {
            if (pieces.AnswerCard.Body == old && pieces.BendingTool.Body is null)
                pieces.AnswerCard.Close();
            _card = null;
        }

        Marks = [.. MarksOf(line)];
        pieces.FunctionTool.Show(_body, sheet, [.. Marks.Select(mark => (At: SketchOverlay.Segment(camera, width, height, mark.At, mark.At)?.A, mark.Fails))
            .Where(mark => mark.At is not null).Select(mark => new FunctionTool.Mark(mark.At!.Value, mark.Fails))]);
    }

    // True when the check of this document ended. After a long check the next one waits as long, so a joint that turns does not use a processor alone.
    private bool Read(DocumentSession session, long changes)
    {
        if (_key != (session, changes) && _reading is not { IsCompleted: false } && Environment.TickCount64 >= Interlocked.Read(ref _restUntil))
        {
            _key = (session, changes);
            _reading = Task.Run(async () =>
            {
                var time = Stopwatch.StartNew();
                var answer = await session.Query<FitsCheckInfo>(new CheckFitsQuery()).ConfigureAwait(false);
                var kept = await session.Query<IntendedContactsInfo>(new GetIntendedContactsQuery()).ConfigureAwait(false);
                Interlocked.Exchange(ref _restUntil, Environment.TickCount64 + Math.Min(time.ElapsedMilliseconds, 5000));
                return (answer, kept.Result?.Contacts);
            });
            Computed++;
        }

        var ended = _key == (session, changes) && _reading is { IsCompleted: true };
        (_info, _kept) = ended && _reading!.IsCompletedSuccessfully ? (_reading.Result.Lines.Result, _reading.Result.Kept) : (null, null);
        _ = ended ? _reading!.Exception : null;
        return ended;
    }

    // Row B2.9 (TASK-0676): true when a line of the present list names the two bodies, so an overlap of them has its word already. The line of an
    // imported mesh knows nothing of an overlap.
    public bool Names(OverlapPair pair) => _info?.Lines.Any(line => line.Reason != FitReason.MeshBody && line is { BodyIdA: { } a, BodyIdB: { } b } && OverlapPair.Of(a, b) == pair) == true;

    // Row B5.3: the line that says the least good word of these parts, or null while the present document has no list.
    public string? Worst(IReadOnlyCollection<Guid> parts, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
        => !_ended ? null : _info is null ? texts.Get("gaps.stopped") : _info.Lines.Where(line => line is { Contacts: null, BodyIdA: { } a, BodyIdB: { } b } && parts.Contains(a) && parts.Contains(b))
            .MinBy(line => line.Verdict == Verdicts.Token(Verdict.Refused) ? 0 : line.Verdict == Verdicts.Token(Verdict.Good) ? 2 : 1) is { } worst ? FitCard.Row(worst, bodies, texts) : null;

    private CheckList.State ListOf(bool ended, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        // The walls are in the counts too, so no count shows before they end.
        if (!ended || !Walls.Ended)
            return new(false, false, []);
        var walls = Walls.Rows(bodies, texts);
        if (_info is not { } info)
            return new(true, false, [new(CheckList.Sign.NotVerified, texts.Get("gaps.stopped"), null), .. walls]);
        CheckList.Row RowOf(FitLine line, int index) => new(
            line.Verdict == Verdicts.Token(Verdict.Good) ? CheckList.Sign.Good : line.Verdict == Verdicts.Token(Verdict.Refused) ? CheckList.Sign.Refused : CheckList.Sign.NotVerified,
            FitCard.Row(line, bodies, texts),
            line.Contacts is not null ? new ListContactsAction() : BodyOf(line, bodies) is null ? null : new OpenFitLineAction(index));
        // A pair that a person keeps stays in the list, so nothing goes away in silence. A line of the check says more, so it takes the place.
        var kept = (_kept ?? []).Where(contact => contact is { BodyIdA: not null, BodyIdB: not null } && !info.Lines.Any(line => line is { FitId: null, Reason: FitReason.DeclaredOverlap, BodyIdA: { } a, BodyIdB: { } b } && Same(contact, a, b)))
            .DistinctBy(contact => contact.BodyIdA!.Value.CompareTo(contact.BodyIdB!.Value) < 0 ? (contact.BodyIdA, contact.BodyIdB) : (contact.BodyIdB, contact.BodyIdA))
            .Select(contact => (A: contact.BodyIdA!.Value, B: contact.BodyIdB!.Value, Answer: FitCard.Kept(contact.BodyIdA!.Value, contact.BodyIdB!.Value, bodies, texts)))
            .Select(pair => new CheckList.Row(CheckList.Sign.NotVerified, $"{pair.Answer.Title}. {pair.Answer.Sentence}", new OpenKeptPairAction(pair.A, pair.B)));
        // A refused line first, then what the app does not know, then the good ones.
        return new(true, true, [.. info.Lines.Select(RowOf).Concat(kept).Concat(walls).OrderBy(row => row.Sign switch { CheckList.Sign.Refused => 0, CheckList.Sign.NotVerified => 1, _ => 2 })]);
    }

    private static Guid? BodyOf(FitLine line, IReadOnlyList<LiveBody> bodies)
        => new[] { line.BodyIdA, line.BodyIdB }.FirstOrDefault(id => bodies.Any(body => body.Id == id && body.Visible));

    private FitLine? Line() => _step != Step.Answer ? null
        : _info?.Lines.FirstOrDefault(line => _shown.Fit is { } fit ? line.FitId == fit : line.FitId is null && line.Contacts is null && (line.BodyIdA, line.BodyIdB) == (_shown.BodyA, _shown.BodyB));

    private IReadOnlyList<FitContact> Contacts() => _info?.Lines.FirstOrDefault(line => line.Contacts is not null)?.Contacts ?? [];

    private AnswerCard.Answer CardOf(FitLine? line, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        string Of(string key, Guid? body) => FitCard.With(texts.Get(key), FitCard.NameOf(body, bodies, texts));
        return _step switch
        {
            Step.First => new(texts.Get("fit.open"), Of("fit.first", _body), []),
            Step.Second => new(texts.Get("fit.open"), Of("fit.second", _body), []),
            Step.Kept => FitCard.Kept(_shown.BodyA!.Value, _shown.BodyB!.Value, bodies, texts) with { Does = Again(_shown.BodyA!.Value, _shown.BodyB!.Value) },
            Step.Wall => Walls.CardOf(_body!.Value, bodies, texts),
            Step.OppositeA or Step.OppositeB => new(texts.Get("fit.open"), Of("fit.opposite", _body), []),
            _ => line is null ? new(texts.Get("fit.open"), texts.Get(_info is null && _reading is { IsCompleted: true } ? "gaps.stopped" : "strength.running"), []) : FitCard.Of(line, bodies, texts) with
            {
                // Only a person says that two parts go one into the other on purpose, and each pair can come back.
                Does = FitCard.Collides(line) ? (texts.Get("collision.keep"), new KeepContactAction(line.BodyIdA!.Value, line.BodyIdB!.Value))
                    : line is { FitId: null, Reason: FitReason.DeclaredOverlap, BodyIdA: { } a, BodyIdB: { } b } ? Again(a, b) : null,
            },
        };

        (string, WindowAction)? Again(Guid a, Guid b) => (texts.Get("collision.again"), new ReportAgainAction(a, b));
    }

    private FunctionTool.Sheet? SheetOf(FitLine? line, DocumentSession session, IReadOnlyList<LiveBody> bodies, WindowTexts texts)
    {
        var close = new FunctionTool.Choice(texts.Get("notice.close"), new CloseFunctionAction());
        string Pair(string key, Guid? a, Guid? b) => FitCard.With(texts.Get(key), FitCard.NameOf(a, bodies, texts), FitCard.NameOf(b, bodies, texts));
        switch (_step)
        {
            case Step.Choose:
                // The function that the two faces have now, read one time for this step.
                if (_present?.Changes != _changes)
                    _present = (Fits(session).FirstOrDefault(fit => Same(fit, _faceA!, _faceB!))?.Function, _changes);
                var now = _present?.Function;
                return new(Pair("fit.choose", _body, _other),
                    [.. now is null ? [] : new[] { FitCard.With(texts.Get("fit.now"), FitCard.Name(now, texts)) }, texts.Get("fit.needs-numbers")],
                    [.. FitCard.Offered.Select(function => new FunctionTool.Choice($"{FitCard.Name(function, texts)} · {FitCard.Hint(function, texts)}", new ChooseFunctionAction(function), function == now)), close]);
            case Step.Answer when line is { Reason: FitReason.NoOppositeFace, BodyIdA: not null, BodyIdB: not null }:
                var touch = new FunctionTool.Choice(texts.Get("fit.touch-faces"), new TouchOppositeFacesAction());
                var need = $"{FitCard.Name(line.Function!, texts)}. {texts.Get("fit.not-verified")} {texts.Get("fit.why-no-opposite")}";
                return line.Opposite is { } found
                    ? new(need, [FitCard.With(texts.Get("fit.width"), FitCard.NameOf(line.BodyIdA, bodies, texts), FitCard.Length(found.WidthA)), FitCard.With(texts.Get("fit.width"), FitCard.NameOf(line.BodyIdB, bodies, texts), FitCard.Length(found.WidthB))],
                        [new(texts.Get("fit.use-faces"), new UseOppositeFacesAction()), touch, close])
                    : new(need, [texts.Get("fit.no-pair")], [touch, close]);
            case Step.Contacts:
                var contacts = Contacts();
                if (contacts.Count == 0)
                    return null;
                var lines = contacts.Select(contact => FitCard.Contact(contact, bodies, texts)).ToList();
                if (lines.Count > FunctionTool.MostLines)
                    lines = [.. lines.Take(FunctionTool.MostLines - 1), FitCard.With(texts.Get("gaps.more"), lines.Count - FunctionTool.MostLines + 1)];
                var taken = contacts.Count(contact => contact.Faces is not null);
                return new(texts.Get("gaps.rest-question"), lines,
                    taken == 0 ? [close] : [new(FitCard.With(texts.Get(taken == 1 ? "gaps.rest-one" : "gaps.rest-all"), taken), new RestContactsAction()), close]);
            default:
                return null;
        }
    }

    private IEnumerable<((double X, double Y, double Z) At, bool Fails)> MarksOf(FitLine? line)
    {
        if (_step == Step.Contacts)
            return Contacts().Select(contact => ((contact.Point.X, contact.Point.Y, contact.Point.Z), false));
        if (_step == Step.Wall)
            return Walls.Marks(_body!.Value);
        if (line?.OverlapPlace is { } place)
            return [(((place.MinX + place.MaxX) / 2, (place.MinY + place.MaxY) / 2, (place.MinZ + place.MaxZ) / 2), true)];
        return _touchedAt == _changes ? _touched.Select(at => (at, false)) : [];
    }

    // The two opposite faces go in the function, and its limits and its source stay.
    private string? Opposite(DatumReference a, DatumReference b, DocumentSession session, Func<Command, string?> send)
    {
        if (Fits(session).FirstOrDefault(fit => fit.Id == _shown.Fit) is not { } fit)
        {
            End();
            return null;
        }

        var command = new SetFitCommand { FitId = fit.Id, Function = fit.Function, Faces = Names(fit.FaceA, fit.FaceB, a, b), Minimum = fit.Minimum, Maximum = fit.Maximum, Source = fit.Source };
        if (send(command) is { } refused)
            return refused;
        _touched.Clear();
        _step = Step.Answer;
        return null;
    }

    private static IEnumerable<FitRecord> Fits(DocumentSession session)
        => session.Query<FitsInfo>(new GetFitsQuery()).GetAwaiter().GetResult().Result?.Fits.Select(entry => entry.Fit) ?? [];

    // One of the two pairs of the function, in each order.
    private static bool Same(FitRecord fit, DatumReference a, DatumReference b)
        => (fit.FaceA == a && fit.FaceB == b) || (fit.FaceA == b && fit.FaceB == a) || (fit.OppositeA == a && fit.OppositeB == b) || (fit.OppositeA == b && fit.OppositeB == a);

    // The field "faces" of the two commands.
    internal static string Names(params DatumReference?[] faces)
        => string.Join(",", faces.OfType<DatumReference>().Select(face => $"face:{face.FeatureId}:{face.Element}{(face.ItemId is { } item ? $":{item}" : "")}"));
}
