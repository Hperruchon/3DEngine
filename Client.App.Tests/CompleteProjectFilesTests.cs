using Client.Desktop;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Assets;
using Design.Core.Persistence;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// ADR-0826 (row B11.21, TASK-1659): the complete project in the window of the PC, from one account to another one.
[Collection(DearImGui.Collection)]
public sealed class CompleteProjectFilesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("3de-complete-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Dialogs : IFileDialogs
    {
        public (string Pattern, DialogPurpose Purpose)? Asked { get; private set; }

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location)
        {
            Asked = (pattern, purpose);
            return true;
        }
    }

    // A complete project with one STL file, which the window writes, and the name of its asset.
    internal static async Task<(byte[] Zip, string Asset)> Made(string folder)
    {
        var store = new AssetStore(Path.Combine(folder, "first-account"));
        using var host = new LocalSessionHost(new ManifoldGeometryBackend(), store, unsaved: Path.Combine(folder, "first-work"));
        using var backend = new ManifoldGeometryBackend();
        var (asset, _, _) = await store.Put(new MemoryStream(await Design.Core.Determinism.CrossPlatformProbe.BracketStl(backend)));
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new ImportStlCommand { Asset = asset!, BodyName = "bracket.stl" })).Status);

        var dialogs = new Dialogs();
        var projects = new ProjectFiles(host, new DesktopDocument(folder, store), dialogs, store);
        Assert.Equal(default, projects.ExportComplete());
        Assert.Equal(("zip", DialogPurpose.ExportComplete), dialogs.Asked);
        var path = Path.Combine(folder, "bracket");
        Assert.Equal("bracket.zip holds the complete project. Files that it uses: 1.", projects.Take(path, null, DialogPurpose.ExportComplete).Line);
        return (await File.ReadAllBytesAsync(path + ".zip"), asset!);
    }

    [Fact]
    public async Task The_Pc_Writes_And_Opens_A_Complete_Project()
    {
        var (zip, asset) = await Made(_folder);
        var there = Directory.CreateDirectory(Path.Combine(_folder, "there")).FullName;
        var store = new AssetStore(Path.Combine(_folder, "second-account"));
        var document = new DesktopDocument(there, store);
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var projects = new ProjectFiles(host, document, new Dialogs(), store);
        var path = Path.Combine(there, "bracket.zip");

        await File.WriteAllBytesAsync(path, [.. zip[..^1], 1]);
        var refusal = projects.OpenPath(path).Refusal;
        Assert.Equal(Design.Core.DiagnosticCodes.IoCompleteRefused, refusal?.Code);
        Assert.Contains("No file was written", refusal!.Value.Text, StringComparison.Ordinal);
        Assert.Null(document.RequestedOpen);
        Assert.False(Directory.Exists(store.Folder));
        Assert.Equal([path], Directory.EnumerateFiles(there));

        await File.WriteAllBytesAsync(path, zip);
        Assert.Null(projects.OpenPath(path).Refusal);
        Assert.Equal(Path.Combine(there, "bracket.3de"), document.RequestedOpen);
        Assert.NotNull((await store.Read(asset)).Content);
    }
}
