using System.Numerics;
using Engine.Contracts;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0223 (phase P17b, TASK-0533): the desktop sends each command of POST /commands to the fork of the agent, so the Document of
// the person does not change until the accept. The setting "Desktop:AgentDirect" turns that off for one run, and the top bar then
// says "AGENT CHANGES DIRECTLY". With no GPU.
[Collection(DearImGui.Collection)]
public sealed class AgentRouteWindowTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Vector2 Low = new(720, 520);
    private static readonly Guid Bracket = Guid.Parse("73000000-0000-0000-0000-000000000002");
    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    private const string LongFolder = @"C:\Users\owner\AppData\Local\Temp\claude\54c23ded98220c52\d2a83d83-df56-41f1-a909-7f488589460c\scratchpad\r25\docs";

    private static bool Meets(Vector4 a, Vector4 b) => a.X < b.Z && b.X < a.Z && a.Y < b.W && b.Y < a.W;

    private static void Frames(DesktopUi ui, IReadOnlyList<ProposalCard> cards, Vector2? display = null, DocumentLine? line = null)
    {
        var size = display ?? Display;
        for (var frame = 0; frame < 3; frame++)
        {
            ui.Route([]);
            ui.Frame(1f / 60f, size, Vector2.One, [BracketBody], Bracket, line ?? new DocumentLine("bracket", null),
                ringCentre: size.X < size.Y ? null : Low * (size / Display), proposals: cards);
        }
    }

    private static string[] Arguments(string folder, params string[] more) =>
    [
        "--port", "0",
        $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
        $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
        $"--Engine:AssetFolder={Path.Combine(folder, "assets")}",
        .. more,
    ];

    private static async Task Started(string[] more, Func<DesktopSurface, Task> test)
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-agent-route-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            var (surface, code, message) = DesktopSurface.Start(Arguments(folder, more));
            Assert.True(surface is not null, $"{code}: {message}");
            using (surface.Session)
            using (surface)
                await test(surface);
        }
        finally
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    // Item 4: the word of a direct run, in amber with the dot, when no proposal waits and the agent does not work on its fork. The
    // tools do not dim and no arc shows. "AGENT IS WORKING" and "AGENT IS WAITING" take its place.
    [Fact]
    public void The_Top_Bar_Says_The_Agent_Changes_Directly()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        Frames(ui, []);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalDirectItem));

        ui.ShowDirect(true);
        Frames(ui, []);
        Assert.Equal(DesktopUi.AgentDirectText, ui.ProposalTexts[DesktopUi.ProposalDirectItem]);
        Assert.NotNull(ui.ItemRectangle(DesktopUi.ProposalDirectItem));
        Assert.Null(ui.ItemRectangle(DesktopUi.ProposalAcceptItem));
        Assert.Null(ui.ProposalGlowRectangle);

        ui.ShowWorking(2);
        Frames(ui, []);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalDirectItem));
        Assert.Equal(DesktopUi.AgentWorkingText(2), ui.ProposalTexts[DesktopUi.ProposalWorkingItem]);

        ui.ShowWorking(null);
        Frames(ui, [new ProposalCard(Guid.NewGuid(), "Widen the bracket to 75 mm", ["NoOp 1"])]);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalDirectItem));
        Assert.Equal(DesktopUi.AgentWaitingText, ui.ProposalTexts[DesktopUi.ProposalWaitingItem]);

        ui.ShowDirect(false);
        Frames(ui, []);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalDirectItem));
        Assert.Null(ui.ItemRectangle(DesktopUi.ProposalDirectItem));
    }

    // Item 4: the word lies on no text of the top bar and on no panel, and stays inside the display, with a long folder, as
    // AgentForkWindowTests checks "AGENT IS WORKING".
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(1280, 720)]
    [InlineData(1024, 768)]
    [InlineData(800, 600)]
    [InlineData(640, 360)]
    [InlineData(390, 844)]
    public void The_Direct_Word_Lies_On_No_Text_And_No_Panel(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new DesktopUi("http://127.0.0.1:5199", Document.Millimetre);
        ui.ShowDirect(true);
        Frames(ui, [], display, new DocumentLine("r25.3de", null, Files: true, Folder: LongFolder));

        var word = ui.ItemRectangle(DesktopUi.ProposalDirectItem) ?? throw new InvalidOperationException("The word is not shown.");
        Assert.True(word.X >= 0f && word.Z <= display.X && word.Y >= 0f && word.W <= display.Y, $"The word {word} is out of the display {display}.");
        foreach (var item in new[] { DesktopUi.TitleItem, DesktopUi.TitleFolderItem, DesktopUi.PathItem, DesktopUi.CommandItem })
        {
            if (ui.ItemRectangle(item) is { } box)
                Assert.False(Meets(word, box), $"The word {word} lies on the item {item} {box}.");
        }

        foreach (var panel in ui.PanelRectangles)
            Assert.False(Meets(word, panel), $"The word {word} lies on the panel {panel}.");
    }

    // Items 1 and 4 through the host of the desktop: by default an agent that sends POST /commands changes its fork, not the
    // Document of the person, and the desk counts the command. With the setting the command changes the Document and the desk
    // says the run is direct.
    [Fact]
    public async Task The_Desktop_Sends_A_Command_Of_An_Agent_To_Its_Fork_Unless_The_Run_Is_Direct()
    {
        const string box = "{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":10,\"sizeY\":10,\"sizeZ\":10}}";
        async Task<string> Post(DesktopSurface surface)
        {
            using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
            using var content = new StringContent(box, System.Text.Encoding.UTF8, "application/json");
            var response = await client.PostAsync("/commands", content);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"/commands gave {response.StatusCode}: {text}");
            return text;
        }

        await Started([], async surface =>
        {
            var desk = new HostedSession(surface.Host, surface.Session.AgentDirect);
            Assert.True(surface.Host.CommandsToFork);
            Assert.False(desk.AgentDirect);
            var before = await surface.Host.Session.Read((document, _) => (document.Version, document.Bodies.Count));
            Assert.Contains("\"status\":\"Applied\"", await Post(surface));
            Assert.Equal(before, await surface.Host.Session.Read((document, _) => (document.Version, document.Bodies.Count)));
            Assert.Equal(1, desk.Working());
        });

        await Started([$"--{DesktopSurface.AgentDirectSetting}=true"], async surface =>
        {
            var desk = new HostedSession(surface.Host, surface.Session.AgentDirect);
            Assert.False(surface.Host.CommandsToFork);
            Assert.True(desk.AgentDirect);
            var before = await surface.Host.Session.Read((document, _) => document.Bodies.Count);
            Assert.Contains("\"status\":\"Applied\"", await Post(surface));
            Assert.Equal(before + 1, await surface.Host.Session.Read((document, _) => document.Bodies.Count));
            Assert.Null(desk.Working());
        });
    }

    // Item 4: the setting takes true or false only, as the other settings of the desktop.
    [Fact]
    public void A_Setting_That_Is_Not_True_Or_False_Stops_The_Start()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-agent-route-" + Guid.NewGuid().ToString("N"));
        try
        {
            var (surface, code, message) = DesktopSurface.Start(Arguments(folder, $"--{DesktopSurface.AgentDirectSetting}=yes"));
            Assert.Null(surface);
            Assert.Equal(DesktopSurface.ExitSettingInvalid, code);
            Assert.Contains(DesktopSurface.AgentDirectSetting, message);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }
}
