using Client.App;
using Design.Contracts;
using Design.Core;
using static SDL.SDL3;

namespace Client.Desktop;

// Row P0.276 (TASK-1600): the desktop of the folder of eng/windows-folder has no console, so after a double click nobody reads
// the standard error. A sentence that the person must read then shows in a message box of the system, which needs no Vulkan and
// no window. A desktop with a console, or one whose standard error goes to a file or to another program, opens no box: a box
// would stop a script until a person closes it. So a script that starts the program of the folder must redirect its error output.
internal static class StartMessage
{
    public static void Show(string message) => Show(message, ErrorsAreRead, Box);

    internal static void Show(string message, bool errorsAreRead, Action<string> box)
    {
        if (!errorsAreRead)
            box(message);
    }

    // .NET gives Stream.Null for a standard error that the system did not give to the program.
    private static bool ErrorsAreRead => Console.OpenStandardError() != Stream.Null;

    private static unsafe void Box(string message)
    {
        if (!SDL_ShowSimpleMessageBox(SDL.SDL_MessageBoxFlags.SDL_MESSAGEBOX_ERROR, "3DEngine", message, null))
            Console.Error.WriteLine($"The message box did not open: {SDL_GetError()}");
    }

    // The sentence for a file that lost its last command at the open, or null. The other warnings of an open ask nothing of the
    // person, so they stay on the standard error only.
    public static string? OfOpen(IReadOnlyList<Diagnostic> warnings)
        => warnings.FirstOrDefault(warning => warning.Code == DiagnosticCodes.IoTruncated) is { } cut ? WindowTexts.Say("start.last-change", ReasonTexts.Of(cut.Code, cut.Message)) : null;
}
