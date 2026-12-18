using System.Numerics;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Core.Proposing;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0220 item 5 (phase P27, TASK-0529): while an agent works on its fork, the window shows no arc and does not dim the tools;
// the top bar says "AGENT IS WORKING · n commands" in the place of "AGENT IS WAITING". When the agent asks for a review, its
// commands are one proposal of the window as each other one. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class AgentForkWindowTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly Vector2 Low = new(720, 520);
    private static readonly Guid Bracket = Guid.Parse("73000000-0000-0000-0000-000000000001");
    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    private const string LongFolder = @"C:\Users\owner\AppData\Local\Temp\claude\54c23ded98220c52\d2a83d83-df56-41f1-a909-7f488589460c\scratchpad\r25\docs";

    private static ProposalCard Card() => new(Guid.NewGuid(), "Widen the bracket to 75 mm", ["NoOp 1"]);

    private static bool Meets(Vector4 a, Vector4 b) => a.X < b.Z && b.X < a.Z && a.Y < b.W && b.Y < a.W;

    private static UiDrawData Frames(DesktopUi ui, IReadOnlyList<ProposalCard> cards, Vector2? display = null, DocumentLine? line = null)
    {
        var size = display ?? Display;
        var data = UiDrawData.Empty;
        for (var frame = 0; frame < 3; frame++)
        {
            ui.Route([]);
            data = ui.Frame(1f / 60f, size, Vector2.One, [BracketBody], Bracket, line ?? new DocumentLine("bracket", null),
                ringCentre: size.X < size.Y ? null : Low * (size / Display), proposals: cards);
        }

        return data;
    }

    // The highest alpha of the vertices inside the label of Move on the ring, as RejectReasonTests reads the dim.
    private static byte MoveAlpha(DesktopUi ui, UiDrawData data)
    {
        var label = ui.ItemRectangle(DesktopUi.RingTextItem(DesktopUi.MoveLabel)) ?? throw new InvalidOperationException("No label of Move.");
        return data.Vertices.Where(vertex => vertex.Position.X >= label.X && vertex.Position.X <= label.Z && vertex.Position.Y >= label.Y && vertex.Position.Y <= label.W)
            .Select(vertex => (byte)(vertex.Colour >> 24)).DefaultIfEmpty().Max();
    }

    // Item 5: the word, and no arc, no glow and no dim, while the agent works and no proposal waits. A waiting proposal takes the
    // place of the word; with no fork that works the word goes.
    [Fact]
    public void The_Top_Bar_Says_The_Agent_Works_And_The_Tools_Do_Not_Dim()
    {
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        ui.ShowWorking(3);
        var data = Frames(ui, []);
        Assert.Equal("AGENT IS WORKING · 3 commands", ui.ProposalTexts[DesktopUi.ProposalWorkingItem]);
        Assert.NotNull(ui.ItemRectangle(DesktopUi.ProposalWorkingItem));
        Assert.Null(ui.ItemRectangle(DesktopUi.ProposalAcceptItem));
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalWaitingItem));
        Assert.Null(ui.ProposalGlowRectangle);
        Assert.Equal(255, MoveAlpha(ui, data));

        ui.ShowWorking(1);
        Frames(ui, []);
        Assert.Equal("AGENT IS WORKING · 1 command", ui.ProposalTexts[DesktopUi.ProposalWorkingItem]);

        Frames(ui, [Card()]);
        Assert.Equal(DesktopUi.AgentWaitingText, ui.ProposalTexts[DesktopUi.ProposalWaitingItem]);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalWorkingItem));
        Assert.NotNull(ui.ItemRectangle(DesktopUi.ProposalAcceptItem));

        ui.ShowWorking(null);
        Frames(ui, []);
        Assert.False(ui.ProposalTexts.ContainsKey(DesktopUi.ProposalWorkingItem));
        Assert.Null(ui.ItemRectangle(DesktopUi.ProposalWorkingItem));
    }

    // Item 5: the longest word, "AGENT IS WORKING · 256 commands", lies on no text of the top bar and on no panel, and stays
    // inside the display, with a long folder, as WaitingWordTests checks "AGENT IS WAITING". A portrait display of 390 pixels has
    // no room for it, so the word there is "AGENT IS WORKING · 256".
    [Theory]
    [InlineData(1440, 900)]
    [InlineData(1280, 720)]
    [InlineData(1024, 768)]
    [InlineData(800, 600)]
    [InlineData(640, 360)]
    [InlineData(390, 844)]
    public void The_Longest_Word_Lies_On_No_Text_And_No_Panel(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new DesktopUi("http://127.0.0.1:5199", Document.Millimetre);
        ui.ShowWorking(AgentFork.MostCommands);
        Frames(ui, [], display, new DocumentLine("r25.3de", null, Files: true, Folder: LongFolder));

        var word = ui.ItemRectangle(DesktopUi.ProposalWorkingItem) ?? throw new InvalidOperationException("The word is not shown.");
        Assert.Equal(width < 400 ? DesktopUi.AgentWorkingShortText(AgentFork.MostCommands) : DesktopUi.AgentWorkingText(AgentFork.MostCommands), ui.ProposalTexts[DesktopUi.ProposalWorkingItem]);
        Assert.True(word.X >= 0f && word.Z <= display.X && word.Y >= 0f && word.W <= display.Y, $"The word {word} is out of the display {display}.");
        foreach (var item in new[] { DesktopUi.TitleItem, DesktopUi.TitleFolderItem, DesktopUi.PathItem, DesktopUi.CommandItem })
        {
            if (ui.ItemRectangle(item) is { } box)
                Assert.False(Meets(word, box), $"The word {word} lies on the item {item} {box}.");
        }

        foreach (var panel in ui.PanelRectangles)
            Assert.False(Meets(word, panel), $"The word {word} lies on the panel {panel}.");
    }

    // Items 1, 4 and 5 through the host of the desktop: an agent opens a fork and sends commands over HTTP. The desk gives no
    // card and counts the commands of the fork, and the Document of the person does not change. After the review the desk gives
    // the card with each command and no count; after the accept the fork is empty and works again.
    [Fact]
    public async Task The_Desk_Counts_The_Commands_Of_The_Fork_Until_The_Review()
    {
        await AcceptConsequenceTests.Hosted(async surface =>
        {
            using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
            const string box = "{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":10,\"sizeY\":10,\"sizeZ\":10}}";
            async Task<System.Text.Json.JsonElement> Post(string route, string json)
            {
                using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var response = await client.PostAsync(route, content);
                var text = await response.Content.ReadAsStringAsync();
                Assert.True(response.IsSuccessStatusCode, $"{route} gave {response.StatusCode}: {text}");
                return System.Text.Json.JsonDocument.Parse(text).RootElement.Clone();
            }

            var desk = new HostedSession(surface.Host);
            Assert.Null(desk.Working());
            var before = await surface.Host.Session.Read((document, _) => document.Version);
            await Post("/fork", "{}");
            Assert.Equal(0, desk.Working());
            for (var i = 0; i < 3; i++)
                await Post("/fork/commands", box);
            Assert.Empty(desk.Waiting());
            Assert.Equal(3, desk.Working());
            Assert.Equal(before, await surface.Host.Session.Read((document, _) => document.Version));

            var id = (await Post("/fork/review", "{\"summary\":\"Three boxes\"}")).GetProperty("id").GetGuid();
            Assert.Null(desk.Working());
            var card = Assert.Single(desk.Waiting());
            Assert.Equal(id, card.Id);
            Assert.Equal(3, card.Commands.Count);

            var preview = await surface.Host.Proposals.Preview(id) ?? throw new InvalidOperationException("No preview.");
            Assert.Equal(ProposalStates.Accepted, (await desk.Accept(id, preview.DocumentVersion)).State);
            Assert.Empty(desk.Waiting());
            Assert.Equal(before + 3, await surface.Host.Session.Read((document, _) => document.Version));
            var state = await client.GetStringAsync("/fork");
            Assert.Contains("\"state\":\"working\"", state);
            Assert.Equal(0, desk.Working());
        });
    }
}
