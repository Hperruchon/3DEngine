using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Drawing;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0170 (phase R30d, TASK-0412): "Export" of the sheet page and of the command line: the formats, the save dialog, the file
// of the engine written through SDL, and the texts. ADR-0170 names this file in its enforced-by field. With no GPU.
[Collection(DearImGui.Collection)]
public sealed class SheetExportTests : IDisposable
{
    private static readonly SheetPlacement.Box Plate = new((0, 0, 0), (60, 40, 10));
    private static readonly LiveBody Body = new(Guid.Parse("7e000000-0000-0000-0000-000000000001"), "Plate", "Extrude", true);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-sheet-export-" + Guid.NewGuid().ToString("N"));

    public SheetExportTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static async Task<(DesignHost Host, SheetRecord Sheet)> Setup()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        await host.Session.Apply(new CreateBoxCommand { SizeX = 60, SizeY = 40, SizeZ = 10 });
        new SheetActions(host.Session).Create("Sheet 1", "A3", true, (2, 1), SheetPlacement.Standard, Plate);
        return (host, await host.Session.Read((document, _) => document.Sheets.Single()));
    }

    // Item 3: each format writes the bytes of the engine (the file of the HTTP route and of the command line) at the path with its
    // extension, and the text names the sheet, the format, the file and the size. A content URI keeps its name.
    [Theory]
    [InlineData("Pdf")]
    [InlineData("Svg")]
    [InlineData("Dxf")]
    public async Task Each_Format_Writes_The_File_Of_The_Engine(string name)
    {
        var format = Enum.Parse<SheetFormat>(name);
        var (host, sheet) = await Setup();
        using var _ = host;
        var expected = await host.Session.Read((document, _) => format switch
        {
            SheetFormat.Pdf => PdfExport.Write(document, sheet.Id).Content,
            SheetFormat.Svg => SvgExport.Write(document, sheet.Id).Content,
            _ => DxfExport.Write(document, sheet.Id).Content,
        });
        var written = new List<(string Path, byte[] Content)>();
        string? Save(string path, byte[] content)
        {
            written.Add((path, content));
            return null;
        }

        var text = SheetExports.Write(host.Session, sheet.Id, format, Path.Combine(_folder, "out"), Save);

        var pattern = SheetExports.Filter(format).Pattern;
        Assert.Equal($"Exported Sheet 1 as {SheetExports.Label(format)} to out.{pattern}, {expected!.Length} bytes.", text);
        var (path, content) = Assert.Single(written);
        Assert.Equal(Path.Combine(_folder, $"out.{pattern}"), path);
        Assert.Equal(expected, content);

        SheetExports.Write(host.Session, sheet.Id, format, "content://com.android.providers.downloads.documents/document/42", Save);
        Assert.Equal("content://com.android.providers.downloads.documents/document/42", written[^1].Path);
    }

    // Finding V209 of the codebase review of 2026-11-18 (b) (TASK-0416): the text of an export to a content URI of Android names
    // the file of the decoded document identifier, not the encoded segment; a path of a file gives its name.
    [Fact]
    public async Task The_Text_Of_An_Export_On_The_Phone_Names_The_File()
    {
        var (host, sheet) = await Setup();
        using var _ = host;
        const string uri = "content://com.android.externalstorage.documents/document/primary%3ADocuments%2Fplate.pdf";

        var text = SheetExports.Write(host.Session, sheet.Id, SheetFormat.Pdf, uri, (_, _) => null);

        Assert.StartsWith("Exported Sheet 1 as PDF to plate.pdf, ", text, StringComparison.Ordinal);
        Assert.Equal("plate.pdf", SheetExports.FileName(uri));
        Assert.Equal("my plate.dxf", SheetExports.FileName("content://x/document/primary%3AMy%20Folder%2Fmy%20plate.dxf"));
        Assert.Equal("plate.svg", SheetExports.FileName(Path.Combine(_folder, "plate.svg")));
    }

    private static void Frame(AppWindow ui, Vector2 display, SheetInfo sheet, SheetRecord record, params InputSample[] samples)
    {
        ui.Pieces.DrawingPage.ShowSheets([record]);
        ui.Pieces.DrawingPage.ShowPage(sheet, false);
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], null, new DocumentLine("plate", null));
    }

    private static Vector4 Item(AppWindow ui, string item) => ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
}
