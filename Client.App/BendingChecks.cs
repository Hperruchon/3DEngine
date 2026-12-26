using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// ADR-0803 item 10 (row S4.1, TASK-1617): the question "does it hold" of a person, a state of the client (ADR-0007). It starts with a force. The
// next tap gives the place that the force pushes, and the tap after it gives the face that holds the part. Then CheckBending runs off the thread
// of the frame, and again after each change of the document. The card never keeps an answer of an older document.
internal sealed partial class BendingChecks
{
    private (Guid Body, BodyPlacement Place)? _asked;
    private double _forceN = 10;
    private PickHit? _pushed, _held;
    private DatumReference? _face;

    // The last answer says that one of the two places is wrong, so the next tap gives this place again.
    private bool _pushAgain, _heldAgain;

    // The question of the last calculation, and its answer when it ended.
    private (object Session, int? Version, double ForceN, DatumReference Face)? _key;
    private Task<QueryResult<BendingInfo>>? _reading;

    private static readonly QueryResult<BendingInfo> Stopped = new(string.Empty, 0, null, [], new ErrorDetail(DiagnosticCodes.RunFailed, string.Empty), 0);

    // For a test: the number of calculations that started, and the card of the last frame.
    internal int Computed { get; private set; }

    internal AnswerCard.Answer? Card { get; private set; }

    // A new force for the same body keeps the two places.
    public void Ask(Guid body, double forceN, BodyPlacement place)
    {
        if (_asked?.Body != body)
            End();
        (_asked, _forceN) = ((body, place), forceN);
    }

    public void End()
    {
        (_asked, _pushed, _held, _face, _key, _reading, _pushAgain, _heldAgain) = (null, null, null, null, null, null, false, false);
        Whole.End();
    }

    // The next tap on the part is for the question. The arrows that move the part do not show then: one of them would take the tap.
    public bool WaitsForATap => _asked is not null && (Whole.Check is null ? _face is null || _pushAgain || _heldAgain : Whole.Drawing is not null);

    // True when the question takes the intent: a tap to select gives the tap. The key Escape gives null and ends the question.
    public bool Take(Intent intent, out SelectIntent? tap)
    {
        ArgumentNullException.ThrowIfNull(intent);
        tap = intent as SelectIntent;
        if (_asked is not null && intent is CancelIntent { ByKey: true })
        {
            End();
            return true;
        }

        return tap is not null && WaitsForATap;
    }

    // One of the two places, or the text of the message for a tap that gives none.
    public string? Tap(PickHit? hit, Func<PickHit, DatumReference?> faceAt)
    {
        ArgumentNullException.ThrowIfNull(faceAt);
        if (hit is not { } on || on.Id != _asked?.Body)
            return WindowTexts.Say("strength.other-part");
        if (_pushed is null || _pushAgain)
            _pushed = on;
        else if (faceAt(on) is { } face)
            (_held, _face) = (on, face);
        else
            return WindowTexts.Say("strength.no-face");
        (_key, _pushAgain, _heldAgain) = (null, false, false);
        return null;
    }

    // The frame of the window: the answer on the card, and the marks on the part. The question ends when its card closes, or when its body moves.
    public void Show(WindowFrame pieces, DocumentSession session, int? version, LiveBody? body, BodyPlacement place, Camera camera, uint width, uint height, Vector4? part)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(session);
        if (_asked is { } asked && (body?.Id != asked.Body || place != asked.Place || (pieces.BendingTool.Body == asked.Body && pieces.AnswerCard.Body != asked.Body)))
            End();
        pieces.CheckList.Asked = null;
        pieces.StrengthTool.Show(null);
        if (_asked is null || body is null)
        {
            // The card of this question closes with it.
            if (pieces.BendingTool.Body is { } old && pieces.AnswerCard.Body == old)
                pieces.AnswerCard.Close();
            pieces.BendingTool.Show(null, _forceN, null);
            Card = null;
            return;
        }

        if (pieces.AnswerCard.Body != body.Id)
            pieces.AnswerCard.Toggle(body.Id);
        // Row S8.11 (TASK-1691): the whole part takes the card.
        if (Whole.Check is not null)
        {
            Card = Whole.Show(pieces, session, version, body);
            pieces.AnswerCard.Show(Card, part);
            pieces.CheckList.Asked = new(CheckList.Sign.NotVerified, $"{Card.Title}. {Card.Sentence}", null);
            pieces.BendingTool.Show(body.Id, _forceN, null);
            return;
        }

