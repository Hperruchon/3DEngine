using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Design.Tests.Governance;

namespace Design.Tests.Pipeline;

// The folder that starts the desktop with a double click (row P0.276, TASK-1600). eng/windows-folder/make-windows-folder.js makes it
// on Windows only, and it needs packages that the pipeline does not hold. So these tests give small folders with one fault each to
// the check that the program runs before it gives the folder its name.
public sealed class WindowsFolderTests : IDisposable
{
    private const int X64 = 0x8664, I386 = 0x14c, Arm64 = 0xaa64;
    private const int Window = 2, Terminal = 3;

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-windows-folder-").FullName;

    private string App(string name) => Path.Combine(_folder, "app", name);

    private string Shortcut => Path.Combine(_folder, "3DEngine.lnk");

    public WindowsFolderTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "app"));
        File.WriteAllBytes(App("Client.Desktop.exe"), Header(X64, Window));
        File.WriteAllBytes(App("Client.Desktop.dll"), Header(I386, Terminal, net: 1));
        File.WriteAllBytes(App("native.dll"), Header(X64, Window));
        File.WriteAllText(App("Client.Desktop.runtimeconfig.json"), """{"runtimeOptions":{"includedFrameworks":[{"name":"Microsoft.NETCore.App","version":"10.0.11"}]}}""");
        File.WriteAllText(App("Client.Desktop.deps.json"), """
            {"runtimeTarget":{"name":"net/win-x64"},"targets":{"net":{},"net/win-x64":{
              "Client.Desktop/1.0.0":{"runtime":{"Client.Desktop.dll":{}}},"Native/1.0.0":{"native":{"runtimes/win-x64/native/native.dll":{}}}}}}
            """);
        List("Client.Desktop.dll", "Client.Desktop.exe", "Client.Desktop.deps.json", "Client.Desktop.runtimeconfig.json", "3DEngine.files.json", "native.dll", "x", "x/deep.dll");
        Link(@".\app\Client.Desktop.exe");
    }

    private void List(params string[] names) => File.WriteAllText(App("3DEngine.files.json"), JsonSerializer.Serialize(names));

    public void Dispose()
    {
        if (File.Exists(Shortcut))
            File.SetAttributes(Shortcut, FileAttributes.Normal);
        Directory.Delete(_folder, recursive: true);
    }

    private void Link(string path)
    {
        if (File.Exists(Shortcut))
            File.SetAttributes(Shortcut, FileAttributes.Normal);
        File.WriteAllBytes(Shortcut, [1, 2, 3, .. Encoding.Unicode.GetBytes(path)]);
        File.SetAttributes(Shortcut, FileAttributes.ReadOnly);
    }

    // The smallest header that the check reads: the machine, the kind of the window, and for a library of .NET its flags
    // (1: no machine code, 2: it needs 32 bits).
    private static byte[] Header(int machine, int subsystem, int net = 0)
    {
        var bytes = new byte[1024];
        void Put(int at, int value) => BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(at), value);
        void Short(int at, int value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(at), (ushort)value);
        var wide = machine != I386;
        "MZ"u8.CopyTo(bytes);
        Put(0x3c, 0x80);
        "PE"u8.CopyTo(bytes.AsSpan(0x80));
        Short(0x84, machine);
        Short(0x86, 1);
        var optional = 0x98;
        var directories = optional + (wide ? 112 : 96);
        Short(0x94, directories - optional + 16 * 8);
        Short(optional, wide ? 0x20b : 0x10b);
        Short(optional + 68, subsystem);
        Put(directories - 4, 16);
        if (net != 0)
        {
            var section = directories + 16 * 8;
            Put(directories + 14 * 8, 0x2010);
            Put(section + 12, 0x2000);
            Put(section + 16, 0x100);
            Put(section + 20, 0x300);
            Put(0x310 + 16, net);
        }

        return bytes;
    }

    private static (int Code, string Text) Node(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo("node") { RedirectStandardOutput = true, RedirectStandardError = true, StandardErrorEncoding = Encoding.UTF8, UseShellExecute = false };
        start.ArgumentList.Add(RepositoryFiles.Path("eng", "windows-folder", program));
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var text = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, text + error.GetAwaiter().GetResult());
    }

    private (int Code, string Text) Check() => Node("check-windows-folder.js", _folder);

    [Fact]
    public void A_Complete_Folder_Passes()
    {
        var (code, text) = Check();
        Assert.True(code == 0, text);
    }

    [Theory]
    [InlineData(I386, 0, "machine 0x14c")]
    [InlineData(I386, 3, "machine 0x14c")]
    [InlineData(Arm64, 0, "machine 0xaa64")]
    public void A_Library_That_Is_Not_For_A_64_Bit_Pc_Fails(int machine, int net, string words)
    {
        File.WriteAllBytes(App("native.dll"), Header(machine, Window, net));
        Fails($"app/native.dll is not for a 64-bit PC ({words})");
    }

    [Fact]
    public void A_32_Bit_File_In_A_Folder_Of_The_Program_Fails()
    {
        Directory.CreateDirectory(App("x"));
        File.WriteAllBytes(App("x/deep.dll"), Header(I386, Window));
        Fails("app/x/deep.dll is not for a 64-bit PC (machine 0x14c)");
    }

    [Fact]
    public void A_32_Bit_Program_Fails()
    {
        File.WriteAllBytes(App("Client.Desktop.exe"), Header(I386, Window));
        Fails("app/Client.Desktop.exe is not for a 64-bit PC (machine 0x14c)");
    }

    [Theory]
    [InlineData(200)]
    [InlineData(900)]
    public void A_Library_That_Was_Cut_Fails(int length)
    {
        File.WriteAllBytes(App("native.dll"), Header(X64, Window, net: 1)[..length]);
        Fails("app/native.dll is no program or library of Windows");
    }

    [Fact]
    public void A_Program_With_A_Console_Fails()
    {
        File.WriteAllBytes(App("Client.Desktop.exe"), Header(X64, Terminal));
        Fails("app/Client.Desktop.exe opens a console");
    }

    [Theory]
    [InlineData("""{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App"}}}""")]
    [InlineData("""{"runtimeOptions":{"frameworks":[{"name":"Microsoft.NETCore.App"}]}}""")]
    [InlineData("""{"runtimeOptions":{"includedFrameworks":[{"name":"Microsoft.NETCore.App"}],"frameworks":[{"name":"Microsoft.AspNetCore.App"}]}}""")]
    public void A_Program_That_Needs_An_Installed_Net_Fails(string settings)
    {
        File.WriteAllText(App("Client.Desktop.runtimeconfig.json"), settings);
        Fails("the program needs an installed .NET");
    }

    [Fact]
    public void A_File_That_The_Program_Loads_And_That_Is_Absent_Fails()
    {
        File.Delete(App("native.dll"));
        Fails("app/native.dll is absent");
    }

    [Fact]
    public void A_File_That_Is_No_Library_Fails()
    {
        File.WriteAllText(App("native.dll"), "an empty download");
        Fails("app/native.dll is no program or library of Windows");
    }

    [Fact]
    public void A_Folder_With_No_Shortcut_Fails()
    {
        File.SetAttributes(Shortcut, FileAttributes.Normal);
        File.Delete(Shortcut);
        Fails("3DEngine.lnk is absent");
    }

    [Fact]
    public void A_Shortcut_With_No_Relative_Path_Fails()
    {
        Link(@"C:\old\app\Client.Desktop.exe");
        Fails(@"3DEngine.lnk does not hold the path .\app\Client.Desktop.exe");
    }

    // Windows writes the full path into a shortcut that it can change, and then a copy of the folder starts the first program.
    [Fact]
    public void A_Shortcut_That_Windows_Can_Change_Fails()
    {
        File.SetAttributes(Shortcut, FileAttributes.Normal);
        Fails("3DEngine.lnk is not read-only");
    }

    private void Fails(string words)
    {
        var (code, text) = Check();
        Assert.Equal(1, code);
        Assert.Equal($"FAIL {words}", text.Trim());
    }

    // The program replaces a folder, so a file of a person in the old one stops it before it changes anything.
    [Theory]
    [InlineData("app/plate.3de")]
    [InlineData("app/appsettings.json")]
    [InlineData("notes.txt")]
    public void A_File_Of_A_Person_Is_Never_Removed(string name)
    {
        var file = Path.Combine(_folder, name);
        File.WriteAllText(file, "work");

        var (code, text) = Node("make-windows-folder.js", _folder);

        Assert.Equal(1, code);
        Assert.Contains($"holds files that this program did not make, for example {name}", text, StringComparison.Ordinal);
        Assert.Equal("work", File.ReadAllText(file));
    }

    // A folder of another program can have the same names.
    [Fact]
    public void A_Folder_With_No_List_Is_Not_Ours()
    {
        File.Delete(App("3DEngine.files.json"));

        var (code, text) = Node("make-windows-folder.js", _folder);

        Assert.Equal(1, code);
        Assert.Contains("holds files that this program did not make", text, StringComparison.Ordinal);
        Assert.True(File.Exists(App("Client.Desktop.exe")));
    }

    [Theory]
    [InlineData("a%20b", "%")]
    [InlineData("l'atelier", "'")]
    [InlineData("plan 図", "図")]
    public void A_Path_That_Dotnet_Or_The_Shortcut_Cannot_Hold_Is_Refused(string name, string sign)
    {
        var (code, text) = Node("make-windows-folder.js", Path.Combine(_folder, name));

        Assert.Equal(1, code);
        Assert.Contains($"holds \"{sign}\"", text, StringComparison.Ordinal);
    }

    // The publish takes seconds, and a person can write a file into the old folder in that time.
    [Theory]
    [InlineData(null)]
    [InlineData("app/plate.3de")]
    [InlineData("notes.txt")]
    public void The_New_Folder_Takes_The_Place_Only_When_The_Old_One_Holds_No_File_Of_A_Person(string? late)
    {
        var work = Directory.CreateDirectory(_folder + ".new").FullName;
        var before = work + "-before";
        try
        {
            File.WriteAllText(Path.Combine(work, "new"), "new");
            if (late is not null)
                File.WriteAllText(Path.Combine(_folder, late), "work");

            var start = new ProcessStartInfo("node", ["-e", "require('./eng/windows-folder/make-windows-folder.js').replace(...process.argv.slice(1))", work, _folder, before])
            {
                RedirectStandardError = true, UseShellExecute = false, WorkingDirectory = RepositoryFiles.Path(),
            };
            using var process = Process.Start(start)!;
            var text = process.StandardError.ReadToEnd();
            process.WaitForExit();

            Assert.False(Directory.Exists(before));
            Assert.Equal(late is null, process.ExitCode == 0);
            Assert.Equal(late is null, File.Exists(Path.Combine(_folder, "new")));
            Assert.Equal(late is not null, File.Exists(App("Client.Desktop.exe")));
            if (late is not null)
            {
                Assert.Contains($"for example {late}", text, StringComparison.Ordinal);
                Assert.Equal("work", File.ReadAllText(Path.Combine(_folder, late)));
            }
        }
        finally
        {
            if (Directory.Exists(work))
                Directory.Delete(work, recursive: true);
        }
    }

    // A package that is not on the PC must stop the program: the only source is the folder of the repository, so nothing is downloaded.
    [Fact]
    public void The_Folder_Gets_Its_Own_Net_And_Downloads_Nothing()
    {
        var start = new ProcessStartInfo("node", ["-p", "require('./eng/windows-folder/make-windows-folder.js').publishArguments('out').join('|')"])
        {
            RedirectStandardOutput = true, UseShellExecute = false, WorkingDirectory = RepositoryFiles.Path(),
        };
        using var process = Process.Start(start)!;
        var text = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();
        Assert.Contains("|-r|win-x64|--self-contained|true|", text, StringComparison.Ordinal);
        Assert.Contains($"|-p:RestoreSources={RepositoryFiles.Path("nuget")}|", text, StringComparison.Ordinal);
    }

    // The folder needs a program with no console, and "dotnet run" keeps the console with its lines.
    [Theory]
    [InlineData("-p:RuntimeIdentifier=win-x64", "WinExe")]
    [InlineData("-p:Configuration=Release", "Exe")]
    public void Only_The_Program_For_The_Folder_Has_No_Console(string option, string expected)
    {
        var start = new ProcessStartInfo("dotnet", ["msbuild", RepositoryFiles.Path("Client.Desktop", "Client.Desktop.csproj"), "-getProperty:OutputType", option]) { RedirectStandardOutput = true, UseShellExecute = false };
        using var process = Process.Start(start)!;
        Assert.Equal(expected, process.StandardOutput.ReadToEnd().Trim());
        process.WaitForExit();
    }
}
