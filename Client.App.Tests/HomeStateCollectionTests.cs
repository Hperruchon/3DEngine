using System.Text.RegularExpressions;

namespace Client.App.Tests;

// Phase P0.114 (TASK-0278): the home screen and the pending import of the desktop belong to the process (static fields of
// DesktopDocument), so two test classes that change them must not run at the same time. xUnit runs two collections in
// parallel, so each such class is in the collection of DearImGui. Until TASK-0278 DesktopSessionTests had its own
// collection, and on macOS its open ended the home screen while StlOpenTests waited for it (run 42371538462).
public sealed class HomeStateCollectionTests
{
    // A class that uses the desktop document of the process and changes or reads its state.
    private static readonly Regex Uses = new(@"DesktopDocument\b|RunSessions\(", RegexOptions.CultureInvariant);
    private static readonly Regex Changes = new(@"RunSessions\(|\.Home\b|RequestNew\(|TakeImport\(|DropImport\(|\.Open\(", RegexOptions.CultureInvariant);

    internal static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "3DEngine.sln")))
                return directory.FullName;
        }

        throw new InvalidOperationException("No 3DEngine.sln above the folder of the tests.");
    }
}
