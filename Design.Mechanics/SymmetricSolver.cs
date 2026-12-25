namespace Design.Mechanics;

// Solves A u = r for a symmetric matrix that is positive in each direction, such as the mass matrix of a machine (docs/design/sheets/
// pieces-reliees.md, section 3.6). It keeps the factor A = L D LT, so a second right side costs little. The ground (S7) needs J A^-1 JT: one
// Solve for each column of JT.
public sealed class SymmetricSolver
{
    // The largest error of an answer that comes out, as a part of the whole answer, with each number weighted by the root of its diagonal. A
    // number that is very small beside the others can have a larger error of its own. The outside judge of S2.7 permits 0.1 % on an effort.
    private const double LargestError = 1e-4;

    // 2^-52, the step between 1 and the next double.
    private const double Rounding = 2.220446049250313e-16;

    // D on the diagonal, and L below it. The ones of L are not written. The numbers above the diagonal have no use.
    private readonly double[,] factor;

    private SymmetricSolver(double[,] factor) => this.factor = factor;

    // Null: the matrix has a direction with almost no mass, or a number that is not finite. The answer of the caller is then "not verified".
    // The caller calculates each side term one time and writes it in the two halves: two calculations can have another last digit.
    public static SymmetricSolver? Of(double[,] matrix)
    {
        var size = matrix.GetLength(0);
        if (matrix.GetLength(1) != size)
            throw new ArgumentException("The matrix is not square.", nameof(matrix));

        var factor = (double[,])matrix.Clone();
        for (var row = 0; row < size; row++)
        {
            // First L D in this row, then L and D.
            for (var column = 0; column < row; column++)
            {
                if (!matrix[row, column].Equals(matrix[column, row]))
                    throw new ArgumentException("The matrix is not symmetric.", nameof(matrix));
                for (var before = 0; before < column; before++)
                    factor[row, column] -= factor[row, before] * factor[column, before];
            }
            for (var column = 0; column < row; column++)
            {
                var product = factor[row, column];
                factor[row, column] = product / factor[column, column];
                factor[row, row] -= product * factor[row, column];
            }
            if (!(factor[row, row] > 0))
                return null;
        }
        return size * Rounding * Weakness(matrix, factor) <= LargestError ? new(factor) : null;
    }

    // The sum of A_ii (A^-1)_ii. One joint gives 1 when it moves alone, and a large number when the other joints, free to move, take almost all
    // its mass: the rounding is then large beside what is left. To look at each number of D alone is not sufficient, because the error of one
    // goes into the next ones. Size x 2^-52 x this sum was above the error of each of 2,040 machines and 36,455 matrices, against exact numbers
    // (TASK-1615). It does not change with the order of the joints, or with the unit of a joint, m or rad.
    private static double Weakness(double[,] matrix, double[,] factor)
    {
        var size = matrix.GetLength(0);
        var sum = 0.0;
        var inverse = new double[size];
        for (var joint = 0; joint < size; joint++)
        {
            // The column of L^-1 for this joint.
            for (var row = joint; row < size; row++)
            {
                inverse[row] = row == joint ? 1 : 0;
                for (var before = joint; before < row; before++)
                    inverse[row] -= factor[row, before] * inverse[before];
                sum += matrix[joint, joint] * (inverse[row] * inverse[row] / factor[row, row]);
            }
        }
        return sum;
    }

    public double[] Solve(ReadOnlySpan<double> right)
    {
        var size = factor.GetLength(0);
        if (right.Length != size)
            throw new ArgumentException("The right side does not have the size of the matrix.", nameof(right));

        var answer = right.ToArray();
        for (var row = 0; row < size; row++)
            for (var before = 0; before < row; before++)
                answer[row] -= factor[row, before] * answer[before];
        for (var row = size - 1; row >= 0; row--)
        {
            answer[row] /= factor[row, row];
            for (var after = row + 1; after < size; after++)
                answer[row] -= factor[after, row] * answer[after];
        }
        return answer;
    }
}
