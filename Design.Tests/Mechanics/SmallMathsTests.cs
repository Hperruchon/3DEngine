using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics;

// The small maths of the motion (row S2.1). No case file names this row alone: known numbers, a second formula with the functions of the
// system, and the turned box of the case MOT-15 judge it.
public class SmallMathsTests
{
    private static readonly Vector3D X = new(1, 0, 0);
    private static readonly Vector3D Y = new(0, 1, 0);
    private static readonly Vector3D Z = new(0, 0, 1);

    private static Vector3D VectorOf(Random random) => new(random.NextDouble() * 20 - 10, random.NextDouble() * 20 - 10, random.NextDouble() * 20 - 10);

    private static void Same(Vector3D expected, Vector3D actual, double tolerance = 1e-13) =>
        Assert.True((actual - expected).Length() < tolerance, $"{actual} in place of {expected}");

    [Fact]
    public void A_Vector_Has_Its_Operations()
    {
        Vector3D one = new(1, 2, 3), two = new(4, -5, 6);
        Assert.Equal(new(5, -3, 9), one + two);
        Assert.Equal(new(-3, 7, -3), one - two);
        Assert.Equal(new(-1, -2, -3), -one);
        Assert.Equal(new(2, 4, 6), one * 2);
        Assert.Equal(12, one.Dot(two));
        Assert.Equal(new(27, 6, -13), one.Cross(two));
        Assert.Equal(Z, X.Cross(Y));
        Assert.Equal(7, new Vector3D(2, -3, 6).Length());
        Assert.Equal(new(0.6, 0, -0.8), new Vector3D(3, 0, -4).Unit());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1e-160)]
    [InlineData(1e160)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void An_Axis_With_No_Direction_Is_Refused(double size)
    {
        Assert.Throws<InvalidOperationException>(() => new Vector3D(size, 0, 0).Unit());
        Assert.Throws<InvalidOperationException>(() => UnitQuaternion.About(new(size, 0, 0), 1));
    }

    // The judge is the formula of Rodrigues, v cos + (a x v) sin + a (a . v)(1 - cos), with the sine of the system.
    [Fact]
    public void A_Turn_Moves_A_Vector_About_Its_Axis()
    {
        Same(Y, UnitQuaternion.About(Z, Math.PI / 2) * X);
        var random = new Random(21);
        for (var i = 0; i < 500; i++)
        {
            var (axis, vector, angle) = (VectorOf(random), VectorOf(random), random.NextDouble() * 40 - 20);
            var unit = axis.Unit();
            var expected = vector * Math.Cos(angle) + unit.Cross(vector) * Math.Sin(angle) + unit * (unit.Dot(vector) * (1 - Math.Cos(angle)));
            Same(expected, UnitQuaternion.About(axis, angle) * vector);
        }
    }

    [Fact]
    public void Two_Turns_Are_One_And_The_Right_One_Is_The_First()
    {
        var quarter = Math.PI / 2;
        Same(Z, UnitQuaternion.About(X, quarter) * UnitQuaternion.About(Z, quarter) * X);
        var random = new Random(22);
        for (var i = 0; i < 500; i++)
        {
            var (left, right) = (UnitQuaternion.About(VectorOf(random), random.NextDouble() * 6), UnitQuaternion.About(VectorOf(random), random.NextDouble() * 6));
            var vector = VectorOf(random);
            Same(left * (right * vector), left * right * vector);
            Same(vector, left.Inverse() * (left * vector));
        }
    }

    [Fact]
    public void A_Turn_That_Does_Not_Have_The_Length_1_Is_Refused()
    {
        var turn = UnitQuaternion.About(Z, 1);
        foreach (var wrong in new UnitQuaternion[] { default, new(0.7071, 0, 0, 0.7071), new(1 + 1e-9, 0, 0, 0), new(double.NaN, 0, 0, 1) })
        {
            Assert.Throws<InvalidOperationException>(() => wrong * X);
            Assert.Throws<InvalidOperationException>(() => wrong * turn);
            Assert.Throws<InvalidOperationException>(() => turn * wrong);
            Assert.Throws<InvalidOperationException>(() => new SymmetricMatrix(1, 2, 3, 0, 0, 0).TurnedBy(wrong));
        }
    }

    // The case gives the three numbers about the axes of the box, then the box turned 45 degrees about z. Row S2.2 calculates the first three.
    [Fact]
    public void A_Turned_Box_Has_The_Inertia_Of_Case_MOT_15()
    {
        var file = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "MOT-15.json")).RootElement;
        var answers = file.GetProperty("answers").EnumerateArray().ToDictionary(answer => answer.GetProperty("name").GetString()!);
        double Answer(string name) => answers[name].GetProperty("value").GetDouble();
        var box = new SymmetricMatrix(Answer("about the 100 mm axis"), Answer("about the 60 mm axis"), Answer("about the 40 mm axis"), 0, 0, 0);
        var turned = box.TurnedBy(UnitQuaternion.About(Z, 45 * SineCosine.Degree));
        var results = new Dictionary<string, double>
        {
            ["turned 45 degrees: xx"] = turned.XX,
            ["turned 45 degrees: yy"] = turned.YY,
            ["turned 45 degrees: zz"] = turned.ZZ,
            ["turned 45 degrees: side term xy"] = turned.XY,
        };
        Assert.All(results, result => Assert.Equal(Answer(result.Key), result.Value, answers[result.Key].GetProperty("tolerance").GetDouble()));
        Assert.Equal(0, turned.XZ, 1e-10);
        Assert.Equal(0, turned.YZ, 1e-10);
        Assert.All(file.GetProperty("plantedErrors").EnumerateArray(), error =>
        {
            var name = error.GetProperty("name").GetString()!;
            Assert.NotEqual(error.GetProperty("value").GetDouble(), results[name], answers[name].GetProperty("tolerance").GetDouble());
        });
    }

    [Fact]
    public void A_Symmetric_Matrix_Has_Its_Operations()
    {
        var matrix = new SymmetricMatrix(1, 2, 3, 4, 5, 6);
        Assert.Equal(new(1 + 8 + 15, 4 + 4 + 18, 5 + 12 + 9), matrix * new Vector3D(1, 2, 3));
        Assert.Equal(new(11, 22, 33, 44, 55, 66), matrix + matrix * 10);
        // The turned matrix does to a turned vector what the matrix does to the vector.
        var random = new Random(23);
        for (var i = 0; i < 500; i++)
        {
            var (turn, vector) = (UnitQuaternion.About(VectorOf(random), random.NextDouble() * 6), VectorOf(random));
            Same(turn * (matrix * vector), matrix.TurnedBy(turn) * (turn * vector), 1e-12);
        }
    }

    // L = [1 0 0; 3 1 0; -4 5 1] and D = [4 1 9]. Each number of the calculation is exact.
    [Fact]
    public void A_Known_System_Has_Its_Exact_Answer()
    {
        var solver = SymmetricSolver.Of(new double[,] { { 4, 12, -16 }, { 12, 37, -43 }, { -16, -43, 98 } })!;
        Assert.Equal([1, 2, 3], solver.Solve([-20, -43, 192]));
        // The solver keeps its factor, so the next right side has its own answer.
        Assert.Equal([1, 0, 0], solver.Solve([4, 12, -16]));
        Assert.Empty(SymmetricSolver.Of(new double[0, 0])!.Solve([]));
    }

    // The matrix is B BT + 1 with whole numbers, and the right side comes from a whole answer, so the two are exact.
    [Fact]
    public void A_Matrix_Of_Each_Size_Up_To_30_Gives_The_Answer_That_Made_Its_Right_Side()
    {
        var random = new Random(24);
        for (var size = 1; size <= 30; size++)
        {
            var (matrix, answer) = (PositiveMatrix(size, () => random.Next(-9, 10)), Enumerable.Range(0, size).Select(_ => (double)random.Next(-9, 10)).ToArray());
            var right = Enumerable.Range(0, size).Select(row => Enumerable.Range(0, size).Sum(column => matrix[row, column] * answer[column])).ToArray();
            var found = SymmetricSolver.Of(matrix)!.Solve(right);
            Assert.All(answer.Zip(found), pair => Assert.Equal(pair.First, pair.Second, 1e-9));
        }
    }

    private static double[,] PositiveMatrix(int size, Func<double> next)
    {
        var half = new double[size, size];
        for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
                half[row, column] = next();
        var matrix = new double[size, size];
        for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
                for (var k = 0; k < size; k++)
                    matrix[row, column] += half[row, k] * half[column, k] + (row == column && k == 0 ? 1 : 0);
        return matrix;
    }

    // A direction with almost no mass gives no answer. A number that is not finite too.
    [Theory]
    [InlineData(1, 1, 1, false)]
    [InlineData(1, 1, 1 + 5e-12, false)]
    [InlineData(1, 1, 1 + 2e-11, true)]
    [InlineData(1e6, 1e6, 1e6 * (1 + 5e-12), false)]
    // A turn of a small part beside the slide of a heavy one.
    [InlineData(100, 0, 1e-13, true)]
    [InlineData(0, 0, 1, false)]
    [InlineData(1, 0, 0, false)]
    [InlineData(-1, 0, 1, false)]
    [InlineData(1, 2, 1, false)]
    [InlineData(1, double.NaN, 1, false)]
    [InlineData(1, double.PositiveInfinity, 1, false)]
    [InlineData(1, 0, double.PositiveInfinity, false)]
    public void A_Direction_With_No_Mass_Gives_No_Solver(double first, double side, double second, bool solves) =>
        Assert.Equal(solves, SymmetricSolver.Of(new[,] { { first, side }, { side, second } }) is not null);

    // Three joints. In the first line, each number of D is above 1e-9 of its diagonal, but the rounding of the second one is as large as the third.
    // In the next two, the third joint has no mass of its own, then the second one.
    [Theory]
    [InlineData(1, 1, 1, 1 + 1e-8, 1 + 1e-4, 2 + 1e-8, false)]
    [InlineData(1, 0, 1, 1, 1, 2, false)]
    [InlineData(1, 1, 0, 1, 0, 1, false)]
    [InlineData(1, 1, 1, 1 + 1e-4, 1 + 1e-2, 2 + 1e-2, true)]
    // The same system with three joints in other units. A joint that touches no other one counts in the size only.
    [InlineData(1099511627776.0, 1048576.0, 1, 1 + 1e-4, (1 + 1e-2) / 1048576, (2 + 1e-2) / 1099511627776.0, true)]
    [InlineData(1, 1, 0, 1 + 1.1e-11, 0, 1, false)]
    [InlineData(1, 1, 0, 1 + 1.6e-11, 0, 1, true)]
    public void The_Error_Of_One_Joint_Counts_In_The_Next_Ones(double xx, double xy, double xz, double yy, double yz, double zz, bool solves)
    {
        // Each order of the joints gives the same answer.
        var matrix = new[,] { { xx, xy, xz }, { xy, yy, yz }, { xz, yz, zz } };
        foreach (var order in new int[][] { [0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0] })
        {
            var turned = new double[3, 3];
            for (var row = 0; row < 3; row++)
                for (var column = 0; column < 3; column++)
                    turned[row, column] = matrix[order[row], order[column]];
            Assert.Equal(solves, SymmetricSolver.Of(turned) is not null);
        }
    }

    [Fact]
    public void A_Matrix_Of_A_Wrong_Form_Is_Refused()
    {
        Assert.Throws<ArgumentException>(() => SymmetricSolver.Of(new double[2, 3]));
        Assert.Throws<ArgumentException>(() => SymmetricSolver.Of(new double[,] { { 2, 1 }, { 0, 2 } }));
        Assert.Throws<ArgumentException>(() => SymmetricSolver.Of(new[,] { { 2, 0, 0 }, { 0, 2, 1 }, { 0, Math.BitIncrement(1), 2 } }));
        var solver = SymmetricSolver.Of(new double[,] { { 2, 0 }, { 0, 2 } })!;
        Assert.Throws<ArgumentException>(() => solver.Solve([1]));
        Assert.Throws<ArgumentException>(() => solver.Solve([1, 2, 3]));
    }

    // The same bits on each system: the pipeline runs this test on three of them, and its macOS is arm64 (ADR-0801 item 1).
    [Fact]
    public void The_Results_Have_The_Same_Bits_On_Each_System()
    {
        var results = new List<double>();
        var turn = new UnitQuaternion(1, 0, 0, 0);
        for (var i = 1; i <= 200; i++)
        {
            turn = UnitQuaternion.About(new(i, 0.1 * i - 7, 3.3), 0.37 * i) * turn;
            var vector = turn * new Vector3D(0.1 * i, 1.7, -2.3 / i);
            var matrix = new SymmetricMatrix(1.1 * i, 2.3, 3.7, 0.1, 0.2, 0.3).TurnedBy(turn);
            var product = matrix * vector.Cross(new(0.3, i, 1)).Unit();
            results.AddRange([turn.W, turn.X, turn.Y, turn.Z, vector.X, vector.Y, vector.Z, product.X, product.Y, product.Z]);
        }
        var place = 0;
        foreach (var size in new[] { 2, 7, 30 })
            results.AddRange(SymmetricSolver.Of(PositiveMatrix(size, () => results[place++]))!.Solve(results.Take(size).ToArray()));
        var hash = Convert.ToHexString(SHA256.HashData(results.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "F30E26937553BD885BE32B1C60B200E53DCD074E37DB1D686E5B6790E6CD65C2", $"The results changed: {hash}");
    }
}
