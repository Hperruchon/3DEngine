using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Design.Mechanics.Solid;

// One block of the direct solver (docs/design/sheets/resistance.md, section B3). A block of bricks is cut in two across its longest direction, until one
// brick is left. A front has the equations of its block. It removes the movements that no brick outside has, and it gives what is left to the front
// around it. This is a Cholesky factor K = UT U, made block by block.
//
// The bits do not change with the number of threads: each front is the work of one thread, and it takes its two halves in a fixed order. They do
// not change with the width of the processor: each number loses the parts of the rows before it in their order, and there is no sum inside a register.
internal sealed class Front
{
    // The rows that one step removes before it changes the rows after them. The rows of a step stay in the near memory. It changes no bit.
    private const int Step = 32;

    private readonly Front[] halves;
    private readonly int copy;

    // The movements of the grid in this front, 3 x node + direction: first those that leave here, then the others. Each part goes up.
    private readonly int[] movements;
    private readonly int leaving;

    // The rows of U that leave here, each one as long as the front.
    private double[] rows = [];

    // What is left for the front around this one, until that front takes it. Null: no answer, here or in a half.
    private double[]? left;

    private Front? around;
    private int waitsFor;

    // The number on the diagonal before its root. It is the stiffness of one movement when each movement after it is free.
    public double SmallestPivot { get; private set; } = double.PositiveInfinity;

    public double LargestPivot { get; private set; }

    private Front(Front[] halves, int copy, int[] movements, int leaving)
    {
        (this.halves, this.copy, this.movements, this.leaving) = (halves, copy, movements, leaving);
        waitsFor = halves.Length;
        foreach (var half in halves)
            half.around = this;
    }

    // The fronts of a grid. Each one comes after its two halves, and the last one has the whole grid.
    public static List<Front> Of(Grid grid)
    {
        var fronts = new List<Front>();
        Of(grid, [0, 0, 0], [grid.Bricks(0), grid.Bricks(1), grid.Bricks(2)], fronts);
        return fronts;
    }

    // The bytes that the solver needs for a grid: the rows of each front, and the largest part that waits for the front around it.
    public static double BytesOf(Grid grid) => Of(grid).Aggregate((Rows: 0.0, Waits: 0.0), (sum, front) => (sum.Rows + (double)front.leaving * front.movements.Length,
        Math.Max(sum.Waits, 4.0 * front.movements.Length * front.movements.Length)), sum => sizeof(double) * (sum.Rows + sum.Waits));

    // The front of the bricks from `from` up to `to`, or null when each one is empty.
    private static Front? Of(Grid grid, int[] from, int[] to, List<Front> fronts)
    {
        var longest = 0;
        for (var direction = 1; direction < 3; direction++)
            if (to[direction] - from[direction] > to[longest] - from[longest])
                longest = direction;

        if (to[longest] - from[longest] == 1)
        {
            // One copy of the brick after the other.
            Front? one = null;
            var its = new HashSet<int>();
            foreach (var copy in grid.CopiesOf(grid.Brick(from[0], from[1], from[2])))
            {
                var own = Add([], copy, grid.UnknownsOf(copy).SelectMany(node => new[] { 3 * node, 3 * node + 1, 3 * node + 2 }), other => other == copy);
                its.Add(copy);
                one = one is null ? own : Around(one, own, its.Contains);
            }
            return one;
        }

        int[] middleTo = [.. to], middleFrom = [.. from];
        middleTo[longest] = middleFrom[longest] = (from[longest] + to[longest]) / 2;
        var (first, second) = (Of(grid, from, middleTo, fronts), Of(grid, middleFrom, to, fronts));
        return first is null || second is null ? first ?? second
            : Around(first, second, other => grid.PlaceOfCopy(other) is var (i, j, k) && i >= from[0] && i < to[0] && j >= from[1] && j < to[1] && k >= from[2] && k < to[2]);

        Front Around(Front one, Front other, Func<int, bool> isInside)
            => Add([one, other], -1, one.movements.Skip(one.leaving).Union(other.movements.Skip(other.leaving)), isInside);

        // A movement leaves in the first front that has each copy that moves with it.
        Front Add(Front[] halves, int copy, IEnumerable<int> all, Func<int, bool> isInside)
        {
            var parts = all.Order().ToLookup(movement => grid.CopiesWith(movement / 3).TrueForAll(other => isInside(other)));
            fronts.Add(new(halves, copy, [.. parts[true], .. parts[false]], parts[true].Count()));
            return fronts[^1];
        }
    }

