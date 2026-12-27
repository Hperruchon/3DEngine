using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Making;
using Design.Contracts.Strength;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B5.7 (TASK-0692, docs/design/sheets/resistance.md, A9): the card of the catch and the slider « Pencher la boîte », with the mouse and by touch.
[Collection(DearImGui.Collection)]
public sealed class CatchToolTests
{
    // Each state of the card: the catch, the filling of the lid (null = no material, "" = not known, "lid/box" for the two), the load, and the sentence. The numbers are those
    // of the cases of S4.6. A picture needs a card of graphics, so the last state has the only one here.
    [Theory]
    [InlineData(true, null, null, "Pas vérifié. Il manque la matière du couvercle.", "Choisir")]
    [InlineData(true, "full", "23", "Bon. Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois son poids.", null)]
    [InlineData(true, "", null, "Ça dépend : le remplissage décide. Dis comment tu imprimes la boîte et le couvercle.", null)]
    [InlineData(true, "20", null, "Pas vérifié. Je n’ai pas de mesure pour une pièce remplie à moins de 25 %.", null)]
    [InlineData(true, "full/5", null, "Pas vérifié. Je n’ai pas de mesure pour une pièce remplie à moins de 25 %.", null)]
    [InlineData(false, "full", null, "Refusé. Le couvercle glisse dès que tu penches la boîte de 7 à 21 degrés.", "Ajouter un cran")]
    public void Each_State_Has_Its_Sentence(bool held, string? filling, string? load, string sentence, string? does) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone: true);
        screen.Size(360, 640);
        Open(screen, held, filling, load);
        var card = screen.Catch.Card!;
        Assert.Equal((sentence, does), (card.Sentence.Replace('\u00a0', ' '), card.Does?.Label));
        Assert.InRange(card.Rows.Count, 1, 4);
        Assert.Equal(load is not null ? CheckList.Sign.Good : held ? CheckList.Sign.NotVerified : CheckList.Sign.Refused, CatchCard.SignOf(screen.Catch));
    });

    // Row B5.10: the clip has its forces on the same card, and a lid that goes straight up has no slider.
    [Fact]
    public void A_Clip_Has_Its_Forces_On_The_Card() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone: true);
        Open(screen, held: false, MakingRecord.Full, "10", CutForLidCommand.Clip);
        Assert.StartsWith("Ça dépend", screen.Catch.Card!.Sentence, StringComparison.Ordinal);
        Assert.Contains(screen.Catch.Card.Rows, row => row.Text.Replace('\u00a0', ' ') == "Bon. À la main : de 0,1 à 10,8 N pour ouvrir, de 0 à 12,1 N pour fermer.");
        Assert.Null(screen.Tilted);
    });

    // 24 g is more than the sure load, so the whole answer is not good. A change of the document takes the old answer away at once.
    [VulkanImageFact]
    public void A_Load_Over_The_Sure_One_Depends() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        using var screen = new StartScreen(phone: false);
        Open(screen, held: true, MakingRecord.Full, "24");
        screen.Picture(device, "catch-load");
        Assert.Contains(screen.Catch.Card!.Rows, row => row.Text.StartsWith("Ça dépend de ce qui appuie sur le couvercle. Sûr jusqu’à 23 g", StringComparison.Ordinal));
        Assert.Equal(CheckList.Sign.NotVerified, CatchCard.SignOf(screen.Catch));
        screen.Catch.Ask(screen.Catch.Box!.Value);
        screen.Frame();
        Assert.Equal("Calcul…", screen.Catch.Card!.Sentence);
    });

    // The slider turns the drawing only. With no catch the lid slides out, and the button adds a catch as one change.
    [VulkanImageFact]
    public void The_Slider_Tilts_The_Box() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        using var screen = new StartScreen(phone: true);
        Open(screen, held: false, MakingRecord.Full, null);
        var steps = screen.Log().Count;
        foreach (var (degrees, motion) in new[] { (5f, CatchCard.Motion.Stays), (12f, CatchCard.Motion.Depends), (40f, CatchCard.Motion.Slides), (175f, CatchCard.Motion.Stays) })
        {
            screen.Do(new TiltBoxAction(degrees));
            Assert.Equal(motion, CatchCard.At(screen.Catch.Now!.Answer!, screen.Catch.Tilt));
        }

        screen.Press(CatchTool.TiltItem);
        Assert.InRange(screen.Catch.Tilt, 80, 100);
        screen.Do(new TiltBoxAction(40));
        screen.Picture(device, "catch-tilt-slides");
        Assert.True(screen.Tilted!.Shift.Length() > 20);
        Assert.Equal(steps, screen.Log().Count);
        screen.Do(new AddCatchAction());
        screen.SettleCatch();
        screen.Do(new TiltBoxAction(180));
        screen.Picture(device, "catch-tilt-stays");
        Assert.Equal((CatchCard.Motion.Stays, 0f), (CatchCard.At(screen.Catch.Now!.Answer!, 180), screen.Tilted!.Shift.Length()));
        screen.Do(new UndoAction());
        screen.SettleCatch();
        Assert.Equal("Ajouter un cran", screen.Catch.Card?.Does?.Label);

        // The card closes: the drawing is straight again.
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Frames(2);
        Assert.Equal((null, null, null), (screen.Tilted, screen.Catch.Box, screen.Ui.Pieces.CatchTool.Rectangle));
    });

    // The filling decides: the two buttons take the place of the slider, and « Rempli à fond » gives the slider back.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Says_How_The_Lid_Is_Filled(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        Open(screen, held: true, "20", null);
        Assert.Null(screen.Ui.ItemRectangle(CatchTool.TiltItem));
        screen.Press(CatchTool.FillingItem);
        Assert.NotNull(screen.Ui.Pieces.NumberPad.Pad);
        screen.Do(new FillingAction(false, 40));
        screen.SettleCatch();
        Assert.NotNull(screen.Ui.ItemRectangle(CatchTool.TiltItem));
        Assert.StartsWith("Ça dépend", screen.Catch.Card!.Sentence, StringComparison.Ordinal);
        screen.Do(new UndoAction());
        screen.SettleCatch();
        screen.Press(CatchTool.FullItem);
        screen.SettleCatch();
        Assert.StartsWith("Bon.", screen.Catch.Card!.Sentence, StringComparison.Ordinal);
        Assert.NotNull(screen.Ui.ItemRectangle(CatchTool.TiltItem));
    });

    // A calculation that ends with a fault is never good.
    [Fact]
    public void A_Stopped_Calculation_Is_Not_Verified()
    {
        var asked = new CatchChecks();
        asked.Ask(Guid.NewGuid());
        Assert.True(SpinWait.SpinUntil(() =>
        {
            asked.Read(null!, 1);
            return asked.Stopped;
        }, TimeSpan.FromSeconds(5)));
        Assert.Equal(CheckList.Sign.NotVerified, CatchCard.SignOf(asked));
        var sentence = CatchCard.Of(asked, WindowTexts.Of(System.Globalization.CultureInfo.GetCultureInfo("fr"))).Sentence;
        Assert.StartsWith("Pas vérifié.", sentence, StringComparison.Ordinal);
    }

    // The box 100 x 60 x 30 of the cases with its lid, in PLA, then the button « Le cran tient-il ? » of the card of the lid.
    private static void Open(StartScreen screen, bool held, string? filling, string? load, string kind = CutForLidCommand.Slide)
    {
        var box = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId");
        screen.Actions.Select(screen.Sent(new HollowBodyCommand { BodyId = box, Thickness = 2.4, OpenFaces = "+z", Keep = HollowBodyCommand.Inside }, "bodyId"));
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        screen.SettleLid();
        var plan = LidPlan.Read(screen.Session, screen.Actions.Selection!.Value)!;
        screen.Do(new LidChoiceAction(plan.As(plan.Start with { Held = held }, kind), Make: true));
        plan = LidPlan.Read(screen.Session, box)!;
        if (filling is not null)
        {
            var sheet = screen.Sent(new AddDataSheetCommand { Sheet = screen.Query<LibraryInfo>(new GetLibraryQuery()).Sheets.Single(one => one.Key == "pla-basic").Text }, "sheetId");
            screen.Send(new SetBodyMaterialCommand { BodyId = plan.Lid!.Value, MaterialId = sheet, Filling = filling.Length == 0 ? null : filling.Split('/')[0] });
            screen.Send(new SetBodyMaterialCommand { BodyId = plan.Body, MaterialId = sheet, Filling = filling.Contains('/', StringComparison.Ordinal) ? filling.Split('/')[1] : MakingRecord.Full });
        }

        if (load is not null)
            screen.Send(new AddStrengthCheckCommand { CheckName = "Cran", Kind = StrengthCheckRecord.Catch, BodyId = plan.Lid!.Value, OtherBodyId = plan.Body, ContentsMass = load });
        screen.Do(new CatchAction(plan.Body));
        screen.SettleCatch();
    }
}
