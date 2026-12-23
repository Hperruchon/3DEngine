using System.IO.Compression;
using System.Text.RegularExpressions;

namespace Engine.Tests.Governance;

// Finding C2 of the council of 2026-12-04 (phase P0.211, TASK-0512, ADR-0208, the answer C2 A of the owner). Anti-objective 16
// of the charter of that day named seven platforms. The pipeline built four of them, and it hashed three of them and the emulator. No gate compared the
// text with the pipeline. This gate compares these lists:
//
// - the supported platforms of `docs/limits.md` and of `CLAUDE.md`;
// - the runtime identifiers that `.github/workflows/build-manifold-native.yml` builds, and the folders `runtimes/` of the
//   native package in `nuget/` that the build consumes;
// - the runners of the job "Gate" of `.github/workflows/ci.yml`, whose determinism test writes the hash, and the runners that
//   `eng/compare-determinism.js` compares;
// - the emulator: the job "android-emulator" runs `eng/android/smoke-emulator.sh`, and the script compares its hash;
// - the platform that a person proves with the reference phone.
//
// Each sentence comes from the section "The platforms" of docs/limits.md only. Until TASK-0638 (ADR-0288) the sentences were
// anti-objective 16 of docs/CHARTER.md.
public class SupportedPlatformsGateTests
{
    private static readonly Regex Rid = new(@"\b(?:win|linux|osx|android)-(?:x64|arm64|x86|arm)\b", RegexOptions.Compiled);

    // The runtime identifier of each runner of GitHub that the job "Gate" uses. The image macos-latest is arm64; the step
    // "Report the runner" of the job prints the architecture of each runner.
    private static readonly Dictionary<string, string> Runner = new(StringComparer.Ordinal)
    {
        ["windows-latest"] = "win-x64",
        ["ubuntu-latest"] = "linux-x64",
        ["macos-latest"] = "osx-arm64",
    };

    private const string Emulator = "android-x64";

    private static string[] Sorted(IEnumerable<string> items) => items.Distinct().Order(StringComparer.Ordinal).ToArray();

    private static string[] Rids(string text) => Sorted(Rid.Matches(text).Select(m => m.Value));

    // The text from the start to the end of its sentence, in one line.
    private static string Sentence(string flat, string start, string where)
    {
        var index = flat.IndexOf(start, StringComparison.Ordinal);
        Assert.True(index >= 0, $"{where}: the sentence that starts with \"{start}\" is not found.");
        var end = flat.IndexOf(". ", index, StringComparison.Ordinal);
        return flat[index..(end < 0 ? flat.Length : end)];
    }

    // The section "The platforms" of docs/limits.md, from its heading to the next heading, in one line.
    private static string Platforms(string limits)
    {
        var flat = Regex.Replace(limits, @"\s+", " ");
        var start = flat.IndexOf(" ## The platforms ", StringComparison.Ordinal);
        Assert.True(start >= 0, "docs/limits.md has no section \"The platforms\".");
        var end = flat.IndexOf(" ## ", start + 1, StringComparison.Ordinal);
        var section = flat[start..(end < 0 ? flat.Length : end)];
        Assert.True(section.Contains("**A replay gives the same result on each supported platform.**", StringComparison.Ordinal),
            "docs/limits.md, section \"The platforms\", does not say \"A replay gives the same result on each supported platform\".");
        return section;
    }

    // A job of a workflow, from its line "  name:" to the next job.
    private static string Job(string workflow, string name)
    {
        var text = workflow.Replace("\r\n", "\n", StringComparison.Ordinal);
        var start = Regex.Match(text, $@"^  {Regex.Escape(name)}:\n", RegexOptions.Multiline);
        Assert.True(start.Success, $".github/workflows/ci.yml has no job \"{name}\".");
        var next = Regex.Match(text[(start.Index + start.Length)..], @"^  [\w-]+:\n", RegexOptions.Multiline);
        return next.Success ? text.Substring(start.Index, start.Length + next.Index) : text[start.Index..];
    }

    internal sealed record Lists(
        string[] Supported, string[] Proved, string[] Emulated, string[] Person, string[] Claude,
        string[] Built, string[] Packaged, string[] Hashed, string[] Compared, bool EmulatorJob, bool EmulatorCompared);

