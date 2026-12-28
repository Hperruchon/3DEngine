using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Core.Input;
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

        // The sheet of box 1 names a plastic and a filling, and no printer. A person gives them in « Fabriquer ».
        foreach (var part in new[] { box, lid })
        {
            Give(screen, part, MakingPage.MaterialItem, "pla-basic");
            Type(screen, "filling", "100");
        }

        Catch(screen, lid);
        // The words of the sheet: the lid holds, opens and does not break. Its sag stays not verified there too.
        Assert.StartsWith("Bon. Le couvercle ne tombe pas, même boîte retournée. Il tient au moins 2,7 fois", Spaces(screen.Catch.Card!.Sentence), StringComparison.Ordinal);
        var rows = screen.Catch.Card.Rows.Select(row => Spaces(row.Text)).ToList();
        Assert.Contains(rows, row => row.StartsWith("Bon. Tu l’ouvres à la main", StringComparison.Ordinal));
        Assert.Contains(rows, row => row.StartsWith("Bon. Les bras plient sans s’abîmer", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, row => row.StartsWith("Refusé", StringComparison.Ordinal));

        // The plate needs a printer. Its size and the two limits are the values of the sheet.
        foreach (var part in new[] { box, lid })
        {
            Give(screen, part, MakingPage.ProcessItem, "desktop-print");
            Type(screen, "plate", "256", "256", "250");
            Type(screen, "corner", "18", "28");
            Type(screen, "wall", "1.2");
        }

        Type(screen, "gap", "0.07");

        Assert.InRange(screen.Volume(box), 52119.695, 52119.697);
        Assert.InRange(screen.Volume(lid), 15089.31, 15089.72);
        Assert.True(screen.Query<TravelInfo>(new CheckTravelQuery { JointId = LidCardTests.Plan(screen).Joint!.Id }).Free);
        Assert.True(screen.Query<AssemblyOrderInfo>(new CheckAssemblyOrderQuery()) is { Complete: true, Fault: null });
        Assert.All(screen.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery()).Walls, wall => Assert.Equal(1.6, wall.Thickness!.Value, 6));

        Assert.All(screen.Query<MakingCheckInfo>(new CheckMakingQuery()).Parts, part => Assert.Equal("good", part.Plate.Verdict));

        // The two gaps, the back end and the two walls are good. The lid touches the box, so the smallest gap stays not verified (ADR-0299 item 1).
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Press(SpaceBar.SpaceItem(Space.Check));
        var checks = screen.Ui.Pieces.CheckList;
        checks.Open = true;
        Until(screen, () => checks.Shown is [var first, ..] && !first.StartsWith('…'));
        Assert.Equal(["5 bon", "0 refusé", "1 pas vérifié"], checks.Shown.Select(Spaces));

        // The PC and the phone give the kept project, but for the drawn identities, the version of the app and the date of the day. When a change is wanted, copy the made file.
        var made = Path.Combine(folder, "box-1.3de");
        screen.Press(CommandField.Item);
        screen.Frame(new TextSample("Enregistrer", 0));
        screen.Frames(3);
        screen.Press(CommandField.ListItem(WindowCommands.SaveAsLabel));
        Assert.Null(screen.Chosen(made, DialogPurpose.SaveProject).Refusal);
        Assert.True(File.Exists(Kept) && Plain(Kept) == Plain(made), $"{made} is not the kept project {Kept}.");
    });

    private static (Guid Box, Guid Lid) Draw(StartScreen screen)
    {
        Tool(screen, Space.Draw, "new-box");
        Keys(screen, "100", "Next");
        Keys(screen, "60", "Next");
        Keys(screen, "30", "Apply");
        screen.Frames(3);
        screen.Actions.Select(screen.Live.Single().Id);
        Tool(screen, Space.Draw, "hollow");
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
        Tool(screen, Space.Draw, SpaceTools.LidInDraw);
        LidCardTests.Settle(screen);
        LidCardTests.Tap(screen, "Tenu par un cran");
        LidCardTests.Make(screen);
        var lid = LidCardTests.Plan(screen).Lid!.Value;
        return (screen.Live.Single(body => body.Id != lid).Id, lid);
    }

    private static void Tool(StartScreen screen, Space space, string key) => BarHand.Tool(screen.Ui, space, key, samples => screen.Frame(samples));

    // The card of the lid holds the button of the catch.
    private static void Catch(StartScreen screen, Guid lid)
    {
        screen.Actions.Select(lid);
        Tool(screen, Space.Assemble, "lid");
        LidCardTests.Settle(screen);
        LidCardTests.Tap(screen, WindowTexts.Say("catch.open"));
        screen.SettleCatch();
    }

    // The process or the material of a part in « Fabriquer ».
    private static void Give(StartScreen screen, Guid body, string item, string choice)
    {
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.False(screen.Ui.Pieces.FunctionTool.Shown);
        screen.Ui.Pieces.PartsList.Open = true;
        Page(screen);
        Reach(screen, MakingPage.LineItem(body));
        Reach(screen, item);
        if (item == MakingPage.MaterialItem)
            MaterialsToolTests.Give(screen, choice);
        else
            Reach(screen, MakingPage.ChoiceItem(choice));
        Page(screen);
    }

    private static void Type(StartScreen screen, string field, params string[] values)
    {
        Reach(screen, MakingPage.FieldItem(field));
        foreach (var (value, index) in values.Select((value, index) => (value, index)))
            Keys(screen, value, index == values.Length - 1 ? "Apply" : "Next");
        Page(screen);
    }

    // The page is longer than a small display, so the wheel brings the line between the head and the foot.
    internal static void Reach(StartScreen screen, string item)
    {
        var (top, foot) = (screen.Ui.ItemRectangle(MakingPage.CloseItem)!.Value, screen.Ui.ItemRectangle(MakingPage.FilesItem)!.Value);
        for (var turn = 0; turn < 60 && screen.Ui.ItemRectangle(item)!.Value is var place && (place.Y < top.W || place.W > foot.Y - 44f); turn++)
        {
            screen.Frame(new PointerSample(DeviceKind.Mouse, 1, 0, foot.X + 20f, (top.W + foot.Y) / 2f, 0, PointerButtons.None, KeyModifiers.None, PointerPhase.Move, 1), new WheelSample(place.Y < top.W ? 1 : -1, 1));
            screen.Frames(4);
        }

        screen.Press(item);
        screen.Frames(3);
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
        text = Regex.Replace(text, "\"date\":\"\\d{4}-\\d{2}-\\d{2}\"", "\"date\":\"\"");
        return Regex.Replace(text, "[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}", id => ids.TryGetValue(id.Value, out var known) ? known : ids[id.Value] = $"id{ids.Count}");
    }
}
