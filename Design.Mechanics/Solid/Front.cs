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

    // The time to clear and to fill one number of a front, in multiplications (measured in part, it only orders the fronts in the forecast).
    private const double StartOfFront = 30;

    // The other bytes of a front: two whole numbers for each movement, and its small objects (measured).
    private const int BytesOfMovement = 2 * sizeof(int);
    private const int BytesOfFront = 500;

    private readonly Front[] halves;
    private readonly int copy;

    // The movements of the grid in this front, 3 x node + direction: first those that leave here, then the others. Each part goes up.
    private readonly int[] movements;
    private readonly int leaving;

    // The upper half of the front, row by row, in blocks of one length. The first `leaving` rows become the rows of U, and they stay. The others are what is left
    // for the front around this one, and their blocks go back when that front took them. Null: no answer, here or in a half.
    private double[]?[]? numbers;

    // Where each row starts: its block x the length of a block + its place there.
    private readonly int[] placeOfRow;

    private Front? around;
    private int waitsFor;

    // The number on the diagonal before its root. It is the stiffness of one movement when each movement after it is free.
    public double SmallestPivot { get; private set; } = double.PositiveInfinity;

    public double LargestPivot { get; private set; }

    private Front(Front[] halves, int copy, int[] movements, int leaving)
    {
        (this.halves, this.copy, this.movements, this.leaving) = (halves, copy, movements, leaving);
        placeOfRow = new int[movements.Length];
        var (block, used) = (0, 0);
        for (var row = 0; row < movements.Length; row++)
        {
            var length = movements.Length - row;
            if (used + length > Blocks.Length || row == leaving && row > 0)
                (block, used) = (block + 1, 0);
            placeOfRow[row] = block * Blocks.Length + used;
            used += length;
        }
        BlockCount = block + 1;
        BlocksOfLeft = leaving == movements.Length ? 0 : BlockCount - placeOfRow[leaving] / Blocks.Length;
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

    private int BlockCount { get; }

    private int BlocksOfLeft { get; }

    // The rows of a small front that stay fill a small part of their block, so they go to an array of their own length.
    private bool IsSmall => BlockCount - BlocksOfLeft <= 1;

    private int NumbersThatStay => leaving * movements.Length - leaving * (leaving - 1) / 2;

    // The most bytes that the solver has at one time for a grid. This plays Remove() without its numbers: each thread takes the newest front that is ready, and a front takes the time of
    // its multiplications. Infinite: a row is longer than a block.
    public static double BytesOf(Grid grid, int threads)
    {
        var fronts = Of(grid);
        if (fronts.Exists(front => front.movements.Length > Blocks.Length))
            return double.PositiveInfinity;
        var ready = new Stack<Front>(Enumerable.Reverse(fronts).Where(front => front.halves.Length == 0));
        var works = new PriorityQueue<Front, double>();
        var (time, blocks, most, small) = (0.0, 0L, 0L, 0L);
        while (ready.Count > 0 || works.Count > 0)
        {
            while (ready.Count > 0 && works.Count < threads)
            {
                var front = ready.Pop();
                blocks += front.BlockCount;
                most = Math.Max(most, blocks);
                blocks -= front.halves.Sum(half => half.BlocksOfLeft);
                double size = front.movements.Length, left = size - front.leaving;
                works.Enqueue(front, time + (size * size * size - left * left * left) / 3 + StartOfFront * size * size);
            }
            works.TryDequeue(out var done, out time);
            if (done!.IsSmall)
            {
                small += done.NumbersThatStay;
                blocks -= done.BlockCount - done.BlocksOfLeft;
            }
            if (done.around is not null && --done.around.waitsFor == 0)
                ready.Push(done.around);
        }
        return sizeof(double) * ((double)most * Blocks.Length + small) + fronts.Sum(front => (double)BytesOfFront + BytesOfMovement * front.movements.Length);
    }

    // The front of the bricks from `from` up to `to`, or null when each one is empty.
    private static Front? Of(Grid grid, int[] from, int[] to, List<Front> fronts)
    {
        grid.Stop.ThrowIfCancellationRequested();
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
    public static void Remove(List<Front> fronts, int threads, Func<int, (int[] Movements, double[] Matrix)> stiffnessOfCopy, CancellationToken stop)
    {
        // A thread takes the newest front first, so few fronts wait for the front around them.
        var blocks = Blocks.Free;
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
                    front.Remove(stiffnessOfCopy, stop);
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
        // The free blocks stay until here, thus no block comes two times and the forecast is right.
        GC.KeepAlive(blocks);
        cause?.Throw();
    }

    private void Remove(Func<int, (int[] Movements, double[] Matrix)> stiffnessOfCopy, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (halves.Any(half => half.numbers is null))
            return;
        var size = movements.Length;
        var front = new double[BlockCount][];
        for (var block = 0; block < front.Length; block++)
            front[block] = Blocks.Take();
        if (halves.Length == 0)
        {
            var (all, matrix) = stiffnessOfCopy(copy);
            Add(front, all, row => matrix.AsSpan(row * all.Length + row, all.Length - row));
        }
        foreach (var half in halves)
        {
            var its = half.numbers!;
            Add(front, half.movements[half.leaving..], row => half.Row(its, half.leaving + row));
            for (var block = its.Length - half.BlocksOfLeft; block < its.Length; block++)
            {
                Blocks.GiveBack(its[block]!);
                its[block] = null;
            }
        }

        for (var from = 0; from < leaving; from += Step)
        {
            var to = Math.Min(from + Step, leaving);
            for (var row = from; row < to; row++)
            {
                Subtract(front, row, from, row);
                var own = Row(front, row);
                var pivot = own[0];
                SmallestPivot = Math.Min(SmallestPivot, pivot);
                LargestPivot = Math.Max(LargestPivot, pivot);
                if (!(pivot > 0))
                    return;
                var root = Math.Sqrt(pivot);
                own[0] = root;
                for (var column = 1; column < own.Length; column++)
                    own[column] /= root;
            }
            for (var row = to; row < size; row++)
            {
                stop.ThrowIfCancellationRequested();
                Subtract(front, row, from, to);
            }
        }

        if (IsSmall && leaving > 0)
        {
            var block = front[0];
            front[0] = block[..NumbersThatStay];
            Blocks.GiveBack(block);
        }
        numbers = front;
    }

    // One row from its diagonal on.
    private Span<double> Row(double[]?[] its, int row) => its[placeOfRow[row] / Blocks.Length].AsSpan(placeOfRow[row] % Blocks.Length, movements.Length - row);

    // Gives the memory of an answer to the next one.
    public void Free()
    {
        if (numbers is not null)
            foreach (var block in numbers.Where(block => block?.Length == Blocks.Length))
                Blocks.GiveBack(block!);
        numbers = null;
    }

    private delegate Span<double> RowOf(int row);

    // Adds the upper half of a matrix. its: the movement of each row of the matrix.
    private void Add(double[][] front, int[] its, RowOf rowOf)
    {
        var places = Array.ConvertAll(its, movement => Array.BinarySearch(movements, 0, leaving, movement) is >= 0 and var place ? place
            : Array.BinarySearch(movements, leaving, movements.Length - leaving, movement));
        for (var row = 0; row < places.Length; row++)
        {
            var source = rowOf(row);
            var here = places[row];
            var own = Row(front, here);
            for (var column = row; column < places.Length; column++)
            {
                var there = places[column];
                if (there >= here)
                    own[there - here] += source[column - row];
                else
                    Row(front, there)[here - there] += source[column - row];
            }
        }
    }

    // Takes from one row of the front, from its diagonal on, its part of each row from `from` up to `to`.
    private void Subtract(double[][] front, int row, int from, int to)
    {
        var target = Row(front, row);
        ref var first = ref MemoryMarshal.GetReference(target);
        for (var before = from; before < to; before++)
        {
            var source = Row(front, before)[(row - before)..];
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
            var own = Row(numbers!, row);
            var number = answer[movements[row]] / own[0];
            answer[movements[row]] = number;
            for (var column = 1; column < own.Length; column++)
                answer[movements[row + column]] -= own[column] * number;
        }
    }

    // U x = y. The caller goes through the fronts from the last one to the first one.
    public void Backward(double[] answer)
    {
        for (var row = leaving - 1; row >= 0; row--)
        {
            var own = Row(numbers!, row);
            var number = answer[movements[row]];
            for (var column = 1; column < own.Length; column++)
                number -= own[column] * answer[movements[row + column]];
            answer[movements[row]] = number / own[0];
        }
    }

    // The memory of the fronts. A block that comes back serves again, so the solver never has more than its fronts need at one time. When no calculation
    // runs, no strong reference holds the free blocks, and the system takes them back.
    private static class Blocks
    {
        public const int Length = 8192;
        private static readonly WeakReference<ConcurrentBag<double[]>> Shared = new([]);

        public static ConcurrentBag<double[]> Free
        {
            get
            {
                lock (Shared)
                {
                    if (!Shared.TryGetTarget(out var free))
                        Shared.SetTarget(free = []);
                    return free;
                }
            }
        }

        // Each number is 0.
        public static double[] Take()
        {
            // A pinned array never moves, so the memory of a large part is not copied.
            if (!Free.TryTake(out var block))
                return GC.AllocateArray<double>(Length, pinned: true);
            Array.Clear(block);
            return block;
        }

        public static void GiveBack(double[] block) => Free.Add(block);
    }
}