    internal static Lists Read(string limits, string claude, string native, string[] packaged, string ci, string compare)
    {
        var section = Platforms(limits);
        var supported = Rids(Sentence(section, "The supported platforms are", "docs/limits.md"));
        var proved = Rids(Sentence(section, "The pipeline proves the property on", "docs/limits.md"));
        var emulated = Rids(Sentence(section, "It also proves it on", "docs/limits.md"));
        var person = Rids(Sentence(section, "A person proves it on", "docs/limits.md"));
        var claudeList = Rids(Sentence(Regex.Replace(claude, @"\s+", " "), "A replay must give the same result on each supported platform", "CLAUDE.md"));

        var built = Sorted(Regex.Matches(native, @"rid:\s*([\w-]+)").Select(m => m.Groups[1].Value));

        var matrix = Regex.Match(Job(ci, "gate"), @"os:\s*\[([^\]]*)\]");
        Assert.True(matrix.Success, "The job \"gate\" of .github/workflows/ci.yml has no matrix \"os: [...]\".");
        var runners = matrix.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var unknown = runners.Where(r => !Runner.ContainsKey(r)).ToArray();
        Assert.True(unknown.Length == 0, $"The gate does not know the platform of the runner {string.Join(", ", unknown)}. Add it to the table Runner.");
        var hashed = Sorted(runners.Select(r => Runner[r]));

        var desktop = Regex.Match(compare, @"const desktop = \[([^\]]*)\]");
        Assert.True(desktop.Success, "eng/compare-determinism.js has no list \"const desktop = [...]\".");
        var compared = Sorted(Regex.Matches(desktop.Groups[1].Value, @"'([\w-]+)'").Select(m => m.Groups[1].Value)
            .Select(r => Runner.TryGetValue(r, out var rid) ? rid : r));

        var emulatorJob = Job(ci, "android-emulator").Contains("eng/android/smoke-emulator.sh", StringComparison.Ordinal);
        var emulatorCompared = compare.Contains($"'{Emulator}'", StringComparison.Ordinal);

        return new Lists(supported, proved, emulated, person, claudeList, built, Sorted(packaged), hashed, compared, emulatorJob, emulatorCompared);
    }

    internal static List<string> Problems(Lists lists)
    {
        var problems = new List<string>();
        void Equal(string what, string[] expected, string[] actual)
        {
            if (!expected.SequenceEqual(actual))
                problems.Add($"{what}: [{string.Join(", ", actual)}], expected [{string.Join(", ", expected)}]");
        }

        Equal("CLAUDE.md, section \"Determinism rules\"", lists.Supported, lists.Claude);
        Equal("the platforms that the pipeline proves (docs/limits.md) and the runners of the job \"Gate\" (ci.yml)", lists.Proved, lists.Hashed);
        Equal("the runners that eng/compare-determinism.js compares and the runners of the job \"Gate\"", lists.Hashed, lists.Compared);
        Equal("the platform of the emulator (docs/limits.md)", [Emulator], lists.Emulated);
        Equal("the supported platforms, less the platforms that the pipeline proves, and the platform that a person proves",
            Sorted(lists.Supported.Except(lists.Proved)), lists.Person);
        Equal("the runtime identifiers of the native package in nuget/ and of build-manifold-native.yml", lists.Built, lists.Packaged);
        foreach (var rid in lists.Proved.Except(lists.Supported))
            problems.Add($"the pipeline proves {rid}, which is not a supported platform");
        foreach (var rid in lists.Supported.Concat(lists.Emulated).Except(lists.Built))
            problems.Add($"{rid} is in docs/limits.md, and build-manifold-native.yml builds no native library for it");
        foreach (var rid in lists.Built.Except(lists.Supported).Except([Emulator]))
            problems.Add($"build-manifold-native.yml builds {rid}, which is not a supported platform");
        if (!lists.EmulatorJob)
            problems.Add("the job \"android-emulator\" of ci.yml does not run eng/android/smoke-emulator.sh");
        if (!lists.EmulatorCompared)
            problems.Add($"eng/compare-determinism.js does not compare the hash of {Emulator}");
        return problems;
    }

    // The runtime identifiers of the folders runtimes/ of each native package of Manifold in nuget/.
    private static string[] PackagedRids()
    {
        var packages = Directory.GetFiles(RepositoryFiles.Path("nuget"), "Engine.Geometry.Manifold.Native.*.nupkg");
        Assert.True(packages.Length == 1, $"nuget/ must hold one native package of Manifold; it holds {packages.Length}.");
        using var zip = ZipFile.OpenRead(packages[0]);
        return Sorted(zip.Entries.Select(entry => entry.FullName.Split('/'))
            .Where(parts => parts.Length > 2 && parts[0] == "runtimes")
            .Select(parts => parts[1]));
    }

