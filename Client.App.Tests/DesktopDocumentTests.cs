using System.Diagnostics;
using System.Numerics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0030 items 1, 3 and 5 (TASK-0092): the document part of the desktop. The panel
// gives a save and an open of the typed name, an open checks the file before the
// program starts again, and a file that does not open stops the desktop with code 6.
[Collection(DearImGui.Collection)]
public sealed class DesktopDocumentTests : IDisposable
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly LiveBody[] Bodies = [new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true)];

    private static readonly DocumentLine Line = new("plate.3de", null);

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-desktop-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static void Step(AppWindow ui, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Display, Vector2.One, Bodies, null, Line);
    }

    private static AppWindow Opened()
    {
        var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        Step(ui);
        Step(ui);
        return ui;
    }

    private static (double X, double Y) Centre(AppWindow ui, string label)
    {
        var rectangle = ui.ItemRectangle(label) ?? throw new InvalidOperationException($"The panel has no control {label}.");
        return ((rectangle.X + rectangle.Z) / 2, (rectangle.Y + rectangle.W) / 2);
    }

    private static void Tap(AppWindow ui, DeviceKind kind, (double X, double Y) at)
    {
        var (device, pointer, buttons) = kind == DeviceKind.Mouse ? (1UL, 0UL, PointerButtons.Left) : (1UL, 3UL, PointerButtons.None);
        Step(ui, new PointerSample(kind, device, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, new PointerSample(kind, device, pointer, at.X, at.Y, 1, buttons, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui);
        Step(ui);
    }

    // ADR-0102 item 1 (phase P9g, TASK-0316): the four controls of a file each give the action of their dialog. Until
    // TASK-0316 a field took a name, and Save as and Open used it in the document folder. ADR-0174 item 4 (TASK-0419): the four
    // controls are in the file menu, which a tap on the file name opens.
    [Fact]
    public void The_File_Controls_Give_The_Actions_Of_Their_Dialogs()
    {
        using var ui = Opened();

        foreach (var (kind, label) in new[] { (DeviceKind.Mouse, "open-project"), (DeviceKind.Touch, "save-as") })
        {
            Tap(ui, kind, Centre(ui, TopBar.NameItem));
            Tap(ui, kind, Centre(ui, TopBar.LineItem(label)));
        }

        Assert.Equal([new OpenProjectAction(), new SaveAsAction()], ui.TakeActions());
    }

    // ADR-0031 item 11 (TASK-0093): a tap and a click give an undo and a redo.
    [Fact]
    public void The_Undo_And_Redo_Buttons_Give_Their_Actions_By_Touch_And_By_Mouse()
    {
        using var ui = Opened();

        Tap(ui, DeviceKind.Touch, Centre(ui, WindowCommands.UndoLabel));
        Tap(ui, DeviceKind.Mouse, Centre(ui, WindowCommands.RedoLabel));
        Tap(ui, DeviceKind.Mouse, Centre(ui, WindowCommands.UndoLabel));

        Assert.Equal([new UndoAction(), new RedoAction(), new UndoAction()], ui.TakeActions());
    }

    // ADR-0030 item 5: a file that does not open leaves the window; a file that opens
    // ends the window loop.
    [Fact]
    public async Task An_Open_Checks_The_File_Before_The_Program_Starts_Again()
    {
        var good = Path.Combine(_folder, "good.3de");
        using (var backend = new ManifoldGeometryBackend())
        {
            var session = new DocumentSession(DesignHosting.CreateDefault(backend));
            DocumentFile.Create(session, good);
            await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
            session.Close();
        }

        var bad = Path.Combine(_folder, "bad.3de");
        File.WriteAllText(bad, "{\"format\":\"another\"}\n");
        var document = new DesktopDocument(_folder);

        var refused = await document.Folder.Reopen!(bad, CancellationToken.None);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, refused!.Code);
        Assert.Null(document.RequestedOpen);

        Assert.Null(await document.Folder.Reopen!(good, CancellationToken.None));
        Assert.Equal(good, document.RequestedOpen);
    }

    // V31 of the second codebase review of 2026-10-28: the check holds the file as a journal
    // does, so a file that another desktop holds fails it and the person keeps the window. The
    // file that this desktop holds passes, because the old process frees it before the start.
    // Only Windows refuses the hold: on Linux and macOS .NET takes no lock for a write with the
    // share of a read (ADR-0030, Consequences).
    [Fact]
    public async Task The_Check_Refuses_A_File_That_Another_Desktop_Holds()
    {
        var path = Path.Combine(_folder, "held.3de");
        using var backend = new ManifoldGeometryBackend();
        var holder = new DocumentSession(DesignHosting.CreateDefault(backend));
        DocumentFile.Create(holder, path);
        await holder.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        try
        {
            var other = new DesktopDocument(_folder);
            var refused = await other.Folder.Open(path, CancellationToken.None);
            if (OperatingSystem.IsWindows())
            {
                Assert.Equal(DiagnosticCodes.IoLoadFailed, refused!.Code);
                Assert.Null(other.RequestedOpen);
                Assert.False(other.Folder.OpenAccepted);
            }

            var own = new DesktopDocument(_folder) { HeldFile = () => holder.FilePath };
            Assert.Null(await own.Folder.Open(path, CancellationToken.None));
            Assert.Equal(path, own.RequestedOpen);
            Assert.True(own.Folder.OpenAccepted);
        }
        finally
        {
            holder.Close();
        }
    }
}
