namespace Design.Mechanics.Solid;

// How far is the movement of the finest of three grids from the movement with no grid error (docs/design/sheets/resistance.md, section B6, and ADR-0404)?
// ErrorMm holds for each node of the part and for each direction: the movement with no grid error is at most this far from the one of Finest. It is an estimate from the steps of
// the grids, not a proof.
public sealed record GridStudy(SolidAnswer Finest, double ErrorMm)
{
    // The smallest ratio of two steps that has an error, the square root of 2: order 0.5. The end of a held face at an inside corner goes down to about 0.55. Section B6
    // caps the ratio at order 1.09, which is right for a free inside corner only. Thus the error here takes the slowest order that the study accepts.
    private const double SmallestRatio = 1.4142;

    // No smooth part is faster than this, for the work of the loads and bricks of the second order: 2 to the power 4. A faster step is an accident.
    private const double LargestRatio = 16;

    // The factor of safety of section B6, over the smallest ratio less 1.
    private const double ErrorOverStep = 1.25 / (SmallestRatio - 1);

    // An error above this part of the largest movement comes from grids that do not see the part yet (choice).
    private const double LargestError = 1.0 / 3;

    // HeldSolid lets the rounding go up to this part of the largest movement. A step below it is no step.
    private const double Rounding = 1e-6;

    // A place that is the same on two grids has the same area, middle and spread, up to the rounding. A pressure changes from point to point, so its total can differ more.
    private const double SamePlace = 1e-9;
    private const double SameLoad = 1e-6;

    // The three questions are one part on three grids, the coarsest first. Each grid cuts each brick of the one before in two, in each direction.
    public static GridStudy? Of(IReadOnlyList<SolidQuestion> questions, int threads, out SolidFault? fault)
    {
        if (questions.Count != 3)
            throw new ArgumentException("A study has three grids.", nameof(questions));
        var answers = new List<SolidAnswer>();
        foreach (var question in questions)
        {
            fault = answers.Count > 0 && !IsFiner(questions[answers.Count - 1], question) ? SolidFault.GridsDoNotMatch : null;
            if (fault is not null || question.Answer(threads, out fault) is not { } answer)
                return null;
            answers.Add(answer);
        }

        var (first, second, third) = (answers[0].MovementsMm, answers[1].MovementsMm, answers[2].MovementsMm);
        var largest = Enumerable.Range(0, questions[2].Grid.NodeCount).Where(questions[2].Grid.HasMaterial).Max(node => At(third, node).Length());
        double[] works = [.. questions.Zip(answers, (question, answer) => WorkNmm(question, answer.MovementsMm))];
        var error = ErrorOf(largest, LargestStep(questions[0].Grid, first, questions[1].Grid, second), LargestStep(questions[1].Grid, second, questions[2].Grid, third), works);
        fault = error is null ? SolidFault.NotOrderly : null;
        return error is null ? null : new(answers[2], error.Value);
    }

    // One point can have a last step that is small by accident, so the steps are the largest ones of the whole part. The work of the loads has one more
    // look at the same steps: it sees the part where it is pushed. Each comparison is false for a value that is not a number.
    private static double? ErrorOf(double largest, double firstStep, double lastStep, double[] works)
    {
        var (firstWork, lastWork) = (works[1] - works[0], works[2] - works[1]);
        var lastWorkStep = works[2] == 0 ? 0 : largest * Math.Abs(lastWork / works[2]);
        var smallest = Rounding * largest;
        if (firstStep <= smallest && lastStep <= smallest && lastWorkStep <= smallest)
            return ErrorOverStep * smallest;
        var (ratio, workRatio) = (firstStep / Math.Max(lastStep, smallest), firstWork / lastWork);
        if (!(ratio >= SmallestRatio && ratio <= LargestRatio && workRatio >= SmallestRatio && workRatio <= LargestRatio))
            return null;
        var error = ErrorOverStep * Math.Max(Math.Max(lastStep, lastWorkStep), firstStep / Math.Min(ratio, workRatio));
        return error <= LargestError * largest ? error : null;
    }

    // Each force of the loads times the movement of its point.
    private static double WorkNmm(SolidQuestion question, double[] movements) => question.Loads.Sum(load => load.Points.Zip(load.SharesN()).Sum(one =>
        question.Grid.NodesOf(one.First.Brick).Zip(question.Grid.Parts(one.First)).Sum(node => node.Second * At(movements, node.First).Dot(one.Second))));

    // The node (i, j, k) of a grid is the node (2i, 2j, 2k) of its half.
    private static double LargestStep(Grid coarse, double[] before, Grid fine, double[] after)
    {
        var largest = 0.0;
        for (var k = 0; k < coarse.Nodes(2); k++)
            for (var j = 0; j < coarse.Nodes(1); j++)
                for (var i = 0; i < coarse.Nodes(0); i++)
                    if (coarse.Node(i, j, k) is var node && coarse.HasMaterial(node))
                        largest = Math.Max(largest, (At(after, fine.Node(2 * i, 2 * j, 2 * k)) - At(before, node)).Length());
        return largest;
    }

    private static Vector3D At(double[] movements, int node) => new(movements[3 * node], movements[3 * node + 1], movements[3 * node + 2]);

    // The same part, held and pushed at the same places in the same way. A place that is not on the lines of the first grid changes with the bricks.
    private static bool IsFiner(SolidQuestion coarse, SolidQuestion fine)
    {
        if (!(fine.Grid.IsHalfOf(coarse.Grid) && fine.StiffnessMPa == coarse.StiffnessMPa && fine.SideContraction == coarse.SideContraction
            && fine.Supports.Select(support => support.Kind).SequenceEqual(coarse.Supports.Select(support => support.Kind)) && fine.Loads.Count == coarse.Loads.Count
            && fine.Supports.Zip(coarse.Supports).All(pair => IsSamePlace(pair.First.Points, pair.Second.Points))
            && fine.Loads.Zip(coarse.Loads).All(pair => IsSamePlace(pair.First.Points, pair.Second.Points))))
            return false;
        return fine.Loads.Zip(coarse.Loads).All(pair =>
        {
            var middle = SolidQuestion.MiddleOf(pair.Second.Points);
            var length = Math.Sqrt(pair.Second.Points.Sum(point => point.AreaMm2));
            var (one, other) = (pair.First.Total(middle, length), pair.Second.Total(middle, length));
            return (one.ForceN - other.ForceN).Length() + (one.MomentNmm - other.MomentNmm).Length() / length + Math.Abs(one.SizeN - other.SizeN) <= SameLoad * other.SizeN;
        });
    }

    private static bool IsSamePlace(IReadOnlyList<SurfacePoint> fine, IReadOnlyList<SurfacePoint> coarse)
    {
        var (area, other) = (coarse.Sum(point => point.AreaMm2), fine.Sum(point => point.AreaMm2));
        var (spread, otherSpread) = (SolidQuestion.SpreadOf(coarse), SolidQuestion.SpreadOf(fine));
        var size = spread[0, 0] + spread[1, 1] + spread[2, 2];
        return Math.Abs(area - other) <= SamePlace * area && (SolidQuestion.MiddleOf(coarse) - SolidQuestion.MiddleOf(fine)).Length() <= SamePlace * Math.Sqrt(size / area)
            && spread.Cast<double>().Zip(otherSpread.Cast<double>()).All(pair => Math.Abs(pair.First - pair.Second) <= SamePlace * size);
    }
}