    [Fact]
    public void The_Supported_Platforms_Of_The_Limits_Agree_With_The_Builds_And_The_Hashes_Of_The_Pipeline()
    {
        var lists = Read(
            RepositoryFiles.Read("docs", "limits.md"),
            RepositoryFiles.Read("CLAUDE.md"),
            RepositoryFiles.Read(".github", "workflows", "build-manifold-native.yml"),
            PackagedRids(),
            RepositoryFiles.Read(".github", "workflows", "ci.yml"),
            RepositoryFiles.Read("eng", "compare-determinism.js"));

        Assert.NotEmpty(lists.Supported);
        var problems = Problems(lists);
        Assert.True(
            problems.Count == 0,
            "docs/limits.md, section \"The platforms\", and ADR-0208: the section names each supported platform and how each one "
            + "is proved, and the pipeline must agree.\n  " + string.Join("\n  ", problems));
    }

    // The checks on their own cases, so that a pass of the gate above is evidence.
    [Theory]
    [InlineData("none", 0)]
    [InlineData("limits.md names linux-arm64", 3)]
    [InlineData("CLAUDE.md names osx-x64", 1)]
    [InlineData("ci drops macos-latest", 2)]
    [InlineData("no person proves android-arm64", 1)]
    [InlineData("the native build drops android-arm64", 2)]
    [InlineData("the package drops linux-x64", 1)]
    [InlineData("the emulator job is gone", 1)]
    [InlineData("the script does not compare the emulator", 1)]
    [InlineData("another section holds the sentence", 5)]
    [InlineData("another job has the matrix", 0)]
    public void Each_Disagreement_Is_A_Problem(string change, int expected)
    {
        var limits = "# Limits\n\n## The geometry\nThe text.\n\n## The platforms\n**A replay gives the same result on each supported platform.** The supported platforms are win-x64, linux-x64, "
            + "osx-arm64 and android-arm64. The pipeline proves the property on win-x64, linux-x64 and osx-arm64. It also proves it on "
            + "android-x64 in the emulator. A person proves it on android-arm64 with the phone. The end.\n\n## Opened\n";
        var claude = "A replay must give the same result on each supported platform: win-x64, linux-x64, osx-arm64 and android-arm64.\n";
        var native = "rid: win-x64,\nrid: linux-x64,\nrid: osx-arm64,\nrid: android-arm64,\nrid: android-x64,\n";
        string[] packaged = ["android-arm64", "android-x64", "linux-x64", "osx-arm64", "win-x64"];
        var ci = "jobs:\n  gate:\n    strategy:\n      matrix:\n        os: [ubuntu-latest, windows-latest, macos-latest]\n"
            + "  android-emulator:\n    steps:\n      - run: bash eng/android/smoke-emulator.sh\n";
        var compare = "const desktop = ['ubuntu-latest', 'windows-latest', 'macos-latest'];\nconst all = [...desktop, 'android-x64'];";

        switch (change)
        {
            case "limits.md names linux-arm64": limits = limits.Replace("osx-arm64 and android-arm64. The pipeline", "osx-arm64, linux-arm64 and android-arm64. The pipeline"); break;
            case "CLAUDE.md names osx-x64": claude = claude.Replace("osx-arm64", "osx-arm64, osx-x64"); break;
            case "ci drops macos-latest": ci = ci.Replace(", macos-latest]", "]"); break;
            case "no person proves android-arm64": limits = limits.Replace("A person proves it on android-arm64", "A person proves it on nothing"); break;
            case "the native build drops android-arm64": native = native.Replace("rid: android-arm64,\n", ""); break;
            case "the package drops linux-x64": packaged = ["android-arm64", "android-x64", "osx-arm64", "win-x64"]; break;
            case "the emulator job is gone": ci = ci.Replace("eng/android/smoke-emulator.sh", "eng/android/other.sh"); break;
            case "the script does not compare the emulator": compare = compare.Replace(", 'android-x64'", ""); break;
            // The sentence of the supported platforms moves to the section before, so the section names fewer platforms.
            case "another section holds the sentence":
                limits = limits.Replace("The text.", "The supported platforms are win-x64, linux-x64, osx-arm64 and android-arm64. The text.")
                    .Replace("The supported platforms are win-x64, linux-x64, osx-arm64 and android-arm64. The pipeline", "The supported platforms are win-x64 and android-arm64. The pipeline");
                break;
            // A matrix of another job before the job "gate" does not count.
            case "another job has the matrix": ci = "jobs:\n  other:\n    strategy:\n      matrix:\n        os: [ubuntu-latest]\n" + ci[6..]; break;
        }

        Assert.Equal(expected, Problems(Read(limits, claude, native, packaged, ci, compare)).Count);
    }
}
