namespace Design.Mechanics.Solid;

// The brick with 27 nodes, of the second order in each direction (docs/design/sheets/resistance.md, section B3). One brick in the thickness of a bar
// gives 99.3 % of its bend. The integrals of a whole brick are products of integrals along one direction, so they are exact, with no point of Gauss.
internal static class Element27
{
    public const int Nodes = 27;
    public const int Movements = 3 * Nodes;

    // Of the three curves La along a brick of length 1, with the nodes at 0, 1/2 and 1: the integrals of La Lb x 30, of La' Lb x 6 and of La' Lb' x 3.
    private static readonly double[] Values = [4, 2, -1, 2, 16, 2, -1, 2, 4];
    private static readonly double[] Mixed = [-3, -4, 1, 4, 0, -4, -1, 4, 3];
    private static readonly double[] Slopes = [7, -8, 1, -8, 16, -8, 1, -8, 7];

    // The force on each movement of the brick when one movement is 1 and each other is 0. Row and column: 3 x node + direction. The material is the same
    // in each direction, or layered has its stiffness (LayeredMaterial). The matrix is symmetric to the last bit, because each pair of numbers is calculated one time. weights: see CutCell, or null for a whole brick.
    public static void Stiffness(Vector3D sizeMm, double[]? weights, double stiffnessMPa, double sideContraction, double[] matrix, double[]? layered = null)
    {
        var slopes = weights is null ? [] : SlopesAtPoints(sizeMm);
        var shear = stiffnessMPa / (2 * (1 + sideContraction));
        var side = stiffnessMPa * sideContraction / ((1 + sideContraction) * (1 - 2 * sideContraction));
        ReadOnlySpan<double> size = [sizeMm.X, sizeMm.Y, sizeMm.Z];
        Span<double> products = stackalloc double[9];
        for (var a = 0; a < Nodes; a++)
            for (var b = a; b < Nodes; b++)
            {
                if (weights is null)
                    SlopeProducts(a, b, size, products);
                else
                    for (var i = 0; i < 3; i++)
                        for (var j = 0; j < 3; j++)
                        {
                            var (first, second, sum) = (slopes[3 * a + i], slopes[3 * b + j], 0.0);
                            for (var point = 0; point < weights.Length; point++)
                                sum += weights[point] * first[point] * second[point];
                            products[3 * i + j] = sum;
                        }
                var all = products[0] + products[4] + products[8];
                for (var i = 0; i < 3; i++)
                    for (var j = 0; j < 3; j++)
                    {
                        var number = side * products[3 * i + j] + shear * products[3 * j + i] + (i == j ? shear * all : 0);
                        if (layered is not null)
                        {
                            number = 0;
                            for (var k = 0; k < 3; k++)
                                for (var l = 0; l < 3; l++)
                                    number += layered[27 * i + 9 * k + 3 * j + l] * products[3 * k + l];
                        }
                        matrix[(3 * a + i) * Movements + 3 * b + j] = number;
                        matrix[(3 * b + j) * Movements + 3 * a + i] = number;
                    }
            }
    }

    // The part of the movement of each node in the movement of one place of the brick. place: 0 to 1 along each direction.
    public static double[] Parts(Vector3D place)
    {
        double[] x = Curves(place.X), y = Curves(place.Y), z = Curves(place.Z);
        return [.. Enumerable.Range(0, Nodes).Select(node => x[node % 3] * y[node / 3 % 3] * z[node / 9])];
    }

    // At 3 x node + direction: the slope of the part of each node along the direction, at a place of a brick of this size.
    public static double[] SlopesAt(Vector3D place, Vector3D sizeMm)
    {
        double[] at = [place.X, place.Y, place.Z], size = [sizeMm.X, sizeMm.Y, sizeMm.Z];
        var (values, slopes) = (Array.ConvertAll(at, Curves), Array.ConvertAll(at, SlopesOfCurves));
        return [.. Enumerable.Range(0, Movements).Select(number =>
        {
            int[] curves = [number / 3 % 3, number / 9 % 3, number / 27];
            return Enumerable.Range(0, 3).Aggregate(1 / size[number % 3], (product, along) => product * (along == number % 3 ? slopes : values)[along][curves[along]]);
        })];
    }

    private static double[] SlopesOfCurves(double at) => [4 * at - 3, 4 - 8 * at, 4 * at - 1];

    private static double[] Curves(double at) => [(2 * at - 1) * (at - 1), 4 * at * (1 - at), at * (2 * at - 1)];

    // At 3 x node + direction: the slope of the node along the direction, at each point of CutCell.
    private static double[][] SlopesAtPoints(Vector3D sizeMm)
    {
        double[] size = [sizeMm.X, sizeMm.Y, sizeMm.Z];
        var values = Array.ConvertAll(CutCell.Places, Curves);
        var slopes = Array.ConvertAll(CutCell.Places, SlopesOfCurves);
        return [.. Enumerable.Range(0, Movements).Select(number =>
        {
            var (node, direction) = (number / 3, number % 3);
            int[] curves = [node % 3, node / 3 % 3, node / 9];
            return Enumerable.Range(0, CutCell.Along * CutCell.Along * CutCell.Along).Select(point =>
            {
                int[] places = [point % CutCell.Along, point / CutCell.Along % CutCell.Along, point / CutCell.Along / CutCell.Along];
                return Enumerable.Range(0, 3).Aggregate(1 / size[direction], (product, along) => product * (along == direction ? slopes : values)[places[along]][curves[along]]);
            }).ToArray();
        })];
    }

    // At 3 x i + j: the integral over the brick of the slope of node a along i, times the slope of node b along j.
    private static void SlopeProducts(int a, int b, ReadOnlySpan<double> size, Span<double> products)
    {
        ReadOnlySpan<int> pair = [3 * (a % 3) + b % 3, 3 * (a / 3 % 3) + b / 3 % 3, 3 * (a / 9) + b / 9];
        ReadOnlySpan<int> turned = [3 * (b % 3) + a % 3, 3 * (b / 3 % 3) + a / 3 % 3, 3 * (b / 9) + a / 9];
        for (var i = 0; i < 3; i++)
            for (var j = 0; j < 3; j++)
            {
                var product = 1.0;
                for (var along = 0; along < 3; along++)
                    product *= along == i && along == j ? Slopes[pair[along]] / (3 * size[along])
                        : along == i ? Mixed[pair[along]] / 6
                        : along == j ? Mixed[turned[along]] / 6
                        : Values[pair[along]] * size[along] / 30;
                products[3 * i + j] = product;
            }
    }
}
