using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Client.App;
using Client.Desktop;

namespace Client.App.Tests;

// Row P0.276 (TASK-1600): after a double click nobody reads the standard error, so the desktop must give the sentence of a failure
// to the person. These tests run the sessions with no window and with a fake box.
[Collection(DearImGui.Collection)]
public sealed class StartMessageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-message-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _told = [];

    public StartMessageTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string[] Arguments(string file) =>
    [
        "--port", "0",
        "--file", file,
        $"--{DesktopSurface.DocumentFolderSetting}={_folder}",
        $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(_folder, "unsaved")}",
        $"--Design:AssetFolder={Path.Combine(_folder, "assets")}",
    ];

    private async Task<string> Made(string name)
    {
        var file = Path.Combine(_folder, name);
        using var backend = new ManifoldGeometryBackend();
        var maker = new DocumentSession(DesignHosting.CreateDefault(backend));
        DocumentFile.Create(maker, file);
        await maker.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        maker.Close();
        return file;
    }

    // The open cuts the last line, so the work of the last command is lost, and the person must know it. A correct file says nothing.
    [Theory]
    [InlineData("{\"half", 1)]
    [InlineData("", 0)]
    public async Task A_Project_That_Lost_Its_Last_Change_Tells_It(string end, int sentences)
    {
        var file = await Made("plate.3de");
        File.AppendAllText(file, end);

        Assert.Equal(0, DesktopHost.RunSessions(Arguments(file), DesktopHost.Start, _ => null, _told.Add));

        Assert.Equal(sentences, _told.Count);
        Assert.All(_told, sentence => Assert.StartsWith("The last change of this project is lost.", sentence, StringComparison.Ordinal));
    }
}
