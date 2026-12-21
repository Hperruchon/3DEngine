using Engine.Contracts;
using Engine.Core;

namespace ThreeDEngine.Desktop;

// ADR-0072 item 2 (phase R14e1, TASK-0222): the document session of a host that draws. The application reads the
// Document and sends each command through Session, and it gets each committed event through Subscribe. The desktop
// gives the EngineHost of the surface library through HostedSession; the phone composes its own session, because
// Android has no runtime pack of ASP.NET Core (ADR-0061 item 4).
internal interface ISessionHost
{
    DocumentSession Session { get; }

    // The name of the document file, or null for a document with no file and for a document that is still in the
    // folder of unsaved documents (ADR-0030 item 4).
    string? FileName { get; }

    // Gives each later event of the session to the action, after its commit and in the order of the commits, as
    // EngineHost.Subscribe gives it (ADR-0024 item 1). The action runs inside the commit, so it must not call the session
    // and must not block. Dispose the result to stop.
    IDisposable Subscribe(Action<EventRecord> action);

    // ADR-0127 item 3 (phase R18g, TASK-0354): the count of the clients that listen to the event stream of the surface now;
    // zero for a host with no surface, as the phone.
    int Listeners => 0;
}

// ADR-0072 item 3: the files of a host that draws, for the actions Save, Open and Export of the panel. The desktop
// gives its document folder (ADR-0030 item 2); the phone gives the picker of Android in a later slice of R14e.
internal interface IDocumentFiles
{
    // The path of a plain file name in the folder of the host, or null with the reason.
    string? Resolve(string name, out string? refusal);

    // Checks the file at the path and gives it to the host for its next session, or gives the error (ADR-0030 item 5).
    Task<ErrorDetail?> Open(string path, CancellationToken ct);

    // ADR-0083 D6 (TASK-0259): the recent documents, newest first, for the home screen. ADR-0102 item 6 (Q2 A, TASK-0316):
    // the full paths of the projects that this desktop opened or saved, in each folder; until TASK-0316 the names of the
    // newest files of the document folder.
    IReadOnlyList<string> Recent(int count);

    // ADR-0102 item 6: the path of a project that this desktop opened or saved goes to the top of the recent projects.
    void Remember(string path);

    // ADR-0083 D1: a new part document for the next session, with the import of an STL file of the store, or none. Null when
    // the request is accepted; a refusal when an open of another file is in progress or accepted (finding V125, TASK-0270).
    Engine.Contracts.ErrorDetail? RequestNew(StlImport? import);

    // The import that the next session applies first, taken one time.
    StlImport? TakeImport();

    // ADR-0083 D6: true while the home screen shows; the first session of a program starts with it.
    bool Home { get; set; }

    // ADR-0222 item 3 (TASK-0611): true when "Start" opened the home screen over a document, so a new engine of the same
    // files, as the phone makes after a destroy of its activity, also shows "Back to the document".
    bool HomeBack { get; set; }

    // ADR-0083 (TASK-0260): true when the host has a document folder, so the panel shows the name, Save as and Open. ADR-0205
    // item 1 (phase R34, TASK-0508): the phone has its project files too.
    bool HasFolder { get; }

    // ADR-0205 item 2: the content address where "Save" writes the document with no dialog, or null. The desktop has none: its
    // file is the journal, so it is always up to date.
    string? Origin => null;

    // ADR-0205 item 2: the save of the document of the session to the path of a dialog. The desktop moves the journal there
    // (ADR-0015 item 9); the phone writes a copy to a content address.
    ErrorDetail? SaveTo(DocumentSession session, string path, ICollection<Diagnostic> warnings)
        => session.SaveAs(path, warnings).GetAwaiter().GetResult();

    // ADR-0205 item 2: "Save" writes the document to its origin; null when the write is complete.
    ErrorDetail? Save(DocumentSession session) => null;
}
