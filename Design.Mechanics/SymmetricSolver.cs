namespace Design.Mechanics;

// Solves A u = r for a symmetric matrix that is positive in each direction, such as the mass matrix of a machine (docs/design/sheets/
// pieces-reliees.md, section 3.6). It keeps the factor A = L D LT, so a second right side costs little: the ground uses it for J A^-1 JT.
public sealed class SymmetricSolver
{
    // A number of D is what is left of the diagonal after the other joints take their part. Below this share, the subtraction lost ten of the
    // sixteen digits, and the answer can be false. The share does not change with the unit of a joint, m or rad.
    private const double SmallestShare = 1e-10;

    // D on the diagonal, and L below it. The ones of L are not written. The numbers above the diagonal have no use.
    private readonly double[,] factor;

    private SymmetricSolver(double[,] factor) => this.factor = factor;

    // Null: the matrix has a direction with no mass, or a number that is not finite. The answer of the caller is then "not verified".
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
            if (!(factor[row, row] > SmallestShare * matrix[row, row]))
                return null;
        }
        return new(factor);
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
