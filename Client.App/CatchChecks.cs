using Client.App.Ui;
using Design.Contracts;
using Design.Core.Commands;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Queries;

namespace Client.App;

// Row B5.7 (TASK-0692): the question "does the catch of the lid hold", a state of the client (ADR-0007). CheckCatch runs off the thread of the frame,
// and again after each change of the document. The card never keeps an answer of an older document.
internal sealed class CatchChecks
{
    // What one calculation read: the box and its lid, the saved question of the two parts, how each part is made, and the answer.
    internal sealed record Reading(LidPlan? Plan, Guid? Check, IReadOnlyList<BodyMaking> Made, CatchCheckInfo? Answer)
    {
        public BodyMaking? Of(Guid? body) => Made.FirstOrDefault(row => row.BodyId == body);
    }

    private (object Session, long Version)? _key;
    private Task<Reading>? _running;

    // The step of the box, which stays the same when the box or its lid changes. Null with no question.
    public Guid? Box { get; private set; }

    // The angle of the slider, in degrees.
    public float Tilt { get; private set; }

    // The reading of the present document, or null while it runs. Stopped is true for a calculation that ended with a fault.
    public Reading? Now { get; private set; }

    public bool Stopped { get; private set; }

    internal AnswerCard.Answer? Card { get; set; }

    public void Ask(Guid box) => (Box, _key, Now) = (box, null, null);

    public void Turn(float degrees) => Tilt = Math.Clamp(degrees, 0f, 180f);

    public void End() => (Box, Tilt, _key, _running, Now, Stopped, Card) = (null, 0, null, null, null, false, null);

    public void Read(DocumentSession session, long version)
    {
        if (Box is not { } box)
            return;
        if (_key != (session, version))
        {
            (Now, Stopped) = (null, false);
            // One calculation at a time: the next one starts when this one ends.
            if (_running is { IsCompleted: false })
                return;
            (_key, _running) = ((session, version), Task.Run(() => Of(session, box)));
        }

        if (Now is null && _running is { IsCompleted: true } done)
            (Now, Stopped) = (done.IsCompletedSuccessfully ? done.Result : null, !done.IsCompletedSuccessfully);
    }

    // The saved question of the lid and of the box, or null.
    public static Guid? QuestionOf(DocumentSession session, LidPlan plan)
        => session.Query<StrengthChecksInfo>(new GetStrengthChecksQuery()).GetAwaiter().GetResult().Result?.Checks
            .FirstOrDefault(row => row.Check.Kind == StrengthCheckRecord.Catch && row.LiveBodyId == plan.Lid && row.LiveOtherBodyId == plan.Body)?.Check.Id;

    private static Reading Of(DocumentSession session, Guid box)
    {
        if (LidPlan.Read(session, box) is not { Refusal: null, Lid: not null, Loaded.Kind: CutForLidCommand.Slide or CutForLidCommand.Clip } plan)
            return new(null, null, [], null);
        var made = session.Query<MakingInfo>(new GetMakingQuery()).GetAwaiter().GetResult().Result?.Bodies ?? [];
        if (QuestionOf(session, plan) is not { } check)
            return new(plan, null, made, null);
        var answer = session.Query<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = check }).GetAwaiter().GetResult();
        return new(plan, check, made, answer.Result ?? throw new InvalidOperationException("The check gave no answer."));
    }
}
