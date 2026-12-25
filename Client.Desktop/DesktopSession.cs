using Client.App;
using Design.Api.Http;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Microsoft.Extensions.Configuration;

namespace Client.Desktop;

// Phase R14b (ADR-0061 item 9, TASK-0194): the document session of the desktop, which the host owns. The host makes it
// from the settings, mounts the HTTP and WebSocket surface on it as an option (DesktopSurface), and disposes it after the
// surface. Until R14b the container of the surface made the session and disposed it, so a host with no surface had no
// session, and an open of a file started the program again. A host for the phone mounts no surface (ADR-0061 item 4).
//
// The document file (ADR-0030, TASK-0092): the setting "file" (--file) names it, and the session opens it, or makes it
// when it does not exist. With no file the session writes into the folder of unsaved documents
// ("Desktop:UnsavedFolder") from its first command. A save and an open by name use the document folder
// ("Desktop:DocumentFolder"). The store of the assets is the folder of the setting "Design:AssetFolder", or the default.
//
// The desktop is a composition root, so it chooses the native backend here (ADR-0014 section 4). As each host does, it
// stops when the native library does not load (TASK-0036).
internal sealed class DesktopSession : IDisposable
{
    private DesktopSession(DesignHost host, DesktopDocument document, AssetStore assets, bool agentDirect, DeviceSettings device)
    {
        Host = host;
        Document = document;
        Assets = assets;
        AgentDirect = agentDirect;
        Device = device;
    }

    // The session of the document.
    public DesignHost Host { get; }

    // The document folder and the open of a file (ADR-0030 items 3 to 5).
    public DesktopDocument Document { get; }

    // ADR-0046 item 2: the store of the assets, so the window and an agent read the same bytes.
    public AssetStore Assets { get; }

    // ADR-0601 item 4 (row B2.3, TASK-1202): the settings of this device, beside the recent projects.
    public DeviceSettings Device { get; }

    // ADR-0223 item 4 (phase P17b, TASK-0533): true for a run with the setting "Desktop:AgentDirect": the commands of an agent
    // change the Document directly, and the window says so. Else the host sends them to the fork of the agent (ADR-0223 item 1).
    public bool AgentDirect { get; }

    // The session for the settings, or null with an exit code and a message. A file that is not null replaces the
    // setting "file": the host gives the file of an open.
    public static (DesktopSession? Session, int ExitCode, string? Message) Open(IConfiguration configuration, string? file = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var directSetting = configuration[DesktopSurface.AgentDirectSetting] ?? "false";
        if (!bool.TryParse(directSetting, out var agentDirect))
            return (null, DesktopSurface.ExitSettingInvalid, WindowTexts.Say("start.switch", DesktopSurface.AgentDirectSetting, directSetting));
        // ADR-0204 item 6 (TASK-0507, finding E39): the one choice of the backend of each host.
        if (BackendChoice.Native.Choose(out var reason) is not { } create)
            return (null, DesktopSurface.ExitBackendUnavailable, ReasonTexts.Line(DiagnosticCodes.GeomBackendInit, reason));

        var assets = new AssetStore(DesignSurface.FolderSetting(configuration, "AssetFolder") ?? AssetStore.Default);
        var unsavedFolder = configuration[DesktopSurface.UnsavedFolderSetting] is { Length: > 0 } unsaved ? unsaved : DocumentFile.DefaultUnsavedFolder;
        // ADR-0102 item 6 (Q2 A, TASK-0316): the recent projects of this desktop.
        var recent = new RecentProjects(configuration[DesktopSurface.RecentFileSetting] is { Length: > 0 } list ? list : RecentProjects.Beside(unsavedFolder));
        var document = new DesktopDocument(configuration[DesktopSurface.DocumentFolderSetting] is { Length: > 0 } documents ? documents : DocumentFolder.Default, assets, recent);
        // ADR-0083 item 7 (the owner, 2026-11-08, TASK-0290): a start with the setting "file" opens that file and shows no
        // home screen. Until TASK-0290 the first session showed the home screen over the named file.
        if (file is null && configuration[DesktopSurface.FileSetting] is { Length: > 0 })
            document.Home = false;
        var options = new DocumentFileOptions(
            // ADR-0083 D1 (TASK-0259): NewDocument asks for a new part document, whatever the setting "file".
            file == DesktopDocument.NewDocument ? null : file ?? (configuration[DesktopSurface.FileSetting] is { Length: > 0 } named ? named : null),
            unsavedFolder);

        DesignHost host;
        try
        {
            // ADR-0083 item 2 (TASK-0258): the store of the desktop, which the import of an STL file reads.
            // ADR-0185 item 2 (TASK-0456): each fork of the preview of a proposal gets a new native backend.
            // ADR-0223 item 1 (phase P17b, TASK-0533): the commands of an agent go to its fork, unless the run has the setting
            // "Desktop:AgentDirect".
            host = new DesignHost(create(), options, assets, create) { CommandsToFork = !agentDirect };
        }
        catch (IOException ex)
        {
            // ADR-0030 item 1: a DocumentFileException gives its code in its message.
            return (null, DesktopSurface.ExitFileNotOpened, WindowTexts.Say("start.file", (ex as DocumentFileException)?.Code ?? DiagnosticCodes.IoLoadFailed, ex.Message, options.Path is { } asked ? ProjectFiles.FailureText(asked, ex.Message) : ex.Message));
        }
        catch (Exception ex)
        {
            return (null, DesktopSurface.ExitStartFailed, WindowTexts.Say("start.surface", ex.Message));
        }

        // ADR-0187 item 1 (phase R25, TASK-0462): the desktop draws the preview of a proposal, so each fork reads the shapes after
        // the commands from the first proposal on, also from a proposal that an agent posts before the window starts.
        host.Proposals.KeepShapes = true;
        foreach (var warning in host.OpenWarnings)
            Console.Error.WriteLine($"{warning.Code}: {warning.Message}");
        if (host.NewFileMessage is { } made)
            Console.Error.WriteLine(made);
        document.HeldFile = () => host.Session.FilePath;
        // ADR-0102 item 6: a project that a session holds, from the window, an agent or the setting "file", is a recent project.
        if (host.FileName is not null && host.Session.FilePath is { } held)
            document.Remember(held);
        return (new DesktopSession(host, document, assets, agentDirect, new DeviceSettings(Path.Combine(Path.GetDirectoryName(recent.File)!, DeviceSettings.FileName))), 0, null);
    }

    // The session closes first and waits for a command that still runs, then the backend is freed (DesignHost.Dispose).
    public void Dispose() => Host.Dispose();
}
