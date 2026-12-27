using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Models;
using Client.Core.Numeric;
using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;

namespace Client.App;

// Row B5.7 (TASK-0692): the card of the catch and the slider « Pencher la boîte ».
internal sealed partial class WindowDispatch
{
    internal CatchChecks Catch { get; } = new();

    // The drawing of the box and of its lid at the angle of the slider. The document does not change.
    internal sealed record Tilt(Guid Box, Guid Lid, (double X, double Y, double Z) Pivot, (double W, double X, double Y, double Z) Turn, Vector3 Shift);

    // The first question of a lid is a saved step, because the check reads a saved question (ADR-0814).
    private void AskCatch(Guid body)
    {
        EndArms();
        if (LidPlan.Read(_host.Session, body) is not { Refusal: null, Lid: { } lid, Opened: false } plan)
            return;
        if (CatchChecks.QuestionOf(_host.Session, plan) is null)
            _line.Text = SendLid([new AddStrengthCheckCommand { CommandId = Guid.NewGuid(), GroupId = Guid.NewGuid(), CheckName = WindowTexts.Say("catch.title"), Kind = StrengthCheckRecord.Catch, BodyId = lid, OtherBodyId = plan.Body }],
                "step.add-strength-check");
        if (_line.Text is null)
            Catch.Ask(plan.Box);
    }

    // The card, its line in the list of the checks and the band, while the box or its lid is in the hand. The answer is what to draw, or null.
    public Tilt? ShowCatch(WindowFrame pieces, long version, Camera camera, uint width, uint height, Func<Guid, Vector4?> boxOf)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(boxOf);
        if (Catch.Box is null)
            return null;
        Catch.Read(_host.Session, version);
        var tool = pieces.CatchTool;
        var closed = tool.Body is { } shown && shown == Selection && pieces.AnswerCard.Body != shown;
        if (closed || Selection is not { } body || Catch.Now is { } now && (now.Check is null || (body != now.Plan!.Body && body != now.Plan.Lid)))
        {
            if (tool.Body is { } old && pieces.AnswerCard.Body == old)
                pieces.AnswerCard.Close();
            pieces.CheckList.Asked = null;
            tool.Show(null, null);
            Catch.End();
            return null;
        }

        if (pieces.AnswerCard.Body != body)
            pieces.AnswerCard.Toggle(body);
        Catch.Card = CatchCard.Of(Catch, pieces.Texts);
        pieces.AnswerCard.Show(Catch.Card, boxOf(body));
        pieces.CheckList.Asked = new(CatchCard.SignOf(Catch), $"{Catch.Card.Title}. {Catch.Card.Sentence}", null);
        if (Catch.Now is not { Answer: { } answer, Plan: { Lid: { } lid } plan })
        {
            tool.Show(body, null);
            return null;
        }

        var asks = CatchCard.AsksFilling(answer);
        // A lid with clips goes straight up: a tilted box shows nothing of it.
        if (!asks && plan.Loaded?.Kind == CutForLidCommand.Clip)
        {
            tool.Show(body, null);
            return null;
        }

