using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Tests.Governance;
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;

namespace Design.Tests.Mechanics;

// Our motion of linked parts against the numbers of MuJoCo (row S2.7, ADR-0600). The program eng/mujoco-judge wrote them on the PC, and MuJoCo does not run
// here. The page docs/design/sheets/pieces-reliees.md, section 8.1, says what the judge can say.
public sealed class OutsideJudgeTests
{
    private static readonly OutsideCase[] Cases = OutsideCase.Read(File("cases.json"));
    private static readonly OutsideResults Judge = OutsideResults.Read(File("results.json"));

    public static TheoryData<string> Names => [.. Cases.Where(one => one.FormulaOnly is null).Select(one => one.Case)];

    private static string File(string name) => RepositoryFiles.Read("eng", "judges", "cases", "motion", name);

    // What a comparison gives. Only Agrees is a proof. Question: a person looks at the inputs first, then at our code. It never changes our answer.
    private enum Word { Agrees, Question, NotDecided, FormulaOnly }

    // Each number of a column can differ by the tolerance times the largest number of the column. For a place, a stop or a start with a large number makes
    // no other rule: all the places are below one turn or 3 m, and the speeds are compared too.
    private static double[] Margins(OutsideCase one, OutsideResult judge) =>
        [.. judge.Changes.Select((_, i) => one.Tolerance * judge.Numbers.Max(row => Math.Abs(row[i])))];

    // The marks and the doubt of the judge come before the numbers.
    private static Word Compare(OutsideCase one, string model, OutsideResult judge, double[][] ours)
    {
        if (one.FormulaOnly is not null)
            return Word.FormulaOnly;
        var margins = Margins(one, judge);
        if (one.Inputs(model) != judge.Inputs || !judge.Changes.Zip(margins, (change, margin) => change <= margin / 3).All(small => small))
            return Word.NotDecided;
        return judge.Numbers.Length == ours.Length && judge.Numbers.Zip(ours).All(row => row.First.Length == row.Second.Length
            && row.First.Zip(row.Second).Select((pair, i) => Math.Abs(pair.First - pair.Second) <= margins[i]).All(near => near)) ? Word.Agrees : Word.Question;
    }

    // Our numbers, in the order of the numbers of the judge. A motion goes the way of the product: smaller steps until the numbers settle, at a tenth of
    // the margin of the comparison.
    private static double[][] Ours(OutsideCase one, string text, double[] margins)
    {
        var model = OutsideModel.Read(text);
        if (one.Motions is not null)
        {
            return [.. one.Motions.Select(motion =>
            {
                var numbers = Enumerable.Range(0, 3).Select(i => model.ForEachJoint([.. motion.Select(joint => joint[i])])).ToArray();
                var forces = model.Linked.Forces([.. numbers[0].Select((value, j) => new JointMotion(value, numbers[1][j], numbers[2][j]))], []);
                return model.Moving.Select(joint => forces[joint].Effort).ToArray();
            })];
        }

        var count = model.Moving.Count;
        double[] ends = [.. Enumerable.Range(1, one.Rows).Select(row => one.Seconds * row / one.Rows)];
        var settled = SettledMotion.Of(model.Motion, Start(model.ForEachJoint(one.Values!), model.ForEachJoint(one.Speeds!)), ends, one.Seconds,
            [.. ends.SelectMany(_ => margins)], (step, numbers) =>
            {
                var row = Array.FindIndex(ends, end => Math.Abs(end - step.End.Time) < 1e-9);
                for (var i = 0; row >= 0 && i < count; i++)
                    (numbers[2 * count * row + i], numbers[2 * count * row + count + i]) = (step.End.Values[model.Moving[i]], step.End.Speeds[model.Moving[i]]);
            });
        Assert.Null(settled.Fault);
        return [.. settled.Numbers!.Chunk(2 * count)];
    }

