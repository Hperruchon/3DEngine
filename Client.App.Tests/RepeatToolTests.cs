using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Contracts.Requirements;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B6.4 (TASK-0689): the card of the repeat, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class RepeatToolTests
{
    // Made by touch, followed by a new size, and changed by a tap on a rib.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Row_Is_Made_Followed_And_Changed(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone);
        var steps = screen.Log().Count;
        Assert.Equal("11 nervures, 7,8 mm entre deux.", Said(screen));
        Assert.True(screen.Ui.Pieces.RepeatTool.Drawn > 6);
        AssertCard(screen);
        Number(screen, RepeatField.Pitch, "20");
        Assert.Equal("6 nervures, 17,6 mm entre deux.", Said(screen));
        Tap(screen, "Plus");
        AssertCard(screen);
        Assert.Equal(steps, screen.Log().Count);
        Tap(screen, "Créer");
        Assert.Equal(("6 nervures posées.", steps + 1), (screen.Line.Text, screen.Log().Count));
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);

        screen.Do(new SetBoxSizeAction(screen.Log().OfType<CreateBoxCommand>().Single().CommandId, 140, 60, 30));
        Assert.Equal("La rangée a suivi la nouvelle taille : 8 au lieu de 6.", screen.Line.Text?.Replace('\u00a0', ' '));

        var rib = screen.Query<FacesInfo>(new GetFacesQuery { BodyId = screen.Actions.Selection!.Value }).Faces.First(face => RepeatTrial.IsTop(face));
        screen.Tap(screen.Place(rib.Point.X, rib.Point.Y, rib.Point.Z));
        Settle(screen);
        Assert.Contains(Labels(screen), label => label == "Changer");
        Number(screen, RepeatField.Width, "3");
        Tap(screen, "Changer");
        Assert.Equal(3, Assert.IsType<SetRepeatCommand>(screen.Log()[^1]).Width);
    });

    // Each state of the sheet that a choice gives. A refusal takes « Créer » away.
    [Fact]
    public void Each_Choice_Has_Its_State() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(false);
        var given = new RepeatChoice();
        var log = screen.Log().Count;
        foreach (var (choice, line, makes) in new[]
        {
            (given with { Pitch = 300 }, "1 nervure au milieu : la place manque pour deux.", true),
            (given with { Mode = RepeatShapeCommand.FixedCount, Count = 4, Turned = true }, "4 nervures, 17,33 mm entre deux.", true),
            (given with { Mode = RepeatShapeCommand.FixedCount, Count = 60 }, "Refusé : 60 copies se toucheraient. Il y a la place pour 49.", false),
            (given with { Pitch = 2 }, "Refusé : l’espacement doit être plus grand que la largeur.", false),
            (given with { Margin = 49.5 }, "Refusé : il faut au moins 2 mm de place, il y en a 1.", false),
            (given with { Mode = RepeatShapeCommand.FixedCount, Count = 1001 }, "Refusé : 1000 copies au plus.", false),
        })
        {
            screen.Do(new RepeatChoiceAction(choice));
            Settle(screen);
            Assert.Equal((line, makes), (Said(screen), Labels(screen).Contains("Créer")));
        }

        // A change of the document asks again, and a stopped calculation is not checked.
        screen.Do(new RepeatChoiceAction(given));
        Settle(screen);
        screen.Do(new RepeatButtonAction(RepeatButton.Stop), new RepeatChoiceAction(given with { Pitch = 12 }));
        screen.Do(new RepeatButtonAction(RepeatButton.Stop));
        screen.Frames(2);
        Assert.StartsWith("Pas vérifié", Said(screen));
        screen.Key(Client.Core.Input.InputKey.Escape);
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);
        Assert.Equal(log, screen.Log().Count);
    });

    // Row B6.5: a groove says its wall, a hole says that it goes through, and a grid takes copies out with a tap.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Groove_A_Hole_And_A_Grid_Are_Made(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone);
        screen.Sent(new AddRequirementCommand { Text = "Paroi", Value = 1.2, Unit = "mm", Status = RequirementRecord.Measured, Measure = RequirementRecord.Wall, Source = "Essai" }, "requirementId");
        foreach (var (choice, line) in new[]
        {
            (Four with { Shape = RepeatShapeCommand.Groove }, "4 rainures, 30,67 mm entre deux.\nParoi la plus mince : 28 mm."),
            (Four with { Shape = RepeatShapeCommand.Groove, Height = 29.5 }, "4 rainures, 30,67 mm entre deux.\nAttention : il reste 0,5 mm de paroi, la limite est 1,2 mm."),
            (Four with { Shape = RepeatShapeCommand.Groove, Height = 28.804 }, "4 rainures, 30,67 mm entre deux.\nAttention : il reste 1,19 mm de paroi, la limite est 1,2 mm."),
            (Four with { Shape = RepeatShapeCommand.Groove, Height = 30 }, "Refusé : la rainure traverse la paroi."),
            (Four with { Shape = RepeatShapeCommand.Hole, Height = 31 }, "Refusé : la forme sort par un côté de la pièce. Donne une marge plus grande."),
            (Four with { Shape = RepeatShapeCommand.Hole, Margin = 5, Low = 5, High = 5 }, "Refusé : le trou ne traverse pas la paroi, ou il va trop loin. Change la profondeur."),
            (Four with { Shape = RepeatShapeCommand.Hole, Height = 31, Margin = 5, Low = 5, High = 5 }, "4 trous, 27,33 mm entre deux."),
            (Four with { Skip = "0,1,2,3" }, "Refusé : une copie au moins doit rester."),
            (Grid, "52 trous : grille de 13 sur 4.\nTouche une copie pour l’enlever."),
        })
        {
            screen.Do(new RepeatChoiceAction(choice));
            Settle(screen);
            Assert.Equal(line, Said(screen));
            AssertCard(screen);
        }

        // The first and the last copy of the grid go out, each with a tap on its place.
        foreach (var (x, y) in new[] { (-44, -24), (44, 24) })
        {
            screen.Tap(screen.Place(x, y, 15));
            Settle(screen);
        }

        Assert.StartsWith("50 trous : grille de 13 sur 4.", Said(screen));
        AssertCard(screen);
        Tap(screen, "Créer");
        Assert.Equal("50 trous posés.", screen.Line.Text);
        var made = Assert.IsType<RepeatShapeCommand>(screen.Log()[^1]);
        Assert.Equal((RepeatShapeCommand.Hole, 13L, 4L), (made.Shape, made.Count, made.Count2));

        // The made grid opens with its choices, and the copies come back.
        var side = screen.Query<FacesInfo>(new GetFacesQuery { BodyId = screen.Actions.Selection!.Value }).Faces.First(face => face.Reference.Element == "r6/1/side-a");
        screen.Do(new RepeatAction(screen.Actions.Selection!.Value, side.Reference.FeatureId));
        Settle(screen);
        Tap(screen, "Remettre");
        Tap(screen, "Changer");
        var changed = Assert.IsType<SetRepeatCommand>(screen.Log()[^1]);
        Assert.Equal((RepeatShapeCommand.Hole, 4L, null), (changed.Shape, changed.Count2, changed.Skip));
        Assert.Equal("52 trous posés.", screen.Line.Text);
    });

    // A drawn wall below the limit warns, also when a round face leaves the word undecided. A wall with no complete measure is not shown.
    [Theory]
    [InlineData(1.19, LimitCheck.Undecided, true, "Attention : il reste 1,19 mm de paroi, la limite est 1,2 mm.")]
    [InlineData(1.21, LimitCheck.Undecided, true, "Paroi la plus mince : 1,21 mm.")]
    [InlineData(1.21, LimitCheck.Undecided, false, "Paroi pas vérifiée.")]
    public void The_Wall_Of_A_Groove_Warns_Below_The_Limit(double wall, string outcome, bool complete, string line) => TestLanguage.In("fr", () =>
    {
        var body = Guid.NewGuid();
        var check = new LimitCheck(Guid.NewGuid(), LimitCheck.Wall, 1.2, outcome, [new LimitItem(body, null, wall, outcome, true)], CheckBasis.DependsOnData);
        var answer = new WallsAndGapsInfo([body], [new WallMeasure(body, wall, null, null, complete, true)], null, 0, CheckBasis.DependsOnData, [check]);
        Assert.Equal(line, RepeatCopies.Wall(answer, body).Replace('\u00a0', ' '));
    });

    // A tap on a side of the part, in line with a rib, moves the row there and takes no copy out. A tap on the same face keeps the answer.
    [Fact]
    public void A_Tap_On_Another_Face_Takes_No_Copy_Out() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(false);
        screen.Do(new RepeatChoiceAction(Four));
        Settle(screen);
        var said = Said(screen);
        screen.Tap(screen.Place(0, 0, 15));
        Settle(screen);
        Assert.Equal(said, Said(screen));
        screen.Tap(screen.Place(-16.33, 30, 0));
        Settle(screen);
        Tap(screen, "Créer");
        var made = Assert.IsType<RepeatShapeCommand>(screen.Log()[^1]);
        Assert.Equal(("+y", null), (made.Element, made.Skip));
    });

    [Fact]
    public void A_Curved_Face_Takes_No_Row() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        screen.Actions.Select(screen.Sent(new CreateCylinderCommand { Radius = 40, Height = 60 }, "bodyId"));
        screen.Do(new RepeatAction(screen.Actions.Selection!.Value));
        Assert.Equal("Touche une face plate.", screen.Line.Text?.Replace('\u00a0', ' '));
        screen.Tap(screen.Place(28.28, -28.28, 0));
        Assert.Equal("Refusé : cette face est courbe. Choisis une face plate.", screen.Line.Text?.Replace('\u00a0', ' '));
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);
    });

    [VulkanImageFact]
    public void The_Card_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (phone, small) in new[] { (false, false), (true, false), (true, true) })
        {
            using var screen = Open(phone);
            if (small)
                screen.Size(360, 640);
            var given = new RepeatChoice();
            foreach (var (name, choice) in new[]
            {
                ("repeat-ready", given), ("repeat-turned", given with { Turned = true, Pitch = 5 }), ("repeat-one", given with { Pitch = 300 }),
                ("repeat-refused", given with { Mode = RepeatShapeCommand.FixedCount, Count = 60 }),
                ("repeat-groove", Four with { Shape = RepeatShapeCommand.Groove, Width = 4, Height = 10 }), ("repeat-grid", Grid with { Width = 4, Skip = "0:0,12:3" }),
            })
            {
                screen.Do(new RepeatChoiceAction(choice));
                Settle(screen);
                screen.Picture(device, name);
            }

            screen.Do(new RepeatChoiceAction(given with { Mode = RepeatShapeCommand.Fixed }));
            Settle(screen);
            Tap(screen, "Plus");
            screen.Picture(device, "repeat-more");
            screen.Do(new RepeatChoiceAction(given));
            Settle(screen);
            Tap(screen, "Créer");
            screen.Picture(device, "repeat-made");
        }
    });

    private static readonly RepeatChoice Four = new() { Mode = RepeatShapeCommand.FixedCount, Count = 4 };
    private static readonly RepeatChoice Grid = Four with { Shape = RepeatShapeCommand.Hole, Height = 31, Margin = 5, Count = 13, Grid = true, Count2 = 4 };

    private static StartScreen Open(bool phone)
    {
        var screen = new StartScreen(phone);
        screen.Actions.Select(screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 }, "bodyId"));
        screen.Do(new RepeatAction(screen.Actions.Selection!.Value));
        Assert.Equal(WindowTexts.Say("repeat.armed"), screen.Line.Text);
        screen.Tap(screen.Place(20, 10, 15));
        Settle(screen);
        return screen;
    }

    private static void Settle(StartScreen screen) => screen.SettleRepeat();

    private static string Said(StartScreen screen) => string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines).Replace('\u00a0', ' ');

    private static IReadOnlyList<string> Labels(StartScreen screen) => screen.Ui.Pieces.FunctionTool.Choices;

    private static void Tap(StartScreen screen, string label)
    {
        screen.Frames(3);
        screen.Press(FunctionTool.Item(Labels(screen).Select((text, i) => (text, i)).First(one => one.text.StartsWith(label, StringComparison.Ordinal)).i));
        Settle(screen);
    }

    private static void Number(StartScreen screen, RepeatField field, string value)
    {
        Tap(screen, RepeatArm.Name(field));
        screen.Press(NumberPad.Item("Clear"));
        foreach (var key in value)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        Settle(screen);
    }

    private static void AssertCard(StartScreen screen)
    {
        var card = screen.Ui.Pieces.FunctionTool.Rectangle!.Value;
        Assert.True(card.X >= 0 && card.Y >= 0 && card.Z <= screen.Width && card.W <= screen.Height, card.ToString());
        for (var i = 0; i < Labels(screen).Count; i++)
        {
            var item = screen.Ui.ItemRectangle(FunctionTool.Item(i))!.Value;
            Assert.True(item.W <= card.W && item.Z <= card.Z && item.W - item.Y >= screen.Ui.LeastControlHeight - 1, $"{Labels(screen)[i]} {item} in {card}");
        }
    }
}
