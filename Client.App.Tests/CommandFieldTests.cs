using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B2.9 (TASK-0676, screens.md 2.4): the command field in the window: the orders, the tools and the places of the answer card, with no assistant.
[Collection(DearImGui.Collection)]
public sealed class CommandFieldTests
{
    public CommandFieldTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    public static TheoryData<uint, uint, bool> Displays => new() { { 1440, 900, false }, { 384, 823, true }, { 384, 700, true }, { 360, 640, true } };

    private static async Task<(FitScreen Screen, Guid Part)> Open(uint width, uint height, bool phone)
    {
        var screen = await FitScreen.Open(width, height, phone, button: false);
        var part = await screen.Block("Socle", 100, 40, 12, 30, 20, -20);
        screen.Ui.Pieces.SpaceBar.Go(Space.Draw);
        screen.Look(-50, 35);
        return (screen, part);
    }

    // Each thing that the person must touch is in the display and high enough. While the person writes, the keys of a phone hide its lower 55 percent.
    private static void Seen(FitScreen screen, float bottom, float least, params string[] items)
    {
        foreach (var item in items)
        {
            var box = screen.Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
            Assert.True(box.X >= 0 && box.Y >= 0 && box.W <= bottom && box.W - box.Y >= least - 0.5f && box.Z - box.X >= least - 0.5f, $"{item} at {box}");
        }
    }

    // « socle plus large » runs at once, the line of the change has its three buttons, and one undo takes the change back.
    [Theory]
    [MemberData(nameof(Displays))]
    public async Task A_Clear_Order_Runs_At_Once_And_One_Undo_Takes_It_Back(uint width, uint height, bool phone)
    {
        var (screen, _) = await Open(width, height, phone);
        using (screen)
        {
            var count = screen.Log().Count;
            screen.Write("socle plus large");
            Seen(screen, phone ? height * 0.45f : height, phone ? Theme.Finger : 30f, CommandField.Item);
            Seen(screen, phone ? height * 0.45f : height, phone ? Theme.Finger : 44f, CommandField.ListItem(CommandField.OrderName));
            screen.Press(CommandField.ListItem(CommandField.OrderName));
            Assert.Equal("Socle : largeur de 100 à 120 mm", screen.Ui.Pieces.CommandField.Answer?.Text.Replace('\u00a0', ' '));
            Assert.Equal(count + 1, screen.Log().Count);
            Assert.Equal(120, Assert.IsType<SetBoxSizeCommand>(screen.Log()[^1]).SizeX);
            Seen(screen, height, phone ? Theme.Finger : 44f, CommandField.LessItem, CommandField.MoreItem, CommandField.UndoItem);
            screen.Press(CommandField.LessItem);
            Assert.Equal(110, Assert.IsType<SetBoxSizeCommand>(screen.Log()[^1]).SizeX);
            screen.Press(CommandField.UndoItem);
            Assert.IsType<UndoCommand>(screen.Log()[^1]);
            Assert.Null(screen.Ui.Pieces.CommandField.Answer);
        }
    }

    // An order with two sizes changes nothing. The touch on a line changes that size.
    [Theory]
    [MemberData(nameof(Displays))]
    public async Task An_Order_With_Two_Sizes_Asks_Which_One(uint width, uint height, bool phone)
    {
        var (screen, part) = await Open(width, height, phone);
        using (screen)
        {
            screen.Select(part);
            var count = screen.Log().Count;
            screen.Write("plus long", enter: true);
            Assert.Equal(count, screen.Log().Count);
            Assert.Equal(3, screen.Ui.Pieces.CommandField.Answer!.Options.Count);
            Seen(screen, height, phone ? Theme.Finger : 44f, CommandField.OptionItem(0), CommandField.OptionItem(1), CommandField.CloseItem);
            screen.Press(CommandField.OptionItem(1));
            Assert.Equal(count + 1, screen.Log().Count);
            Assert.True(screen.Ui.Pieces.CommandField.Answer!.Again);
        }
    }

    // An order ends the tool that waits for a touch, and the answer of the order goes away when the design changes.
    [Fact]
    public async Task An_Order_Ends_The_Tool_In_Hand_And_Its_Line_Goes_With_The_Next_Change()
    {
        var (screen, part) = await Open(1440, 900, false);
        using (screen)
        {
            screen.Do(new HoleAction(part));
            Assert.True(screen.HoleInHand);
            screen.Do(new OrderAction("socle largeur 90"));
            Assert.NotNull(screen.Ui.Pieces.CommandField.Answer);
            Assert.False(screen.HoleInHand);
            await screen.Send(new RenameBodyCommand { BodyId = part, NewName = "Plaque" });
            screen.Frame();
            Assert.Null(screen.Ui.Pieces.CommandField.Answer);
        }
    }

    // With no assistant a text that nothing reads says so, and it changes nothing.
    [Fact]
    public async Task A_Text_That_Nothing_Reads_Says_That_No_Assistant_Is_There()
    {
        var (screen, _) = await Open(384, 823, true);
        using (screen)
        {
            var count = screen.Log().Count;
            screen.Write("une boîte qui coulisse", enter: true);
            Assert.Equal(screen.Ui.Pieces.Texts.Get("field.no-assistant"), screen.Ui.Pieces.CommandField.Answer?.Text);
            Assert.Equal(count, screen.Log().Count);
        }
    }

    // ADR-0601 item 5: the keyboard reaches the three places of the answer card. Each line of the field has a name in the language of the person.
    [Fact]
    public async Task Each_Line_Has_A_Name_In_Each_Language_And_The_Three_Places_Are_There()
    {
        var names = new List<string[]>();
        foreach (var language in (string[])["fr", "en"])
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            var (screen, part) = await Open(1440, 900, false);
            using (screen)
            {
                screen.Select(part);
                var lines = screen.Ui.Pieces.InField!;
                Assert.Equal(3, lines.Count(line => line.Key.StartsWith("Answer ", StringComparison.Ordinal)));
                Assert.Equal(Enum.GetValues<Space>().Length, lines.Count(line => Enum.TryParse<Space>(line.Key, out _)));
                names.Add([.. lines.Select(line => line.Name)]);
            }
        }

        Assert.Equal(names[0].Length, names[1].Length);
        Assert.All(names[0].Concat(names[1]), name => Assert.True(name.Length > 0 && !name.Contains('.'), name));
        Assert.Empty(names[0].Intersect(names[1]).Except(["Extrusion", "Rectangle", "Images", "Dimensions", "Animation"]));
    }

    // The pictures of the row: the line under the name of the project, the open list of the checks, and the field with an order.
    [VulkanImageFact]
    public async Task The_Field_And_The_List_Have_Their_Pictures()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true)])
        {
            var (screen, _) = await Open(width, height, phone);
            using (screen)
            {
                await screen.Wait();
                screen.Picture(device, "bilan");
                screen.Write("socle plus large");
                screen.Picture(device, "order");
                screen.Press(CommandField.ListItem(CommandField.OrderName));
                screen.Picture(device, "changed");
                screen.Do(new OrderAction("socle plus long"));
                screen.Picture(device, "which");
                screen.Press(CommandField.CloseItem);
                screen.Press(TopBar.NameItem);
                screen.Picture(device, "checks");
            }
        }
    }
}
