using System.Globalization;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fits;
using Design.Contracts.Handlers;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Making;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;

namespace Design.Tests.Making;

// ADR-0827 (row B7.9, TASK-1660): the errors of a process from the parts that a person made and measured, and the word that they permit.
public sealed class MeasuringPieceTests
{
    private const string Five = "10.04, 10.06, 10.05, 10.07, 10.03", FiveSlots = "9.94, 9.96, 9.95, 9.93, 9.97";
    private const string FineTo200 = "insideLow value -0.03 measured 200;insideHigh value 0.03 measured 200;outsideLow value -0.03 measured 200;outsideHigh value 0.03 measured 200";
    private static readonly FitRange Slide = new(0.14, 0.52);

    private static MeasuredSizes Of(string lengths) => new(10, [.. lengths.Split(',').Select(length => double.Parse(length, CultureInfo.InvariantCulture))]);

    private static PartError Error(MeasuredSizes sizes) => PartError.OfLimits(sizes.Limits!.Low, sizes.Limits.High, ValueState.Measured, measured: true);

    [Theory]
    [InlineData("M7-13", 1, 5, new[] { 0.33 })]
    [InlineData("M7-14", 2, 5, new[] { 0.33, 0.43 })]
    public void The_Measures_Give_The_Limits_And_The_Words_Of_The_Case(string id, int times, int more, double[] drawnGaps)
    {
        var test = MakingCase.Read(id);
        var (tongues, slots) = (Of(string.Join(',', Enumerable.Repeat(Five, times))), Of(string.Join(',', Enumerable.Repeat(FiveSlots, times))));
        test.Is("s of the tongues", tongues.Limits!.Spread);
        test.Is("outside, low", tongues.Limits.Low);
        test.Is("outside, high", tongues.Limits.High);
        if (times == 1)
        {
            test.Is("inside, low", slots.Limits!.Low);
            test.Is("inside, high", slots.Limits.High);
        }

        foreach (var drawn in drawnGaps)
        {
            var (gap, name) = (new MadeGap(drawn, Slide, Error(slots), Error(tongues)), string.Create(CultureInfo.InvariantCulture, $"drawn {drawn}"));
            test.Is($"{name} becomes, low", gap.Worst.Low);
            test.Is($"{name} becomes, high", gap.Worst.High);
            test.Is($"{name}: answer", Verdicts.Token(gap.Word()));
            var permitted = gap.PermittedDrawn();
            Assert.Equal(times == 1, permitted is null);
            test.Is("permitted drawn gap, low", permitted?.Low ?? Slide.Minimum - (gap.Worst.Low!.Value - drawn));
            test.Is("permitted drawn gap, high", permitted?.High ?? Slide.Maximum - (gap.Worst.High!.Value - drawn));
        }

        Assert.Equal(more, tongues.More);
        // CheckMaking says the words of the app: the next test has them.
        test.Whole(times == 1 ? ["what the app says"] : []);
    }

    // M7-15, and the limits again in a second way: the spread from each pair of measures. A number between two lines has the larger factor.
    [Fact]
    public void Each_Number_Of_Measures_Has_Its_Factor()
    {
        var test = MakingCase.Read("M7-15");
        var (random, last) = (new Random(79), double.PositiveInfinity);
        for (var count = 1; count <= MeasuredSizes.Most; count++)
        {
            var lengths = Enumerable.Range(0, count).Select(_ => 9.8 + (0.4 * random.NextDouble())).ToList();
            var sizes = new MeasuredSizes(10, lengths, 0.02);
            if (count < MeasuredSizes.Fewest)
            {
                Assert.Equal((null, 5 - count), (sizes.Limits, sizes.More));
                continue;
            }

            var found = sizes.Limits!;
            if (test.Names.Contains($"k for {count} values, 95 percent, 95 percent"))
                test.Is($"k for {count} values, 95 percent, 95 percent", found.Factor);
            else
                Assert.Equal(last, found.Factor);
            last = found.Factor;
            var pairs = lengths.SelectMany((a, i) => lengths.Skip(i + 1).Select(b => (a - b) * (a - b))).Sum();
            var width = (found.Factor * Math.Sqrt(pairs / count / (count - 1))) + 0.02;
            Assert.Equal((lengths.Average() - 10 - width, lengths.Average() - 10 + width), (found.Low, found.High), (a, b) => Math.Abs(a.Item1 - b.Item1) + Math.Abs(a.Item2 - b.Item2) < 1e-9);
            Assert.Equal(Math.Min(5, 20 - count), sizes.More);
        }

        // The table has no other confidence.
        test.Whole("k for 43 values, 90 percent, 99 percent");
    }