    // Removes the movements of each front. With more than one thread, each thread takes a front whose halves are ready.
    public static void Remove(List<Front> fronts, int threads, Func<int, (int[] Movements, double[] Matrix)> stiffnessOfCopy)
    {
        // A thread takes the newest front first, so few fronts wait for the front around them.
        using var ready = new BlockingCollection<Front>(new ConcurrentStack<Front>());
        foreach (var front in Enumerable.Reverse(fronts).Where(front => front.halves.Length == 0))
            ready.Add(front);
        ExceptionDispatchInfo? cause = null;

        void Work()
        {
            try
            {
                foreach (var front in ready.GetConsumingEnumerable())
                {
                    front.Remove(stiffnessOfCopy);
                    if (front.around is null)
                        ready.CompleteAdding();
                    else if (Interlocked.Decrement(ref front.around.waitsFor) == 0)
                        ready.Add(front.around);
                }
            }
            catch (Exception exception)
            {
                // The other threads stop too: the closed list makes them fail here. The first exception is the cause, and it alone goes to the caller.
                Interlocked.CompareExchange(ref cause, ExceptionDispatchInfo.Capture(exception), null);
                ready.CompleteAdding();
            }
        }

        var others = Enumerable.Range(1, threads - 1).Select(_ => Task.Factory.StartNew(Work, TaskCreationOptions.LongRunning)).ToArray();
        Work();
        Task.WaitAll(others);
        cause?.Throw();
    }

    private void Remove(Func<int, (int[] Movements, double[] Matrix)> stiffnessOfCopy)
    {
        if (halves.Any(half => half.left is null))
            return;
        var size = movements.Length;
        var front = new double[checked(size * size)];
        if (halves.Length == 0)
        {
            var (all, matrix) = stiffnessOfCopy(copy);
            Add(front, matrix, all);
        }
        foreach (var half in halves)
        {
            Add(front, half.left!, half.movements[half.leaving..]);
            half.left = null;
        }

        for (var from = 0; from < leaving; from += Step)
        {
            var to = Math.Min(from + Step, leaving);
            for (var row = from; row < to; row++)
            {
                Subtract(front, row, from, row);
                var pivot = front[row * size + row];
                SmallestPivot = Math.Min(SmallestPivot, pivot);
                LargestPivot = Math.Max(LargestPivot, pivot);
                if (!(pivot > 0))
                    return;
                var root = Math.Sqrt(pivot);
                front[row * size + row] = root;
                for (var column = row + 1; column < size; column++)
                    front[row * size + column] /= root;
            }
            for (var row = to; row < size; row++)
                Subtract(front, row, from, to);
        }

        rows = front[..(leaving * size)];
        var rest = size - leaving;
        left = new double[rest * rest];
        for (var row = 0; row < rest; row++)
            Array.Copy(front, (leaving + row) * size + leaving + row, left, row * rest + row, rest - row);
    }

    // Adds the upper half of a matrix. its: the movement of each row of the matrix.
    private void Add(double[] front, double[] matrix, int[] its)
    {
        var size = movements.Length;
        var places = Array.ConvertAll(its, movement => Array.BinarySearch(movements, 0, leaving, movement) is >= 0 and var place ? place
            : Array.BinarySearch(movements, leaving, size - leaving, movement));
        for (var row = 0; row < places.Length; row++)
            for (var column = row; column < places.Length; column++)
                front[Math.Min(places[row], places[column]) * size + Math.Max(places[row], places[column])] += matrix[row * places.Length + column];
    }

    // Takes from one row of the front, from its diagonal on, its part of each row from `from` up to `to`.
    private void Subtract(double[] front, int row, int from, int to)
    {
        var size = movements.Length;
        var target = front.AsSpan(row * size + row, size - row);
        ref var first = ref MemoryMarshal.GetReference(target);
        for (var before = from; before < to; before++)
        {
            var source = front.AsSpan(before * size + row, size - row);
            ref var other = ref MemoryMarshal.GetReference(source);
            var factor = source[0];
            var factors = Vector256.Create(factor);
            nuint column = 0;
            for (; column + 4 <= (nuint)target.Length; column += 4)
                (Vector256.LoadUnsafe(ref first, column) - factors * Vector256.LoadUnsafe(ref other, column)).StoreUnsafe(ref first, column);
            for (var last = (int)column; last < target.Length; last++)
                target[last] -= factor * source[last];
        }
    }

    // UT y = right, for the rows of this front. The caller goes through the fronts in their order.
    public void Forward(double[] answer)
    {
        for (var row = 0; row < leaving; row++)
        {
            var own = rows.AsSpan(row * movements.Length, movements.Length);
            var number = answer[movements[row]] / own[row];
            answer[movements[row]] = number;
            for (var column = row + 1; column < own.Length; column++)
                answer[movements[column]] -= own[column] * number;
        }
    }

    // U x = y. The caller goes through the fronts from the last one to the first one.
    public void Backward(double[] answer)
    {
        for (var row = leaving - 1; row >= 0; row--)
        {
            var own = rows.AsSpan(row * movements.Length, movements.Length);
            var number = answer[movements[row]];
            for (var column = row + 1; column < own.Length; column++)
                number -= own[column] * answer[movements[column]];
            answer[movements[row]] = number / own[row];
        }
    }
}
