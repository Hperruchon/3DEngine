using System.Globalization;
using System.Text.Json;
using Client.App.Ui;
using Client.Core.Picking;
using Design.Contracts.Sketch;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row S8.11 (TASK-1691): « Toute la pièce », the second stage of the question « Ça tient ? ». The two taps of the first stage give the held face and the
// force of a question that the document keeps.
internal sealed partial class BendingChecks
{
    private (DocumentSession Session, int? Version, Guid Body, Guid? Check)? _known;

    public StrengthChecks Whole { get; } = new();

    // The command that asks the question of the two taps, or the reason why there is none.
    public (AddStrengthCheckCommand? Command, string? Refused) WholeQuestion(Func<PickHit, DatumReference?> faceAt)
    {
        if (_asked is not { } asked || _pushed is not { } push || _held is not { } held || _face is not { } face)
            return (null, null);
        if (faceAt(push) is not { } pushed)
            return (null, WindowTexts.Say("strength.no-face"));
        var way = Way(push.Normal, held.Normal);
        // The addition removes the sign of a zero.
        string Newton(double part) => (Math.Round(part * _forceN, 6) + 0.0).ToString("0.######", CultureInfo.InvariantCulture);
        return (new AddStrengthCheckCommand
        {
            CommandId = Guid.NewGuid(), GroupId = Guid.NewGuid(), CheckName = WindowTexts.Say("strength.whole"), Kind = StrengthCheckRecord.Whole, BodyId = asked.Body,
            HeldFaces = JsonSerializer.Serialize(new[] { new { face = Face(face), kind = "fixed" } }),
            Forces = JsonSerializer.Serialize(new[] { new { face = Face(pushed), x = Newton(way.X), y = Newton(way.Y), z = Newton(way.Z) } }),
        }, null);
    }

    // The question of the document about this body with the same faces and forces, or its last one.
    public static StrengthCheckRecord? WholeOf(DocumentSession session, Guid body, AddStrengthCheckCommand? same = null)
        => session.Query<StrengthChecksInfo>(new GetStrengthChecksQuery()).GetAwaiter().GetResult().Result?.Checks
            .LastOrDefault(one => one.LiveBodyId == body && one.Check.Kind == StrengthCheckRecord.Whole
                && (same is null || (one.Check.MotionId is null && one.Check.HeldFaces == same.HeldFaces && one.Check.Forces == same.Forces)))?.Check;

    // The button of the first stage: ask about the whole part after the two taps, or see the question that the document already has.
    private AnswerCard.Answer WithWhole(AnswerCard.Answer card, DocumentSession session, int? version, Guid body, bool answered)
    {
        if (_known is not { } known || (known.Session, known.Version, known.Body) != (session, version, body))
            _known = known = (session, version, body, WholeOf(session, body)?.Id);
        return answered ? card with { Does = (WindowTexts.Say("strength.whole"), new AskStrengthAction(body)) }
            : _face is null && known.Check is not null ? card with { Does = (WindowTexts.Say("strength.see"), new AskStrengthAction(body)) }
            : card;
    }

    private static Dictionary<string, string> Face(DatumReference face)
    {
        var named = new Dictionary<string, string> { ["featureId"] = face.FeatureId.ToString(), ["element"] = face.Element };
        if (face.ItemId is { } item)
            named["itemId"] = item.ToString();
        return named;
    }
}