        var answer = Read(session, version, body.Id);
        var reason = BendingCard.First(answer?.Result);
        (_pushAgain, _heldAgain) = (reason is BendingWords.OffPart or BendingWords.AlongBar, reason is BendingWords.RoundFace or BendingWords.NotOnFace);
        Card = BendingCard.Of(body, _pushed is not null, _face is not null, _forceN, answer, pieces.Texts);
        if (Card is { } first)
            Card = WithWhole(first, session, version, body.Id, answer?.Result is not null);
        pieces.AnswerCard.Show(Card, part);
        // Row B2.9 (TASK-0676): an open answer is a line of the list of the checks too, so « Bilan » never says more than the card.
        if (Card is { } card && _face is not null)
            pieces.CheckList.Asked = new(answer?.Result?.Verdict == Verdicts.Token(Verdict.Good) ? CheckList.Sign.Good : answer?.Result?.Verdict == Verdicts.Token(Verdict.Refused) ? CheckList.Sign.Refused : CheckList.Sign.NotVerified, $"{card.Title}. {card.Sentence}", null);
        pieces.BendingTool.Show(body.Id, _forceN, MarksOf(answer?.Result?.Bar, camera, width, height));
    }

    private QueryResult<BendingInfo>? Read(DocumentSession session, int? version, Guid body)
    {
        if (_pushed is not { } push || _held is not { } held || _face is not { } face)
            return null;
        if (_key != (session, version, _forceN, face))
        {
            // One calculation at a time: the next one starts when this one ends.
            if (_reading is { IsCompleted: false })
                return null;
            var way = Way(push.Normal, held.Normal);
            var query = new CheckBendingQuery
            {
                BodyId = body, HeldFeatureId = face.FeatureId, HeldElement = face.Element, HeldItemId = face.ItemId,
                X = push.Point.X, Y = push.Point.Y, Z = push.Point.Z, Dx = way.X, Dy = way.Y, Dz = way.Z, Middle = true, ForceLow = _forceN, ForceHigh = _forceN,
            };
            (_key, _reading) = ((session, version, _forceN, face), Task.Run(() => session.Query<BendingInfo>(query)));
            Computed++;
        }

        // A calculation that stops with a fault gives no answer, and the card says so.
        return _reading is not { IsCompleted: true } done ? null
            : done.IsCompletedSuccessfully ? done.Result : Stopped;
    }

    // A finger pushes a face straight in. The part of the push along the line to the held face does not bend the bar.
    private static (double X, double Y, double Z) Way((double X, double Y, double Z) face, (double X, double Y, double Z) held)
    {
        var along = (face.X * held.X) + (face.Y * held.Y) + (face.Z * held.Z);
        var part = along * along > 0.96 ? 0 : along;
        return ((part * held.X) - face.X, (part * held.Y) - face.Y, (part * held.Z) - face.Z);
    }

    // The arrow is as long on the part as one tenth of the height of the display.
    private BendingTool.Marks? MarksOf(BendingBar? bar, Camera camera, uint width, uint height)
    {
        if (_pushed is not { } push)
            return null;
        var at = bar is null ? push.Point : (bar.Force.X, bar.Force.Y, bar.Force.Z);
        var held = bar?.Held;
        (Vector2, Vector2)? Line((double X, double Y, double Z) to) => SketchOverlay.Segment(camera, width, height, at, to);
        var (n, arrow) = (push.Normal, default((Vector2 A, Vector2 B)?));
        if (Line((at.X + n.X, at.Y + n.Y, at.Z + n.Z)) is { } unit)
        {
            var one = Math.Max(Vector2.Distance(unit.Item1, unit.Item2), 0.001f);
            var long1 = Math.Min(height / 10f / one, 1000f);
            arrow = Line((at.X + (n.X * long1), at.Y + (n.Y * long1), at.Z + (n.Z * long1)));
        }

        return new(arrow is { } shown ? (shown.B, shown.A) : null, held is null ? null : Line((held.X, held.Y, held.Z)));
    }
}
