using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Requirements;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B7.7 (TASK-0687, sheet 7.11): the page « Fabriquer » with a box and its lid, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class MakingPageTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Page_Says_Each_State_Of_A_Part_And_Gives_The_Files(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        screen.Frames(3);
        screen.Press(StartSheet.LidItem);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Ui.Pieces.PartsList.Open = true;
        Settle(screen);

        // No process: no part has a good word, and the card asks for the choice.
        Assert.Equal([("Boîte", null, "Pas vérifié"), ("Couvercle", null, "Pas vérifié")], Parts(screen));
        var (box, lid) = (screen.Live[0].Id, screen.Live[1].Id);
        Why(screen, box);
        Assert.StartsWith("Choisis comment tu fabriques", screen.Card!.Sentence, StringComparison.Ordinal);

        // The choice brings the sheet of the library one time. One choice is one step.
        Choose(screen, box, MakingPage.ProcessItem, "measured-print");
        Choose(screen, lid, MakingPage.ProcessItem, "measured-print");
        Choose(screen, lid, MakingPage.MaterialItem, "pla-basic");
        Assert.Equal(2, screen.Log().OfType<AddDataSheetCommand>().Count());
        screen.Do(new UndoAction());
        Settle(screen);
        Assert.Equal(["Impression avec ta mesure", "Impression avec ta mesure"], Parts(screen).Select(part => part.Process));
        Assert.Null(screen.Page.Parts[1].Material);

        // This sheet has no measure yet, so the word names what is missing and is not good.
        Why(screen, lid);
        Assert.Equal("Pas vérifié. Calculé, pas mesuré.", screen.Card!.Sentence);
        Assert.Contains(screen.Card.Rows, row => row.Text.Contains("Il manque", StringComparison.Ordinal));

        Choose(screen, box, MakingPage.ProcessItem, "desktop-print");
        Choose(screen, lid, MakingPage.ProcessItem, "bought");
        Assert.Equal("Acheté", Parts(screen)[1].Process);

        // The files: the folder comes from the dialog, and a new size makes them old.
        Open(screen);
        screen.Press(MakingPage.FilesItem);
        Until(screen, () => screen.NextFiles() is var _ && screen.Dialogs.Contains(DialogPurpose.ExportMake));
        var folder = Directory.CreateTempSubdirectory("b77").FullName;
        Assert.Null(screen.Chosen(phone ? Path.Combine(folder, "Boîte.zip") : folder, DialogPurpose.ExportMake).Refusal);
        Assert.NotEmpty(Directory.GetFiles(folder));
        Directory.Delete(folder, recursive: true);
        screen.Do(new SetBoxSizeAction(LidPlan.Read(screen.Session, box)!.Box, 140, 80, 45));
        Until(screen, () => screen.Page.Parts[0].Stale);
        Settle(screen);
    });

    // Row B8.4 (ADR-0869): the lip that hangs becomes slanted from its line in one step, and then nothing hangs. The lid stays the same part.
    [Fact]
    public void The_Lip_That_Hangs_Is_Slanted_From_Its_Card() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone: false);
        screen.Frames(3);
        screen.Press(StartSheet.LidItem);
        var (box, lid) = (screen.Live[0].Id, screen.Live[1].Id);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        foreach (var part in new[] { box, lid })
        {
            Choose(screen, part, MakingPage.ProcessItem, "desktop-print");
            Choose(screen, part, MakingPage.MaterialItem, "pla-basic");
        }

        Why(screen, lid);
        Assert.Null(screen.Card!.Does);
        Why(screen, box);
        Assert.Contains(screen.Card!.Rows, row => row.Text.Contains("dans le vide", StringComparison.Ordinal));
        Assert.Equal("Mettre la lèvre en biais", screen.Card.Does?.Label);

        screen.Do(screen.Card.Does!.Value.Action);
        Assert.Null(screen.Line.Text);
        Settle(screen);
        var plan = LidPlan.Read(screen.Session, box)!;
        Assert.Equal((lid, 1.4, plan.Loaded!.Groove + 0.1), (plan.Lid!.Value, plan.Loaded.Lip, plan.Loaded.LipRise!.Value));
        Assert.Null(plan.Slanted);

        Why(screen, box);
        Until(screen, () => screen.Card!.Rows.Count > 0);
        Assert.Null(screen.Card!.Does);
        Assert.DoesNotContain(screen.Card.Rows, row => row.Text.Contains("dans le vide", StringComparison.Ordinal));
        Assert.Contains(screen.Card.Rows, row => row.Text.Contains("Ce sera bon si ton imprimante tient la classe IT9, avec des couches de 0,08 mm.", StringComparison.Ordinal));

        screen.Do(new UndoAction());
        Assert.Null(LidPlan.Read(screen.Session, box)!.Loaded!.LipRise);
    });

    // P0.547: a number that is not possible changes nothing, and a new limit takes the place of the old one of the part alone.
    [Fact]
    public void A_Typed_Value_Is_Possible_Or_Changes_Nothing() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        screen.Frames(3);
        screen.Press(StartSheet.LidItem);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Ui.Pieces.PartsList.Open = true;
        Settle(screen);
        var (box, lid) = (screen.Live[0].Id, screen.Live[1].Id);
        Choose(screen, box, MakingPage.MaterialItem, "pla-basic");
        Choose(screen, box, MakingPage.ProcessItem, "desktop-print");
        IEnumerable<string?> Fields(Guid part) => [.. screen.Page.Parts.Single(line => line.Id == part).Fields.Select(field => field.Value)];
        void Set(Guid part, string key, params double[] values)
        {
            screen.Do(new SetMakingAction(part, key, values));
            Settle(screen);
        }

        foreach (var (key, values) in new (string, double[])[] { ("filling", [0]), ("filling", [101]), ("plate", [256, 0, 250]), ("corner", [-1, 28]), ("wall", [0]), ("gap", [double.NaN]) })
            Set(box, key, values);
        Assert.Equal([null, null, null, null, null], Fields(box));

        Set(box, "filling", 15);
        Set(box, "wall", 5);
        Set(lid, "wall", 1);
        Set(box, "wall", 2);
        Assert.Equal(["15 %", null, null, "2 mm", null], Fields(box));
        Assert.Equal(["1 mm", null], Fields(lid));

        // A limit with another source is not removed, and the largest one decides.
        screen.Send(new AddRequirementCommand { Text = "Norme", Value = 3, Unit = "mm", Status = RequirementRecord.Measured, Measure = RequirementRecord.Wall, References = $"{RequirementReference.Body}:{box}", Source = "norme" });
        Settle(screen);
        Set(box, "wall", 1);
        Assert.Equal("3 mm", Fields(box).ElementAt(3));
    });

    private static List<(string, string? Process, string?)> Parts(StartScreen screen) => [.. screen.Page.Parts.Select(part => (part.Name, part.Process, part.Word))];

    // The page of a phone goes when the card opens.
    private static void Open(StartScreen screen)
    {
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Ui.Pieces.PartsList.Open = true;
        screen.Frames(3);
    }

    private static void Why(StartScreen screen, Guid part)
    {
        Line(screen, part);
        if (screen.Card is null)
            BoxOneByHandTests.Reach(screen, MakingPage.WhyItem);
        Settle(screen);
    }

    private static void Line(StartScreen screen, Guid part)
    {
        Open(screen);
        BoxOneByHandTests.Reach(screen, MakingPage.LineItem(part));
        Settle(screen);
    }

    private static void Choose(StartScreen screen, Guid part, string item, string key)
    {
        Line(screen, part);
        BoxOneByHandTests.Reach(screen, item);
        if (item == MakingPage.MaterialItem)
            MaterialsToolTests.Give(screen, key);
        else
            BoxOneByHandTests.Reach(screen, MakingPage.ChoiceItem(key));
        Assert.Null(screen.Line.Text);
        Settle(screen);
    }

    // The queries run off the thread of the frame.
    private static void Settle(StartScreen screen)
    {
        screen.Frames(2);
        Until(screen, () => screen.Page is { Running: false, Processes.Count: > 0 });
    }

    private static void Until(StartScreen screen, Func<bool> done)
    {
        for (var i = 0; i < 4000 && !done(); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.True(done());
        screen.Frames(2);
    }
}
