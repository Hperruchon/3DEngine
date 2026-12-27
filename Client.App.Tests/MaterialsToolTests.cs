using System.Globalization;
using System.Text.Json;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Values.Library;

namespace Client.App.Tests;

// P0.548 (TASK-1727): the page « Matières » with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class MaterialsToolTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Person_Finds_Reads_Compares_Gives_And_Makes_A_Material(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone);
        var tool = screen.Ui.Pieces.MaterialsTool;

        // The list has a title for each family that has a material, and the search does not look at the accents or the case.
        Assert.Equal(["Plastique", "Métal", "Bois", "Autre"], tool.Shown!.Rows.Where(row => row.Whole).Select(row => row.Text));
        Press(screen, MaterialsTool.SearchItem);
        Enter(screen, "ACIÉR S235");
        Assert.Equal([MaterialsTool.CardItem("s235jr")], Cards(tool));

        // One sheet: a number with its sides and its unit, and « inconnu » for each number that the sheet does not have.
        Press(screen, MaterialsTool.CardItem("s235jr"));
        var steel = tool.Cards!.Single(card => card.Key == "s235jr");
        Assert.Equal("7\u00A0800\u00A0kg/m3", Right(tool, "Poids"));
        Assert.Equal(steel.Values.Any(value => value.Key == "strainBreak"), Right(tool, "Allongement avant de casser") != "inconnu");
        Press(screen, MaterialsTool.ValueItem("density"));
        Assert.Contains(tool.Shown.Rows, row => row.Whole && row.Text.Contains(steel.Values.First(value => value.Key == "density").Source, StringComparison.Ordinal));
        screen.Key(InputKey.Escape);

        // Three side by side: the longest bar is the largest number, and an unknown number has no bar.
        Compare(screen, "pla-basic", "c24");
        var weight = tool.Shown.Rows.Single(row => row.Text.StartsWith("Poids", StringComparison.Ordinal)).Cells!;
        Assert.Equal(3, weight.Count);
        Assert.Equal(1, weight[0].Part);
        Assert.All(weight.Skip(1), cell => Assert.InRange(cell.Part!.Value, 0.01, 0.5));
        Assert.All(tool.Shown.Rows.SelectMany(row => row.Cells ?? []).Where(cell => cell.Text == "inconnu"), cell => Assert.Null(cell.Part));
        screen.Key(InputKey.Escape);

        // The selected part gets the material, and its card in « Fabriquer » says the same name.
        var part = screen.Live[0].Id;
        Press(screen, tool.Column.MainItem);
        Until(screen, () => screen.Page.Parts.Single(shown => shown.Id == part).Material == steel.Name);

        // A copy keeps the numbers that the person does not type. A number that he empties is unknown.
        Until(screen, () => tool.Cards!.Any(card => card.Key == "s235jr" && card.Sheet is not null));
        Press(screen, MaterialsTool.CopyItem);
        Press(screen, MaterialsTool.ValueItem("strengthInPlane"));
        screen.Press(NumberPad.Item("Clear"));
        screen.Press(NumberPad.Item("Apply"));
        Press(screen, MaterialsTool.ValueItem("strainBreak"));
        DriveToolTests.Keys(screen, "12");
        Press(screen, tool.Column.MainItem);
        Until(screen, () => tool.Shown!.Page.StartsWith("Sheet", StringComparison.Ordinal));
        Assert.Null(screen.Line.Text);
        Assert.Equal(("7\u00A0800\u00A0kg/m3", "inconnu", "12\u00A0%"), (Right(tool, "Poids"), Right(tool, "Force avant de s’abîmer"), Right(tool, "Allongement avant de casser")));

        // An empty sheet needs a name only. It is in the list as a material of the person, and one undo removes it.
        screen.Key(InputKey.Escape);
        Press(screen, tool.Column.MainItem);
        Assert.Null(tool.Shown.Main);
        Press(screen, MaterialsTool.NewItem);
        Enter(screen, "Bois du jardin");
        Press(screen, tool.Column.MainItem);
        Until(screen, () => tool.Shown!.Page.StartsWith("Sheet", StringComparison.Ordinal));
        Assert.Equal("inconnu", Right(tool, "Poids"));
        var made = tool.Cards!.Single(card => card.Name == "Bois du jardin");
        Assert.True(made.Own);

        // The part takes it, and the project says that it has no weight.
        Press(screen, tool.Column.MainItem);
        Until(screen, () => screen.Page.Parts.Single(shown => shown.Id == part).Material == made.Name);
        Assert.Equal(3, screen.Log().OfType<AddDataSheetCommand>().Count());
        screen.Do(new UndoAction());
        screen.Do(new UndoAction());
        Until(screen, () => tool.Cards!.All(card => card.Name != made.Name));
        Assert.StartsWith("List", tool.Shown!.Page, StringComparison.Ordinal);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Choice_Of_The_Material_Of_A_Part_Opens_The_Page(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(phone);
        screen.Key(InputKey.Escape);
        Assert.False(screen.Ui.Pieces.MaterialsTool.Open);
        screen.Ui.Pieces.PartsList.Open = true;
        Until(screen, () => screen.Page is { Running: false, Processes.Count: > 0 });
        if (screen.Ui.ItemRectangle(MakingPage.MaterialItem) is null)
            screen.Press(MakingPage.LineItem(screen.Live[0].Id));
        screen.Frames(3);
        screen.Press(MakingPage.MaterialItem);
        screen.Frames(3);
        Assert.True(screen.Ui.Pieces.MaterialsTool.Open);
    });

    [VulkanImageFact]
    public void Each_Page_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = Open(phone);
            var name = phone ? "phone" : "pc";
            screen.Picture(device, $"p0548-{name}-1-list");
            Press(screen, MaterialsTool.CardItem("pla-basic"));
            screen.Picture(device, $"p0548-{name}-2-sheet");
            Compare(screen, "petg-basic", "s235jr");
            screen.Picture(device, $"p0548-{name}-3-compare");
            screen.Key(InputKey.Escape);
            Press(screen, MaterialsTool.CopyItem);
            screen.Picture(device, $"p0548-{name}-4-own");
        }
    });

    // TASK-1745: each sheet of the library has its name in each language, and a phone shows four sheets with a place for a finger.
    [Fact]
    public void Each_Sheet_Has_Its_Name_And_A_Phone_Shows_Four() => TestLanguage.In("fr", () =>
    {
        foreach (var text in SheetLibrary.Texts())
        {
            using var sheet = JsonDocument.Parse(text);
            if (sheet.RootElement.GetProperty("family").GetString() != "material")
                continue;
            var key = MaterialNames.Text(sheet.RootElement.GetProperty("key").GetString()!);
            Assert.NotNull(key);
            Assert.All(["fr", "en"], language => Assert.NotEqual(key, WindowTexts.Of(CultureInfo.GetCultureInfo(language)).Get(key)));
        }

        using var screen = Open(phone: true);
        var cards = screen.Ui.Pieces.MaterialsTool.Cards!;
        Assert.Equal("Laiton CuZn39Pb3 R430, barre de 2 à 60 mm", cards.Single(card => card.Key == "cuzn39pb3-r430").Name);
        var seen = cards.Count(card => screen.Ui.ItemRectangle(MaterialsTool.CardItem(card.Key)) is { } box && box.W <= screen.Height && box.W - box.Y >= 44f);
        Assert.True(seen >= 4, $"{seen} sheets");
    });

    // The window of the row with a selected box, and the page open from the bar.
    private static StartScreen Open(bool phone)
    {
        var screen = new StartScreen(phone);
        if (phone)
            screen.Size(360, 640);
        else
            screen.Size(1440, 900);
        screen.Frames(3);
        var body = screen.Sent(new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 40 }, "bodyId");
        screen.Frames(3);
        screen.Actions.Select(body);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Press(SpaceBar.ToolItem("materials"));
        Until(screen, () => screen.Ui.Pieces.MaterialsTool.Cards is not null);
        return screen;
    }

    private static void Compare(StartScreen screen, params string[] keys)
    {
        foreach (var key in keys)
        {
            Press(screen, MaterialsTool.CompareItem);
            Press(screen, MaterialsTool.CardItem(key));
        }
    }

    // From the open page: the sheet, then the part takes it, then the page closes.
    internal static void Give(StartScreen screen, string key)
    {
        Until(screen, () => screen.Ui.Pieces.MaterialsTool.Cards is not null);
        Press(screen, MaterialsTool.CardItem(key));
        Press(screen, screen.Ui.Pieces.MaterialsTool.Column.MainItem);
        screen.Key(InputKey.Escape);
        screen.Key(InputKey.Escape);
    }

    private static void Press(StartScreen screen, string item)
    {
        DriveToolTests.Press(screen, item, screen.Ui.Pieces.MaterialsTool.Column);
        screen.Frames(3);
    }

    private static void Enter(StartScreen screen, string text)
    {
        screen.Frame(new TextSample(text, 0));
        screen.Key(InputKey.Enter);
        screen.Frames(3);
    }

    private static IEnumerable<string?> Cards(MaterialsTool tool) => tool.Shown!.Rows.Where(row => row is { Whole: false, Write: null }).Select(row => row.Item);

    private static string? Right(MaterialsTool tool, string text) => tool.Shown!.Rows.Single(row => row.Text == text).Right;

    // The queries run off the thread of the frame.
    private static void Until(StartScreen screen, Func<bool> done)
    {
        screen.Frames(2);
        for (var i = 0; i < 2000 && !done(); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.True(done(), screen.Line.Text);
        screen.Frames(3);
    }
}
