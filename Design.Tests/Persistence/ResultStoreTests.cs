using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Tests.Analysis;
using Design.Values;

namespace Design.Tests.Persistence;

// ADR-0605 items 2 to 5 (row B2.2, TASK-1206): the key, the text and the store of the results.
public sealed class ResultStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("results-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static CalculationResult Of(double length, string query = "TestLength")
        => new(query, 1, "v0.1", new string('a', 64), new DateTime(2026, 12, 25, 8, 30, 0, DateTimeKind.Utc), LengthCalculation.Answer([length]));

    private static double LengthOf(CalculationResult? result) => result!.Answer.Lines[0].Numbers[0].Value;

    // The proof of the row: a write that is cut in its middle leaves the old file, and the new result stays in the session.
    [Fact]
    public void A_Cut_In_The_Middle_Of_A_Write_Leaves_The_Old_File()
    {
        var cuts = false;
        var store = new ResultStore(path => new CutStream(path, () => cuts));
        store.MoveTo(_folder);
        Assert.Null(store.Write("a", Of(10)));
        var old = File.ReadAllBytes(Path.Combine(_folder, "a.json"));

        cuts = true;
        Assert.Contains("the power went off", store.Write("a", Of(20)), StringComparison.Ordinal);

        Assert.Equal(old, File.ReadAllBytes(Path.Combine(_folder, "a.json")));
        Assert.Equal(20, LengthOf(store.Read("a")));
        Assert.Equal(["a.json"], Directory.GetFiles(_folder).Select(Path.GetFileName));

        // A program that ends in the write leaves its scratch file. The next open reads the old result and removes that file.
        File.WriteAllBytes(Path.Combine(_folder, "a.0.tmp"), old[..20]);
        var next = new ResultStore();
        next.MoveTo(_folder);
        Assert.Equal(10, LengthOf(next.Read("a")));
        Assert.False(File.Exists(Path.Combine(_folder, "a.0.tmp")));
    }

    [Fact]
    public void A_Result_Comes_Back_With_Each_Of_Its_Members()
    {
        var answer = LengthCalculation.Answer([0.1, 1e-300]) with { Lines = [new ResultLine("é", Verdict.Refused, "too short", [new ResultNumber("n", -0.1, "N")])] };
        var result = Of(1) with { Answer = answer };

        var read = ResultText.Read(ResultText.Of(result))!;

        Assert.Equal(ResultText.Of(result), ResultText.Of(read));
        Assert.Equal((Verdict.Refused, "too short", -0.1), (read.Answer.Verdict, read.Answer.Lines[0].Reason, read.Answer.Lines[0].Numbers[0].Value));
        Assert.Equal((result.Date, DateTimeKind.Utc, "v0.1", 120), (read.Date, read.Date.Kind, read.App, read.Answer.PointsPerSecond));
        Assert.Equal([0.1, 1e-300], read.Answer.Curves[0].Points);
    }

    [Fact]
    public void A_Damaged_File_Or_Another_Format_Is_No_Result()
    {
        var store = new ResultStore();
        store.MoveTo(_folder);
        store.Write("a", Of(10));
        var file = Path.Combine(_folder, "a.json");
        var text = File.ReadAllText(file);

        foreach (var damaged in new[] { "", "[]", "null", text[..(text.Length / 2)], text.Replace("\"format\":1", "\"format\":2", StringComparison.Ordinal), text.Replace("\"lines\"", "\"other\"", StringComparison.Ordinal), text.Replace("\"value\":10", "\"value\":1e999", StringComparison.Ordinal) })
        {
            File.WriteAllText(file, damaged);
            Assert.Null(store.Read("a"));
        }

        // The word of the file has no effect: the lines give it.
        File.WriteAllText(file, text.Replace("\"name\":\"body 0\",\"verdict\":\"good\"", "\"name\":\"body 0\",\"verdict\":\"depends\"", StringComparison.Ordinal));
        Assert.Equal(Verdict.Depends, store.Read("a")!.Answer.Verdict);
        Assert.Null(store.Read("absent"));
        Assert.Null(store.Read("../a"));
        Assert.Throws<ArgumentException>(() => store.Write("../a", Of(1)));
    }

    // With no file, the result stays in the session, and it goes to a file when the project gets one.
    [Fact]
    public void A_Result_With_No_File_Stays_In_The_Session()
    {
        var store = new ResultStore();
        Assert.NotNull(store.Write("a", Of(10)));
        Assert.Equal(10, LengthOf(store.Read("a")));

        store.MoveTo(_folder);

        Assert.Equal(10, LengthOf(ResultText.Read(File.ReadAllBytes(Path.Combine(_folder, "a.json")))));
        store.Close();
        Assert.NotNull(store.Write("a", Of(20)));
        Assert.Equal(10, LengthOf(ResultText.Read(File.ReadAllBytes(Path.Combine(_folder, "a.json")))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Results_Go_To_The_New_Folder(bool keep)
    {
        var (old, next) = (Path.Combine(_folder, "old"), Path.Combine(_folder, "next"));
        var store = new ResultStore();
        store.MoveTo(old);
        store.Write("a", Of(10));

        store.MoveTo(next, keep);

        Assert.True(File.Exists(Path.Combine(next, "a.json")));
        Assert.Equal(keep, Directory.Exists(old));
        Assert.Equal(10, LengthOf(store.Read("a")));
    }

    // A folder that cannot be made: the old file stays, and the session still gives its result.
    [Fact]
    public void A_Move_That_Fails_Loses_No_Result()
    {
        var old = Path.Combine(_folder, "old");
        var store = new ResultStore();
        store.MoveTo(old);
        store.Write("a", Of(10));
        File.WriteAllText(Path.Combine(_folder, "file"), "");

        store.MoveTo(Path.Combine(_folder, "file"));

        Assert.True(File.Exists(Path.Combine(old, "a.json")));
        Assert.Equal(10, LengthOf(store.Read("a")));
    }

    // A result that is too large for a file does not replace the old file, which the store could then not read.
    [Fact]
    public void A_Result_That_Is_Too_Large_Leaves_The_Old_File()
    {
        var store = new ResultStore(most: 1000);
        store.MoveTo(_folder);
        Assert.Null(store.Write("a", Of(10)));

        Assert.Contains("1000 at most", store.Write("a", Of(20) with { Answer = LengthCalculation.Answer(Enumerable.Repeat(20.0, 100)) }), StringComparison.Ordinal);

        Assert.Equal(20, LengthOf(store.Read("a")));
        Assert.Equal(10, LengthOf(ResultText.Read(File.ReadAllBytes(Path.Combine(_folder, "a.json")))));
    }

    // A save tries a result of the session again, also in the same folder, and no older result stays in the last folder.
    [Fact]
    public void A_Save_Writes_The_Results_Of_The_Session_Again()
    {
        var cuts = false;
        var (old, next) = (Path.Combine(_folder, "old"), Path.Combine(_folder, "next"));
        var store = new ResultStore(path => new CutStream(path, () => cuts));
        store.MoveTo(old);
        store.Write("a", Of(10));
        cuts = true;
        store.Write("a", Of(20));
        cuts = false;
        store.MoveTo(old);
        Assert.Equal(20, LengthOf(ResultText.Read(File.ReadAllBytes(Path.Combine(old, "a.json")))));

        cuts = true;
        store.Write("a", Of(30));
        cuts = false;
        store.MoveTo(next);
        Assert.Equal(30, LengthOf(ResultText.Read(File.ReadAllBytes(Path.Combine(next, "a.json")))));
        Assert.False(Directory.Exists(old));
    }

    [Fact]
    public void The_Key_Follows_Each_Value_And_Its_Place()
    {
        static string Key(Action<CalculationInputs> add, string query = "Q", int method = 1)
        {
            var inputs = new CalculationInputs(query, method);
            add(inputs);
            return inputs.Key();
        }

        var keys = new[]
        {
            Key(_ => { }),
            Key(_ => { }, query: "R"),
            Key(_ => { }, method: 2),
            Key(inputs => inputs.Add((double?)null)),
            Key(inputs => inputs.Add(0.0)),
            Key(inputs => inputs.Add(Math.BitIncrement(1.0))),
            Key(inputs => inputs.Add(1.0)),
            Key(inputs => { inputs.Add(1.0); inputs.Add(2.0); }),
            Key(inputs => { inputs.Add(2.0); inputs.Add(1.0); }),
            Key(inputs => { inputs.Add("ab"); inputs.Add("c"); }),
            Key(inputs => { inputs.Add("a"); inputs.Add("bc"); }),
        };

        Assert.Equal(keys.Length, keys.Distinct().Count());
        Assert.Equal(Key(inputs => inputs.Add(0.0)), Key(inputs => inputs.Add(-0.0)));
        Assert.Equal(64, keys[0].Length);
        Assert.Throws<ArgumentException>(() => Key(inputs => inputs.Add(double.NaN)));
    }

    // The word of the whole: the worst line, and a self check that fails comes before each word.
    [Fact]
    public void The_Word_Of_An_Answer_Comes_From_Its_Lines_And_Its_Self_Checks()
    {
        static ResultLine Line(Verdict verdict) => new("a", verdict, null, []);

        Assert.Equal(Verdict.Good, new CalculationAnswer([Line(Verdict.Good)]).Verdict);
        Assert.Equal(Verdict.Refused, new CalculationAnswer([Line(Verdict.Good), Line(Verdict.Refused)]).Verdict);
        Assert.Equal(Verdict.NotVerified, new CalculationAnswer([]).Verdict);
        Assert.Equal(Verdict.NotVerified, new CalculationAnswer([Line(Verdict.Refused)]) { SelfChecks = [new SelfCheck("energy", false)] }.Verdict);
        var lines = new List<ResultLine> { Line(Verdict.Good) };
        var copied = new CalculationAnswer(lines);
        lines.Clear();
        Assert.Single(copied.Lines);
        Assert.Throws<ArgumentException>(() => new ResultNumber("a", double.NaN, "mm"));
        Assert.Throws<ArgumentException>(() => new ResultCurve("a", "mm", [double.PositiveInfinity]));
    }

    // Writes a half of the bytes, then fails.
    private sealed class CutStream(string path, Func<bool> cuts) : FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)
    {
        public override void Write(byte[] array, int offset, int count)
        {
            base.Write(array, offset, cuts() ? count / 2 : count);
            Flush();
            if (cuts())
                throw new IOException("the power went off");
        }
    }
}