    private static (OutsideCase Case, OutsideResult Result, string Model) Of(string name)
    {
        var one = Cases.Single(item => item.Case == name);
        return (one, Judge.Results.Single(item => item.Case == name), File(one.Model + ".xml"));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Our_motion_agrees_with_the_outside_judge(string name)
    {
        var (one, result, model) = Of(name);
        var margins = Margins(one, result);
        var ours = Ours(one, model, margins);
        var worst = result.Numbers.Zip(ours).Max(row => row.First.Zip(row.Second).Select((pair, i) => Math.Abs(pair.First - pair.Second) / margins[i]).Max());
        var word = Compare(one, model, result, ours);
        Assert.True(word == Word.Agrees, $"{name}: {word}, the largest difference is {worst} times the margin");
    }

    // The numbers of the judge itself against the formulas of JUD-6 and JUD-7: a wrong input of the judge shows here, not in our code.
    [Fact]
    public void The_judge_gives_the_numbers_of_the_formulas()
    {
        var fall = Of("JUD-6 free fall").Result.Numbers[^1];
        Assert.Equal((4.905, 9.81), (Math.Round(Math.Abs(fall[0]), 3), Math.Round(Math.Abs(fall[1]), 2)));
        var arm = Of("JUD-7 level arm").Result.Numbers;
        Assert.InRange(arm[0][0], 1.0783152 * 0.999, 1.0783152 * 1.001);
        Assert.InRange(arm[1][0] - arm[0][0], 0.0213260 * 0.999, 0.0213260 * 1.001);
    }

    // JUD-8: a block that holds creeps in MuJoCo. Its mark keeps the formula. Without the mark the comparison asks a question, and our answer stays 0.
    [Fact]
    public void A_block_that_holds_is_for_the_formula_only()
    {
        var (one, result, model) = Of("JUD-8 block that holds");
        var ours = Ours(one, model, [1e-6, 1e-6]);
        Assert.Equal([0, 0], ours[^1]);
        Assert.NotEqual(0, result.Numbers[^1][0]);
        Assert.Equal(Word.FormulaOnly, Compare(one, model, result, ours));
        var unmarked = one with { FormulaOnly = null };
        Assert.Equal(Word.Question, Compare(unmarked, model, result with { Inputs = unmarked.Inputs(model) }, ours));
        Assert.Equal([one.Case], Cases.Where(item => item.FormulaOnly is not null).Select(item => item.Case));
    }

    // Agrees comes only from the same inputs, a judge that is sure, and near numbers.
    [Fact]
    public void The_comparison_has_a_word_for_each_doubt()
    {
        var (one, result, model) = Of("JUD-7 level arm");
        var ours = result.Numbers;
        Assert.Equal(Word.Agrees, Compare(one, model, result, ours));
        Assert.Equal(Word.Agrees, Compare(one, model, result, [.. ours.Select(row => new[] { row[0] + 0.0009 * ours.Max(other => Math.Abs(other[0])) })]));
        Assert.Equal(Word.Question, Compare(one, model, result, [.. ours.Select(row => new[] { row[0] + 0.0011 * ours.Max(other => Math.Abs(other[0])) })]));
        Assert.Equal(Word.Question, Compare(one, model, result, [.. ours.Select(_ => new[] { double.NaN })]));
        Assert.Equal(Word.Question, Compare(one, model, result, ours[..^1]));
        Assert.Equal(Word.NotDecided, Compare(one, model.Replace("0.0992", "0.0993"), result, ours));
        Assert.Equal(Word.NotDecided, Compare(one with { Tolerance = 0.5 }, model, result, ours));
        Assert.Equal(Word.NotDecided, Compare(one, model, result with { Changes = [0.0004 * ours.Max(row => Math.Abs(row[0]))] }, ours));
        Assert.Equal(Word.NotDecided, Compare(one, model, result with { Changes = [double.NaN] }, ours));
    }

    // The reader of the models refuses what our code does not have: a word that it skips would give the two programs two machines.
    [Theory]
    [InlineData("<compiler ", "<compiler coordinate=\"local\" ")]
    [InlineData("<inertial ", "<geom size=\"1\"/><inertial ")]
    [InlineData("forcerange=\"-0.0055 0.0055\"", "forcerange=\"-0.0055 0.0066\"")]
    [InlineData("forcerange=\"-0.0055 0.0055\"", "")]
    [InlineData("gravity=\"0 0 -9.81\"", "gravity=\"0 0 -9.81\" density=\"1.2\"")]
    [InlineData("gravity=\"0 0 -9.81\"", "")]
    [InlineData("boundmass=\"0\"", "boundmass=\"1\"")]
    [InlineData("<worldbody>", "<option gravity=\"0 0 -1\"/><worldbody>")]
    [InlineData("<worldbody>", "<compiler boundmass=\"1\"/><worldbody>")]
    [InlineData("<worldbody>", "<actuator/><worldbody>")]
    public void A_model_with_a_part_that_our_code_does_not_have_is_refused(string from, string to)
    {
        var model = File("leg-with-motors.xml");
        Assert.NotNull(OutsideModel.Read(model));
        Assert.Contains(from, model);
        Assert.ThrowsAny<Exception>(() => OutsideModel.Read(model.Replace(from, to)));
    }

    [Fact]
    public void The_numbers_come_from_the_judge_of_the_pin()
    {
        using var pins = JsonDocument.Parse(RepositoryFiles.Read("eng", "judges", "judges.json"));
        var pin = pins.RootElement.EnumerateArray().Single(item => item.GetProperty("name").GetString() == "mujoco");
        Assert.Equal(("MuJoCo", pin.GetProperty("version").GetString(), pin.GetProperty("asks").GetProperty("sha256").GetString()), (Judge.Program, Judge.Version, Judge.Sha256));
        Assert.Equal(Cases.Select(one => one.Case), Judge.Results.Select(result => result.Case));
    }
}
