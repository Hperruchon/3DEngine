using System.Text.RegularExpressions;
using Client.App.Ui;
using Design.Contracts;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B8.1 (TASK-1722): box 1 from an empty project, with the gestures of a person only. The sizes and the words are those of Design.Tests/Objects/Cases/box-1.json.
[Collection(DearImGui.Collection)]
public sealed class BoxOneByHandTests
{
    private static readonly string Kept = Path.Combine(HomeStateCollectionTests.RepositoryRoot(), "Design.Tests", "Scenarios", "box-1.3de");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Box_1_Is_Drawn_By_Hand_And_Gives_The_Kept_Project(bool phone) => TestLanguage.In("fr", () =>
    {
        var folder = Path.Combine(Path.GetTempPath(), $"box-1-{(phone ? "phone" : "pc")}");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        using var screen = new StartScreen(phone);
        DocumentFile.Unsaved(screen.Session, folder);
        var (box, lid) = Draw(screen);

        Give(screen, box, "pla-basic");
        Give(screen, lid, "pla-basic");
        screen.Do(new CatchAction(box));
        screen.SettleCatch();
        Assert.StartsWith("Ça dépend : le couvercle tient, mais de peu. Le remplissage décide.", Spaces(screen.Catch.Card!.Sentence), StringComparison.Ordinal);
        screen.Press(CatchTool.FullItem);
        screen.SettleCatch();

        // The words of the sheet: the lid holds, opens and does not break. Its sag stays not verified there too.
        Assert.StartsWith("Bon. Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois", Spaces(screen.Catch.Card!.Sentence), StringComparison.Ordinal);
        var rows = screen.Catch.Card.Rows.Select(row => Spaces(row.Text)).ToList();
        Assert.Contains(rows, row => row.StartsWith("Bon. Tu l’ouvres à la main", StringComparison.Ordinal));
        Assert.Contains(rows, row => row.StartsWith("Bon. Les bras plient sans s’abîmer", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, row => row.StartsWith("Refusé", StringComparison.Ordinal));

        Assert.InRange(screen.Volume(box), 52119.695, 52119.697);
        Assert.InRange(screen.Volume(lid), 15089.31, 15089.72);
        Assert.True(screen.Query<TravelInfo>(new CheckTravelQuery { JointId = LidCardTests.Plan(screen).Joint!.Id }).Free);
        Assert.True(screen.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery()) is { Complete: true, Fault: null });
        Assert.All(screen.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery()).Walls, wall => Assert.Equal(1.6, wall.Thickness!.Value, 6));

        // The two gaps and the back end are good. The two walls wait for a limit that the window cannot take: they are not verified, and not good.
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        var checks = screen.Ui.Pieces.CheckList;
        checks.Open = true;
        Until(screen, () => checks.Shown is [var first, ..] && !first.StartsWith('…'));
        Assert.Equal(["3 bon", "0 refusé", "2 pas vérifié"], checks.Shown.Select(Spaces));

        // The PC and the phone give the kept project, but for the drawn identities and the version of the app. When a change is wanted, copy the made file.
        var made = Path.Combine(folder, "box-1.3de");
        screen.Do(new SaveAsAction());
        Assert.Null(screen.Chosen(made, DialogPurpose.SaveProject).Refusal);
        Assert.True(File.Exists(Kept) && Plain(Kept) == Plain(made), $"{made} is not the kept project {Kept}.");
    });

    private static (Guid Box, Guid Lid) Draw(StartScreen screen)
    {
        screen.Ui.Commands.OpenNew(WindowCommands.NewBoxLabel);
        screen.Frames(3);
        Keys(screen, "100", "Next");
        Keys(screen, "60", "Next");
        Keys(screen, "30", "Apply");
        screen.Frames(3);
        screen.Actions.Select(screen.Live.Single().Id);
        screen.Do(new HollowAction(screen.Actions.Selection!.Value));
        screen.SettleRepeat();
        LidCardTests.Tap(screen, "du dedans");
        screen.SettleRepeat();
        foreach (var (field, value) in new[] { (HollowField.Length, "100"), (HollowField.Width, "60"), (HollowField.Height, "30"), (HollowField.Wall, "2.4") })
        {
            screen.Frames(3);
            LidCardTests.Tap(screen, HollowArm.Name(field, false));
            Keys(screen, value, "Apply");
            screen.SettleRepeat();
        }

        LidCardTests.Tap(screen, "Créer");
        screen.SettleRepeat();
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        LidCardTests.Settle(screen);
        LidCardTests.Tap(screen, "Tenu par un cran");
        LidCardTests.Make(screen);
        // Found here: with this card open, a tap on a space does nothing. The person closes it first.
        screen.Press(FunctionTool.CrossItem);
        var lid = LidCardTests.Plan(screen).Lid!.Value;
        return (screen.Live.Single(body => body.Id != lid).Id, lid);
    }

    // A material in the page « Fabriquer ».
    private static void Give(StartScreen screen, Guid body, string material)
    {
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Ui.Pieces.PartsList.Open = true;
        Page(screen);
        screen.Press(MakingPage.LineItem(body));
        screen.Frames(2);
        screen.Press(MakingPage.MaterialItem);
        screen.Press(MakingPage.ChoiceItem(material));
        Page(screen);
    }

    private static void Page(StartScreen screen)
    {
        screen.Frames(2);
        Until(screen, () => screen.Page is { Running: false, Processes.Count: > 0 });
        screen.Frames(2);
    }

    private static void Keys(StartScreen screen, string value, string end)
    {
        foreach (var key in value.Select(key => key.ToString()).Prepend("Clear").Append(end))
            screen.Press(NumberPad.Item(key));
    }

    private static void Until(StartScreen screen, Func<bool> done)
    {
        for (var frame = 0; !done(); frame++)
        {
            Assert.True(frame < 1000, "The window gave no answer.");
            Thread.Sleep(5);
            screen.Frame();
        }
    }

    private static string Spaces(string text) => text.Replace((char)0xA0, (char)32).Replace((char)0x202F, (char)32);

    private static string Plain(string path)
    {
        // The session still holds its file, so the read shares it.
        using var file = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        var ids = new Dictionary<string, string>();
        var text = Regex.Replace(file.ReadToEnd().ReplaceLineEndings("\n"), "\"backend\":\\{[^}]*\\},\"app\":\"[^\"]*\"", "");
        return Regex.Replace(text, "[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", id => ids.TryGetValue(id.Value, out var known) ? known : ids[id.Value] = $"id{ids.Count}");
    }
}
