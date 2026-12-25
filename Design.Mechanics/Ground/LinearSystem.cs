namespace Design.Mechanics.Ground;

// Solves A x = r for a matrix of any form, with the largest pivot of each column. Null: a column has no pivot. The caller looks at how good the
// answer is.
internal static class LinearSystem
{
    public static double[]? Solve(double[,] matrix, double[] right)
    {
        var size = right.Length;
        var (a, x) = ((double[,])matrix.Clone(), (double[])right.Clone());
        for (var column = 0; column < size; column++)
        {
            var pivot = column;
            for (var row = column + 1; row < size; row++)
                if (Math.Abs(a[row, column]) > Math.Abs(a[pivot, column]))
                    pivot = row;
            if (!(Math.Abs(a[pivot, column]) > 0))
                return null;
            if (pivot != column)
            {
                for (var k = column; k < size; k++)
                    (a[column, k], a[pivot, k]) = (a[pivot, k], a[column, k]);
                (x[column], x[pivot]) = (x[pivot], x[column]);
            }
            for (var row = column + 1; row < size; row++)
            {
                var factor = a[row, column] / a[column, column];
                if (factor == 0)
                    continue;
                for (var k = column + 1; k < size; k++)
                    a[row, k] -= factor * a[column, k];
                x[row] -= factor * x[column];
            }
        }
        for (var row = size - 1; row >= 0; row--)
        {
            for (var k = row + 1; k < size; k++)
                x[row] -= a[row, k] * x[k];
            x[row] /= a[row, row];
        }
        return x;
    }
}
