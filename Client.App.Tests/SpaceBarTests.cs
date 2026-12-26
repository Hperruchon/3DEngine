using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using System.Numerics;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.1, 2.2 and 4.6, and annex 6, part B (row B2.7, TASK-0672): the five spaces and the bar of their tools, as
// a person uses them on a PC and on a phone.
[Collection(DearImGui.Collection)]
public sealed class SpaceBarTests
{
    public SpaceBarTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(1024, 768, false)]
    [InlineData(384, 823, true)]
    [InlineData(384, 700, true)]
    [InlineData(360, 640, true)]
    [InlineData(823, 384, true)]
    public async Task A_Person_Changes_The_Space(int width, int height, bool phone) => await Walk((uint)width, (uint)height, phone, null);

    [VulkanImageFact]
    public async Task Each_Space_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        await Walk(1440, 900, false, device);
        await Walk(384, 823, true, device);
        await Walk(360, 640, true, device);
        await Walk(823, 384, true, device);
    }

    // 8 places on a PC and 5 on a phone, « Plus » last. A place of a phone has 76 pixels at 384 and 72 at 360. Each name is complete, in the two languages.
    [Theory]
    [InlineData(1440, 900, false, 0f)]
    [InlineData(384, 823, true, 76f)]
    [InlineData(360, 640, true, 72f)]
    [InlineData(823, 384, true, 0f)]
    [InlineData(640, 360, true, 76f)]
    [InlineData(667, 375, true, 76f)]
    [InlineData(320, 640, true, 76f)]
    public async Task The_Bar_Has_Its_Places_And_Each_Name_Is_Complete(int width, int height, bool phone, float slot)
    {
        foreach (var language in new[] { "fr", "en" })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
            var bar = screen.Ui.Pieces.SpaceBar;
            foreach (var space in Enum.GetValues<Space>())
            {
                if (bar.Current != space)
                    screen.Press(SpaceBar.SpaceItem(space));
                Assert.True(bar.Shown.Count <= (phone ? 5 : 8), $"{space}: {bar.Shown.Count} places.");
                Assert.True(bar.Spare >= 0f, $"{language} {space}: a name passes its place by {-bar.Spare}.");
                if (bar.Shown.Count == 0 || screen.Ui.ItemRectangle(SpaceBar.MoreItem) is not { } more)
                    continue;
                var tools = bar.Shown.Select(name => new SpaceTools(screen.Ui.Pieces.Texts).Of([], [], false).FirstOrDefault(tool => tool.Name == name)).OfType<SpaceTool>().Select(tool => screen.Ui.ItemRectangle(SpaceBar.ToolItem(tool.Key))).OfType<Vector4>().ToList();
                Assert.NotEmpty(tools);
                Assert.All(tools, tool => Assert.True(tool.Z <= more.X + 1f && tool.X >= 0f && more.Z <= width && tool.W - tool.Y >= 48f, $"{tool} {more}"));
                Assert.True(slot == 0f || Math.Abs(more.Z - more.X - slot) < 0.6f, $"A place has {more.Z - more.X}.");
            }
        }
    }

    // On a PC a tool keeps its place when it can act. On a phone the tools that can act come first.
    [Fact]
    public async Task A_Phone_Shows_First_The_Tools_That_Can_Act()
    {
        using var wide = await FitScreen.Open(1440, 900, false);
        using var phone = await FitScreen.Open(384, 823, true);
        string[] first = [.. new[] { "tool.snap", "fit.open", "tool.joint", "tool.lid" }.Select(phone.Ui.Pieces.Texts.Get)];
        foreach (var screen in new[] { wide, phone })
        {
            screen.Press(SpaceBar.SpaceItem(Space.Assemble));
            Assert.Equal(screen == wide ? first : [phone.Ui.Pieces.Texts.Get("tool.wire"), .. first.Take(3)], screen.Ui.Pieces.SpaceBar.Shown.Take(4)); // « Câbler » needs no part in the hand.
            screen.Select(screen.Lid);
            screen.Frame();
        }

        Assert.Equal(first, wide.Ui.Pieces.SpaceBar.Shown.Take(4));
        Assert.Equal([.. first.Skip(1), phone.Ui.Pieces.Texts.Get("tool.fix-here")], phone.Ui.Pieces.SpaceBar.Shown.Take(4));

        // A tool that waits says for what, and gives no action.
        wide.Press(SpaceBar.ToolItem("snap"));
        Assert.Equal(wide.Ui.Pieces.Texts.Get("hint.snap"), wide.Ui.Pieces.SpaceBar.HintShown);
    }

    // A tool that waits is quiet in the bar and in "Plus". Each other one is bright.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task A_Tool_That_Waits_Is_Dim(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        Bright(true, SpaceBar.ToolItem("snap"));
        screen.Select(screen.Lid);
        screen.Frame();
        Bright(false, SpaceBar.ToolItem("function"));
        screen.Select(null);

        screen.Press(SpaceBar.SpaceItem(Space.Draw));
        screen.Press(SpaceBar.MoreItem);
        screen.Frame();
        var lines = screen.Ui.Pieces.SpaceBar.Listed.ToList();
        Bright(false, SpaceBar.LineItem(lines.IndexOf(screen.Ui.Pieces.Texts.Get("tool.new-box"))));
        Bright(true, SpaceBar.LineItem(lines.IndexOf(screen.Ui.Pieces.Texts.Get("tool.extrude"))));

        void Bright(bool waits, string item) => Assert.Equal(!waits, screen.Colours(item).Contains(Theme.BarText));
    }

    // The field of « Plus » finds a tool of another space, with no accent and with no regard to the case. The tool opens its space.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task The_Field_Of_Plus_Finds_A_Tool_Of_Each_Space(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone);
        var bar = screen.Ui.Pieces.SpaceBar;
        screen.Press(SpaceBar.SpaceItem(Space.Draw));
        screen.Press(SpaceBar.MoreItem);
        Assert.DoesNotContain(screen.Ui.Pieces.Texts.Get("tool.joint"), bar.Listed);
        screen.Press(SpaceBar.SearchItem);
        screen.Frame(new Client.Core.Input.TextSample("PLAN COTE", 0));
        screen.Frame();
        Assert.Equal([screen.Ui.Pieces.Texts.Get("tool.sheet-page")], bar.Listed);
        screen.Press(SpaceBar.LineItem(0));
        Assert.Equal((Space.Make, false), (bar.Current, bar.MenuOpen));
        Assert.True(screen.Ui.Pieces.PartsList.Open);
        Assert.Equal(screen.Ui.Pieces.Texts.Get("hint.sheet"), bar.HintShown);
    }

    // One press of Back closes one thing: a menu before the parts, a question and a field before the space.
    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public async Task Back_Closes_One_Thing_At_A_Time(int width, int height, bool phone)
    {
        using var screen = await FitScreen.Open((uint)width, (uint)height, phone, functions: true);
        var pieces = screen.Ui.Pieces;
        if (phone)
        {
            screen.Press(SpaceBar.SpaceItem(Space.Make));
            screen.Press(SpaceBar.MoreItem);
            Assert.True(pieces.SpaceBar.MenuOpen && pieces.PartsList.Open);
            Back();
            Assert.Equal((false, true, Space.Make), (pieces.SpaceBar.MenuOpen, pieces.PartsList.Open, pieces.SpaceBar.Current));
            Back();
            Assert.Equal((false, Space.Make), (pieces.PartsList.Open, pieces.SpaceBar.Current));
        }

        screen.Press(SpaceBar.SpaceItem(Space.Check));
        await screen.Wait();
        screen.Do(new ListContactsAction());
        screen.Frame();
        screen.Frame();
        Assert.True(pieces.FunctionTool.Shown);
        Back();
        Assert.Equal(Space.Check, pieces.SpaceBar.Current);
        screen.Escape();
        screen.Frame();
        if (!phone)
        {
            screen.Press(CommandField.Item);
            screen.Frame(new Client.Core.Input.TextSample("pla", 0));
            screen.Frame();
            Back();
            Assert.Equal(Space.Check, pieces.SpaceBar.Current);
            screen.Frame();
        }

        Back();
        Assert.Equal(Space.Draw, pieces.SpaceBar.Current);

        void Back()
        {
            screen.Frame(new Client.Core.Input.KeySample(Client.Core.Input.InputKey.Escape, true, Client.Core.Input.KeyModifiers.None, 0));
            screen.Frame(new Client.Core.Input.KeySample(Client.Core.Input.InputKey.Escape, false, Client.Core.Input.KeyModifiers.None, 0));
        }
    }

    // The top bar says how many checks nobody verified. It says it in each space.
    [Fact]
    public async Task The_Top_Bar_Says_What_Is_Not_Verified()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Wait();
        var count = screen.Ui.Pieces.CheckList.Summary?.Count;
        Assert.True(count > 0, $"{count} lines.");
        Assert.Contains(WindowTexts.Say("summary.not-verified", count), screen.Ui.Pieces.TopBar.Shown.State);
    }

    // A control of the view that cannot act is quiet and says what it waits for.
    [Fact]
    public async Task A_Control_Of_The_View_Says_What_It_Waits_For()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        await screen.Remove(screen.Box);
        await screen.Remove(screen.Lid);
        await screen.Remove(screen.Button);
        screen.Frame();
        Assert.DoesNotContain(Theme.Accent, screen.Colours("Joints"));
        Assert.DoesNotContain(Theme.BarText, screen.Colours("Joints"));
        screen.Press("Joints");
        Assert.True(screen.Ui.Pieces.ViewControls.HintShown);
    }

    private static async Task Walk(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone, functions: true);
        var pieces = screen.Ui.Pieces;
        pieces.SpaceBar.Go(Space.Draw);
        await screen.Wait();
        screen.Frame();
        Look("draw");
        Assert.False(pieces.PartsList.Open);
        screen.Press(SpaceBar.MoreItem);
        Look("draw-more");
        screen.Press(SpaceBar.CloseItem);

        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        Assert.Equal(Space.Assemble, pieces.SpaceBar.Current);
        screen.Select(screen.Lid);
        screen.Frame();
        Look("assemble-lid");
        screen.Select(null);

        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Assert.Empty(pieces.SpaceBar.Shown);
        Look("animate");

        screen.Press(SpaceBar.SpaceItem(Space.Check));
        await screen.Wait();
        Look("check");

        screen.Press(SpaceBar.SpaceItem(Space.Make));
        Assert.True(pieces.PartsList.Open);
        Look("make");

        // The list of the parts, and Back of a phone, which closes the front thing first and the space last.
        if (!pieces.PartsList.Open)
            screen.Press(phone && screen.Ui.ItemRectangle(TopBar.PartsItem) is null ? ViewControls.MoreItem : TopBar.PartsItem);
        Assert.True(pieces.PartsList.Open);
        Look("parts");

        void Look(string name)
        {
            for (var i = 0; i < 3; i++)
                screen.Frame();
            if (pictures is not null)
                screen.Picture(pictures, "space-" + name);
        }
    }
}