    private static async Task<Guid> Apply(PlantedObjects objects, IReadOnlyList<CommandStep> steps)
    {
        var registry = new CommandRegistry();
        HandlerCatalog.RegisterAll(registry, new QueryRegistry());
        foreach (var step in steps)
        {
            Assert.True(registry.TryFind(step.Name, step.SchemaVersion, out var handler));
            var result = await objects.Session.Apply(handler.Create(new CommandInput(step.Parameters, step.CommandId, null)));
            Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        }

        return steps[^1].CommandId;
    }

    // With no measure the answer is the piece to print. Two bars and seven tongues, by hand.
    [NativeManifoldFact]
    public async Task With_No_Measure_The_Answer_Is_The_Piece()
    {
        using var objects = new PlantedObjects();
        var answer = await objects.Asked<MeasuredErrorsInfo>(new GetMeasuredErrorsQuery { ProcessId = await CheckMakingTests.Own(objects, CheckMakingTests.Grade(9)) });
        Assert.Equal([5, 5], answer.Sides.Select(side => side.More));
        Assert.Empty(answer.Steps);
        Assert.Equal(8000 + 4000 + (7 * 2000), (await objects.Asked<MassProperties>(new GetMassPropertiesQuery { BodyId = await Apply(objects, answer.Piece) })).Volume, 1e-3);
    }

    // The check of the parts has the same word before the measures and after five of them that say too little.
    [NativeManifoldFact]
    public async Task The_Measures_Of_A_Person_Make_A_Gap_Good()
    {
        using var gap = new MadeSlide(await Start(20));
        Assert.Equal(("depends", MakingReason.PartsDecide), await gap.Word());
        await gap.Measured(FiveSlots, Five);
        Assert.Equal(("depends", MakingReason.MeasuredErrors), await gap.Word());
        await gap.Measured($"{FiveSlots},{FiveSlots}", $"{Five},{Five}");
        Assert.Equal(("good", null), await gap.Word());
    }

    // Each text of measures is "size: slot / tongue", five times each. The error of a part is between the ones of shorter and of longer parts.
    [NativeManifoldTheory]
    [InlineData("10:10/10", 60, 0.33, "depends", MakingReason.LongSize)]
    [InlineData("10:10/10;100:100/100", 60, 0.33, "good", null)]
    [InlineData("10:10/10;100:100/100", 120, 0.33, "depends", MakingReason.LongSize)]
    [InlineData("10:10/9.92;100:100/99.2", 49.6, 0.3, "depends", MakingReason.MeasuredErrors)]
    [InlineData("10:10/10;200:200/199.5", 51, 0.33, "depends", MakingReason.MeasuredErrors)]
    [InlineData("45:45/44.6;10:9.99/9.95", 45, 0.33, "depends", MakingReason.MeasuredErrors)]
    [InlineData("10:10/10;75:75/74.5;200:200/200", 76, 0.33, "depends", MakingReason.MeasuredErrors)]
    [InlineData("10:10/10;200:200/200", 60, 3, "refused", MakingReason.OutOfRange)]
    public async Task A_Longer_Part_Needs_Its_Own_Measures(string measures, double size, double drawn, string word, string? reason)
    {
        using var gap = new MadeSlide(await Start(size, drawn));
        foreach (var item in measures.Split(';').Select(text => text.Split(':', '/')))
            await gap.Measured(string.Join(',', Enumerable.Repeat(item[1], 5)), string.Join(',', Enumerable.Repeat(item[2], 5)), double.Parse(item[0], CultureInfo.InvariantCulture));
        Assert.Equal((word, reason), await gap.Word());
    }

