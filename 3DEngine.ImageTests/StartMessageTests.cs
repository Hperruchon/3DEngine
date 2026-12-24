using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Geometry.Manifold;
using ThreeDEngine.Desktop;

namespace ThreeDEngine.ImageTests;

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
        $"--Engine:AssetFolder={Path.Combine(_folder, "assets")}",
    ];

    private async Task<string> Made(string name)
    {
        var file = Path.Combine(_folder, name);
        using var backend = new ManifoldGeometryBackend();
        var maker = new DocumentSession(EngineHosting.CreateDefault(backend));
        DocumentFile.Create(maker, file);
        await maker.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        maker.Close();
        return file;
    }

    [Fact]
    public void A_First_Start_That_Fails_Tells_Its_Reason()
    {
        var file = Path.Combine(_folder, "wrong.3de");
        File.WriteAllText(file, "not a project");

        var exit = DesktopEngineHost.RunSessions(Arguments(file), DesktopEngineHost.Start, _ => throw new InvalidOperationException("no window"), _told.Add);

        Assert.Equal(DesktopSurface.ExitFileNotOpened, exit);
        Assert.Contains(DiagnosticCodes.IoLoadFailed, Assert.Single(_told), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_Open_That_Gives_The_Previous_File_Again_Tells_Its_Reason()
    {
        var (first, second) = (await Made("first.3de"), await Made("second.3de"));
        var shown = 0;
        string? Show(DesktopSurface surface)
        {
            if (++shown == 1)
                Assert.Null(surface.Document.Folder.Open(second, CancellationToken.None).GetAwaiter().GetResult());
            return null;
        }

        (DesktopSurface?, int, string?) Start(string[] args, string? file)
            => file == second ? (null, DesktopSurface.ExitStartFailed, "The file is held.") : DesktopEngineHost.Start(args, file);

        Assert.Equal(0, DesktopEngineHost.RunSessions(Arguments(first), Start, Show, _told.Add));
        Assert.Equal(2, shown);
        Assert.Equal(["The file is held."], _told);
    }

    // The box waits for the person. The port and the file must be free by then, so that no agent changes a document with no window.
    [Fact]
    public async Task A_Window_That_Fails_Tells_It_After_The_Surface_And_The_Document_Are_Free()
    {
        var file = await Made("plate.3de");
        var port = 0;
        string? Show(DesktopSurface surface)
        {
            port = new Uri(surface.Address).Port;
            return "The window did not open: no driver";
        }

        void Tell(string sentence)
        {
            _told.Add(sentence);
            using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, port);
            listener.Start();
            using var held = File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        Assert.Equal(DesktopSurface.ExitWindowFailed, DesktopEngineHost.RunSessions(Arguments(file), DesktopEngineHost.Start, Show, Tell));
        Assert.Equal(["The window did not open: no driver"], _told);
    }

    // The open cuts the last line, so the work of the last command is lost, and the person must know it. A correct file says nothing.
    [Theory]
    [InlineData("{\"half", 1)]
    [InlineData("", 0)]
    public async Task A_Project_That_Lost_Its_Last_Change_Tells_It(string end, int sentences)
    {
        var file = await Made("plate.3de");
        File.AppendAllText(file, end);

        Assert.Equal(0, DesktopEngineHost.RunSessions(Arguments(file), DesktopEngineHost.Start, _ => null, _told.Add));

        Assert.Equal(sentences, _told.Count);
        Assert.All(_told, sentence => Assert.StartsWith("The last change of this project is lost.", sentence, StringComparison.Ordinal));
    }

    // A script reads the standard error, and a box would stop it until a person closes the box.
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void The_Box_Opens_Only_When_Nobody_Reads_The_Errors(bool errorsAreRead, int boxes)
    {
        StartMessage.Show("The address is in use.", errorsAreRead, _told.Add);

        Assert.Equal(boxes, _told.Count(sentence => sentence == "The address is in use."));
    }
}
