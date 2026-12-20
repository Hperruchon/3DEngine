namespace ThreeDEngine.ImageTests;

// Finding V88 of the codebase review of 2026-11-06 (TASK-0623): the build output of the desktop held the native files of 32-bit
// x86 and of 32-bit ARM from the packages of SDL and of Dear ImGui. CLAUDE.md, determinism rule 5: no program ships a file of
// 32-bit x86. Directory.Build.targets removes these files; this test reads the output of this project and of the desktop.
public sealed class BuildOutputRuntimeTests
{
    private static readonly string[] Forbidden = ["win-x86", "linux-x86", "android-x86", "android-arm", "linux-arm", "win-arm"];

    public static TheoryData<string> Outputs()
    {
        var own = AppContext.BaseDirectory;
        var root = own;
        while (!File.Exists(Path.Combine(root, "3DEngine.sln")))
            root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                ?? throw new InvalidOperationException($"no 3DEngine.sln above {own}");
        var relative = Path.GetRelativePath(Path.Combine(root, "3DEngine.ImageTests"), own);
        return new TheoryData<string> { own, Path.Combine(root, "3DEngine", relative) };
    }

    [Theory]
    [MemberData(nameof(Outputs))]
    public void The_Build_Output_Holds_No_Native_File_Of_A_32_Bit_Runtime(string output)
    {
        var runtimes = Path.Combine(output, "runtimes");
        Assert.True(Directory.Exists(runtimes), $"{runtimes} does not exist, so the test reads nothing");
        var found = Directory.GetDirectories(runtimes).Select(Path.GetFileName).Where(name => Forbidden.Contains(name)).ToArray();
        Assert.Empty(found);
        Assert.Contains("win-x64", Directory.GetDirectories(runtimes).Select(Path.GetFileName));
    }
}
