using System.Numerics;
using Design.Contracts;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0223 (phase P17b, TASK-0533): the desktop sends each command of POST /commands to the fork of the agent, so the Document of
// the person does not change until the accept. The setting "Desktop:AgentDirect" turns that off for one run, and the top bar then
// says "AGENT CHANGES DIRECTLY". With no GPU.
[Collection(DearImGui.Collection)]
public sealed class AgentRouteWindowTests
{
    private static string[] Arguments(string folder, params string[] more) =>
    [
        "--port", "0",
        $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
        $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
        $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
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
}
