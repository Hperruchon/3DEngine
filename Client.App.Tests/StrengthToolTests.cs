using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Making;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S8.11 (TASK-1691, docs/design/sheets/resistance.md, B9): the card and the drawing of a whole part, with the mouse and by touch.
[Collection(DearImGui.Collection)]
public sealed class StrengthToolTests
{
    private const string TooLarge = "Pas vérifié. Le calcul de cette pièce demande plus de mémoire que cet appareil n’en donne.";

    private static ResultNumber N(string name, double value) => new(name, value, "MPa");

    private static ResultLine Line(string name, string? reason, params ResultNumber[] numbers) => new(name, Verdict.NotVerified, reason, numbers);

    private static CalculationRun Run(RunState state, CalculationAnswer? partial = null, CalculationAnswer? answer = null)
        => new(Guid.Empty, "CheckStrength", state, 0, 1, partial, answer is null ? null : new("CheckStrength", 1, null, "", default, answer), null, null, null);

    private static readonly ResultLine Bend = Line(StrengthWords.Bend, StrengthWords.NoLimit, N(StrengthWords.Movement, 0.5), N(StrengthWords.GridError, 0.1),
        N(StrengthWords.MovementHigh, 0.6), N(StrengthWords.Coarse, 0.3), N(StrengthWords.Middle, 0.4), N(StrengthWords.Fine, 0.5));

    // Each state of the card. No sentence says "good": each answer of the engine is "not verified" until row S8.14.
    public static TheoryData<string, bool, string, string[]> States => new()
    {
        { "waiting", false, "Calcul…", [] },
        { "one grid", false, "Calcul 2 sur 3.", [] },
        { "too large", false, TooLarge, [] },
        { "failed", false, "Pas vérifié. ", [] },
        { "stopped", false, "Pas vérifié. ", [] },
        { "motion", false, "Pas vérifié. ", ["Plie de 0,400 à 0,600 mm, pour une charge courte.", "Mouvement regardé à 10 instants seulement : l’effort peut être plus grand entre eux."] },
        { "stress", false, "Pas vérifié. ", ["Plie de 0,400 à 0,600 mm, pour une charge courte.", "Zone la plus chargée, où je sais lire : de 8,00 à 12,00 MPa."] },
        { "stress", true, "Pas vérifié. ", ["Calcul 1 : plie de 0,3 mm.", "Calcul 2 : plie de 0,4 mm.", "Calcul 3 : plie de 0,5 mm."] },
    };

    [Theory]
    [MemberData(nameof(States))]
    public void Each_State_Has_Its_Sentence(string state, bool detail, string sentence, string[] rows) => TestLanguage.In("fr", () =>
    {
        var run = state switch
        {
            "waiting" => Run(RunState.Waiting),
            "one grid" => Run(RunState.Running, partial: new([Line(StrengthWords.Bend, null, N(StrengthWords.GridsDone, 1))])),
            "motion" => Run(RunState.Done, answer: new([Bend, Line(StrengthWords.Stress, StrengthWords.OneInstant, N(StrengthWords.Instants, 10))])),
            "stress" => Run(RunState.Done, answer: new([Bend, Line(StrengthWords.Strength, StrengthWords.StrengthMissing,
                N(StrengthWords.StressWhereKnown, 10), N(StrengthWords.StressError, 2), N(StrengthWords.StressHigh, 12))])),
            "stopped" => Run(RunState.Stopped),
            _ => null,
        };
        ErrorDetail? refusal = state switch { "too large" => new(DiagnosticCodes.StrengthMemory, "x"), "failed" => new(DiagnosticCodes.StrengthInvalid, "x"), _ => null };
        var card = StrengthCard.Of(new LiveBody(Guid.NewGuid(), "box", "Bras", true), run, refusal, detail, WindowTexts.Of(CultureInfo.CurrentUICulture));
        Assert.StartsWith(sentence, card.Sentence.Replace('\u00a0', ' '), StringComparison.Ordinal);
        var shown = card.Rows.Select(row => row.Text.Replace('\u00a0', ' ')).ToList();
        var all = string.Join('\n', shown.Append(card.Sentence.Replace('\u00a0', ' ')));
        Assert.All(rows, row => Assert.Contains(row, all, StringComparison.Ordinal));
        Assert.InRange(shown.Count, 0, AnswerCard.MostRows);
        Assert.DoesNotContain("Bon", all, StringComparison.Ordinal);
    });

    // Two taps, the whole part, a point, the slider and « Détail ». Only the question goes to the document: no part of the drawing does.
    [VulkanImageFact]
    public void The_Drawing_Never_Goes_Into_The_Project() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        using var screen = new StartScreen(phone: true);
        var body = screen.Sent(new CreateBoxCommand { SizeX = 40, SizeY = 10, SizeZ = 5 }, "bodyId");
        var sheet = screen.Sent(new AddDataSheetCommand { Sheet = screen.Query<LibraryInfo>(new GetLibraryQuery()).Sheets.Single(one => one.Key == "pla-basic").Text }, "sheetId");
        screen.Send(new SetBodyMaterialCommand { BodyId = body, MaterialId = sheet, Filling = MakingRecord.Full });
        screen.Actions.Select(body);
        screen.Do(new AskBendingAction(body, 10));
        screen.Frames(2);
        screen.Tap(screen.Place(-15, 0, 2.5));
        screen.Tap(screen.Place(20, 0, 0));
        for (var turn = 0; turn < 400 && screen.Bending.Card?.Does is null; turn++)
        {
            Thread.Sleep(5);
            screen.Frames(1);
        }

        Assert.True("Toute la pièce" == screen.Bending.Card?.Does?.Label, screen.Bending.Card?.Sentence);
        var before = screen.Log().Count;
        screen.Do(new AskStrengthAction(body));
        screen.SettleStrength();
        var drawn = screen.Bending.Whole.Drawing!;
        Assert.Equal((body, 1.0), (drawn.Body, drawn.Factor));
        Assert.StartsWith("Pas vérifié.", screen.Bending.Card!.Sentence, StringComparison.Ordinal);

        screen.Do(new ExaggerateAction(20));
        screen.Tap(screen.Place(-15, -5, 0));
        screen.Do(new StrengthDetailAction());
        Assert.Contains(screen.Bending.Card!.Rows, row => row.Text.StartsWith("Calcul 3", StringComparison.Ordinal));
        Assert.Equal((20.0, before + 1), (screen.Bending.Whole.Drawing!.Factor, screen.Log().Count));
        screen.Picture(device, "strength");

        // The same question a second time adds nothing, and the end takes the drawing away.
        screen.Bending.End();
        Assert.Null(screen.Bending.Whole.Drawing);
        screen.Do(new AskBendingAction(body, 10));
        screen.Frames(2);
        Assert.Equal("Voir le calcul", screen.Bending.Card?.Does?.Label);
        screen.Do(new AskStrengthAction(body));
        screen.Frames(1);
        Assert.Equal(before + 1, screen.Log().Count);
        Assert.Single(screen.Query<StrengthChecksInfo>(new GetStrengthChecksQuery()).Checks);
        Assert.Equal(StrengthCheckRecord.Whole, screen.Query<StrengthChecksInfo>(new GetStrengthChecksQuery()).Checks[0].Check.Kind);
    });
}