    // The sheet has the four measured limits of 0.03 mm. "Text" adds limits to it, and "given" adds them by commands: key, side of the value, number, state
    // and length. "Again" gives new measures of 10 mm after them. Each long limit counts, with one side, with each state, and also after the new measures.
    [NativeManifoldTheory]
    [InlineData("insideHigh value 0.03 typed;outsideHigh value 0.03 typed", "", false, 200, "depends", MakingReason.LongSize)]
    [InlineData("outsideLow value -0.6 measured 75;" + FineTo200, "", false, 70, "depends", MakingReason.MeasuredErrors)]
    [InlineData("outsideLow value -0.6 typed 75;" + FineTo200, "", false, 70, "depends", MakingReason.PartsDecide)]
    [InlineData("outsideLow value -0.8 typed 100;outsideHigh value -0.7 typed 100", "", false, 45, "depends", MakingReason.PartsDecide)]
    [InlineData("outsideLow value -0.8 measured 100;outsideHigh value -0.7 measured 100", "", true, 45, "depends", MakingReason.MeasuredErrors)]
    [InlineData("", "outsideLow low -0.03 measured 100", false, 20, "good", null)]
    [InlineData("", "outsideLow low -0.03 measured 100", false, 80, "depends", MakingReason.LongSize)]
    [InlineData("", "outsideHigh high 0.03 measured 100", false, 80, "depends", MakingReason.LongSize)]
    [InlineData("insideLow value -0.03 typed 100;insideHigh value 0.03 typed 100;outsideLow value -0.03 typed 100;outsideHigh value 0.03 typed 100", "", false, 80, "depends", MakingReason.LongSize)]
    public async Task Each_Long_Limit_Counts(string text, string given, bool again, double size, string word, string? reason)
    {
        static List<string[]> Read(string limits) => [.. limits.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(limit => limit.Split(' '))];
        static string? UpTo(string[] limit) => limit.Length > 4 ? $"up to {limit[4]} mm" : null;
        var added = Read(text);
        var values = Read("insideLow value -0.03 measured;insideHigh value 0.03 measured;outsideLow value -0.03 measured;outsideHigh value 0.03 measured")
            .Where(limit => !added.Exists(other => other[0] == limit[0] && other.Length == 4)).Concat(added).Select(limit => CheckMakingTests.Value(limit[0], limit[2], "mm", limit[3], UpTo(limit)));
        using var gap = new MadeSlide(await Start(size, 0.33, [.. values]));
        foreach (var limit in Read(given))
            await gap.Given(new SetDataValueCommand { SheetId = gap.Process, Key = limit[0], Low = limit[1] == "low" ? limit[2] : null, High = limit[1] == "high" ? limit[2] : null, Unit = "mm", State = limit[3], Condition = UpTo(limit), Source = "Test." });
        if (again)
            await gap.Measured("10.01, 10.01, 10.01, 10.01, 10.01", "10.02, 10.02, 10.02, 10.02, 10.02");
        Assert.Equal((word, reason), await gap.Word());
    }

    private static async Task<(PlantedObjects Objects, Guid Process, Guid Box, Guid Lid)> Start(double size, double drawn = 0.43, params string[] values)
    {
        var objects = new PlantedObjects();
        var process = await CheckMakingTests.Own(objects, values.Length > 0 ? values : CheckMakingTests.Grades(8, 14, 8, 14));
        var (box, lid) = await CheckMakingTests.Slide(objects, size + drawn, size, FitRecord.SlideWide, 0.14, 0.52);
        await CheckMakingTests.Material(objects, box, lid);
        await CheckMakingTests.Way(objects, box, process);
        await CheckMakingTests.Way(objects, lid, process);
        return (objects, process, box, lid);
    }

    private sealed class MadeSlide((PlantedObjects Objects, Guid Process, Guid Box, Guid Lid) made) : IDisposable
    {
        public Guid Process => made.Process;

        public async Task Given(Command command) => Assert.Equal(CommandStatus.Applied, (await made.Objects.Session.Apply(command)).Status);

        public async Task<(string, string?)> Word()
        {
            var line = Assert.Single((await made.Objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{made.Box},{made.Lid}" })).Lines);
            return (line.Verdict, line.Reason);
        }

        public async Task Measured(string slots, string tongues, double? size = null)
        {
            var query = new GetMeasuredErrorsQuery { ProcessId = made.Process, Slots = slots, Tongues = tongues, Size = size };
            await Apply(made.Objects, (await made.Objects.Asked<MeasuredErrorsInfo>(query)).Steps);
            // The same measures again change nothing.
            Assert.Empty((await made.Objects.Asked<MeasuredErrorsInfo>(query)).Steps);
        }

        public void Dispose() => made.Objects.Dispose();
    }

    [Fact]
    public async Task A_Wrong_Measure_Is_Refused_And_A_Limit_Is_Rounded_To_The_Outside()
    {
        using var objects = new PlantedObjects();
        var process = await CheckMakingTests.Own(objects, CheckMakingTests.Grade(9));
        async Task<string?> Code(string slots, double? size = null, double? calliper = null, Guid? sheet = null)
            => (await objects.Session.Query<MeasuredErrorsInfo>(new GetMeasuredErrorsQuery { ProcessId = sheet ?? process, Slots = slots, Size = size, Calliper = calliper })).Error?.Code;

        foreach (var wrong in new[] { "9,94;9,96", "9.94,", "0, 1", "-9.9", "NaN", "1e3", string.Join(',', Enumerable.Repeat("10", 21)) })
            Assert.Equal("E-DATA-VALUE-INVALID", await Code(wrong));
        Assert.Equal(("E-DATA-VALUE-INVALID", "E-DATA-VALUE-INVALID", "E-DATA-NOT-FOUND"), (await Code("5.01", 5), await Code("10", null, double.NaN), await Code("10", null, null, Guid.NewGuid())));

        var steps = (await objects.Asked<MeasuredErrorsInfo>(new GetMeasuredErrorsQuery { ProcessId = process, Slots = FiveSlots, Tongues = "10.1" })).Steps;
        Assert.Equal([("insideLow", "-0.1606"), ("insideHigh", "0.0606")], steps.Select(step => ((string)step.Parameters["key"]!, (string)step.Parameters["value"]!)));
    }
}