        var motion = asks ? null : CatchCard.At(answer, Catch.Tilt);
        var tilt = motion is { } moves && Catch.Tilt > 0 ? TiltOf(plan, lid, moves) : null;
        tool.Show(body, new(pieces.Texts.Get(asks ? "catch.how-filled" : motion switch { CatchCard.Motion.Stays => "catch.stays", CatchCard.Motion.Slides => "catch.out", _ => "catch.trembles" }),
            motion is null ? null : Catch.Tilt, asks, tilt is null ? null : PullOf(plan, tilt, camera, width, height)));
        return tilt;
    }

    // The box turns so that the lid points down at 90 degrees. A lid that slides out is drawn on its way, and a lid with no sure answer trembles.
    private Tilt? TiltOf(LidPlan plan, Guid lid, CatchCard.Motion motion)
    {
        if (_scene.BoxOf(plan.Body) is not var (min, max))
            return null;
        var (up, way) = plan.Ways;
        var half = Catch.Tilt * Math.PI / 360;
        var (sin, cos) = (Math.Sin(half), Math.Cos(half));
        var turn = (cos, ((up.Y * way.Z) - (up.Z * way.Y)) * sin, ((up.Z * way.X) - (up.X * way.Z)) * sin, ((up.X * way.Y) - (up.Y * way.X)) * sin);
        var far = motion switch { CatchCard.Motion.Slides => 0.6 * plan.Inside[plan.Along], CatchCard.Motion.Depends => Environment.TickCount64 / 60 % 2 == 0 ? 0.4 : -0.4, _ => 0 };
        var (x, y, z) = TurnHandle.Rotate(turn, (way.X * far, way.Y * far, way.Z * far));
        return new(plan.Body, lid, ((min.X + max.X) / 2, (min.Y + max.Y) / 2, (min.Z + max.Z) / 2), turn, new((float)x, (float)y, (float)z));
    }

    // The arrow from the middle of the lid, as long as the part of the weight that pulls the lid out.
    private (Vector2, Vector2)? PullOf(LidPlan plan, Tilt tilt, Camera camera, uint width, uint height)
    {
        if (_scene.BoxOf(tilt.Lid) is not var (min, max))
            return null;
        var (p, way) = (tilt.Pivot, plan.Ways.Out);
        var middle = TurnHandle.Rotate(tilt.Turn, (((min.X + max.X) / 2) - p.X, ((min.Y + max.Y) / 2) - p.Y, ((min.Z + max.Z) / 2) - p.Z));
        var at = (X: p.X + middle.X + tilt.Shift.X, Y: p.Y + middle.Y + tilt.Shift.Y, Z: p.Z + middle.Z + tilt.Shift.Z);
        var far = 0.7 * plan.Inside[plan.Along] * Math.Sin(Catch.Tilt * Math.PI / 180);
        var (x, y, z) = TurnHandle.Rotate(tilt.Turn, (way.X * far, way.Y * far, way.Z * far));
        return SketchOverlay.Segment(camera, width, height, at, (at.X + x, at.Y + y, at.Z + z));
    }

    // « Ajouter un cran »: the same change as the choice of the card of the lid, one step of Undo.
    private void AddCatch()
    {
        if (Catch.Now?.Plan is not { Loaded: { } loaded } plan)
            return;
        var choice = loaded with { Held = true };
        _line.Text = plan.Fault(choice) ?? SendLid(plan.Commands(choice, Guid.NewGuid()), "step.lid-set");
        if (_line.Text is null && LidPlan.Read(_host.Session, plan.Box) is { } next)
            _actions.Select(next.Body);
    }

    // The filling of the two parts of the catch: full, or a percent that the pad asks. The page « Fabriquer » gives each part its own.
    private void Fill(FillingAction filling)
    {
        if (Catch.Now is not { Plan: { Lid: { } lid } plan } now || now.Of(lid) is not { MaterialId: not null })
            return;
        if (!filling.Full && filling.Percent is null)
        {
            _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("catch.title"), "%", new PadField(WindowTexts.Say("catch.percent"), string.Empty)), values => new FillingAction(false, values[0]), NumberPad.Scope.Body);
            return;
        }

        var group = Guid.NewGuid();
        var wanted = filling.Full ? MakingRecord.Full : filling.Percent!.Value.ToString(CultureInfo.InvariantCulture);
        // The kernel refuses a command that changes nothing, and with it the whole group.
        SetBodyMaterialCommand[] commands = [.. new[] { lid, plan.Body }.Select(body => now.Of(body)).Where(making => making?.MaterialId is not null && making.Filling != wanted)
            .Select(making => new SetBodyMaterialCommand { CommandId = Guid.NewGuid(), GroupId = group, BodyId = making!.BodyId, MaterialId = making.MaterialId!.Value, Filling = wanted })];
        var refused = commands.Length == 0 ? null : SendLid(commands, "step.filling");
        if (filling.Full)
            _line.Text = refused;
        else
            _ui.Pieces.NumberPad.End(refused);
    }
}
