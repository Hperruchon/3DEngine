using System.Collections.Concurrent;

namespace Design.Api.Http;

// The direction of a picture: the view of the person, one of three flat views, or the view from a corner.
public enum PictureView
{
    Current,
    Front,
    Top,
    Right,
    Iso,
}

public sealed record PictureRequest(PictureView View, int Width, int Height, Guid? Proposal);

// Row B16.12 (TASK-1763): the requests of GET /picture that wait for the thread that draws. The surface knows no window: a host with a window says
// that it draws, and gives the PNG file of one request after each frame. A picture is a read, so nothing here changes the Document.
public sealed class Pictures : IDisposable
{
    // No frame in this time: the window does something else, and the agent gets an answer.
    private readonly TimeSpan _limit;
    private readonly ConcurrentQueue<Waiting> _waiting = new();
    private readonly object _lock = new();
    private bool _draws;

    internal Pictures(TimeSpan? limit = null) => _limit = limit ?? TimeSpan.FromSeconds(5);

    internal bool Draws
    {
        get { lock (_lock) return _draws; }
    }

    public void Begin()
    {
        lock (_lock)
            _draws = true;
    }

    // The window closes: each request that waits gets its answer now.
    public void End()
    {
        lock (_lock)
        {
            _draws = false;
            while (_waiting.TryDequeue(out var next))
                next.Answer.TrySetCanceled();
        }
    }

    public void Dispose() => End();

    // Draws the oldest request that still waits, at most one. The function gives null when the proposal is not open. A picture that fails goes to its
    // request and never stops the window.
    public void Answer(Func<PictureRequest, byte[]?> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        while (_waiting.TryDequeue(out var next))
        {
            if (next.Answer.Task.IsCompleted)
                continue;
            try
            {
                next.Answer.TrySetResult(draw(next.Request));
            }
            catch (Exception ex)
            {
                next.Answer.TrySetException(ex);
            }

            return;
        }
    }

    // Throws TimeoutException with no frame in the limit, and OperationCanceledException when the window closed or the caller left.
    internal async Task<byte[]?> Ask(PictureRequest request, CancellationToken ct)
    {
        var next = new Waiting(request, new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously));
        lock (_lock)
        {
            if (!_draws)
                throw new OperationCanceledException("The window closed.");
            _waiting.Enqueue(next);
        }

        try
        {
            return await next.Answer.Task.WaitAsync(_limit, ct).ConfigureAwait(false);
        }
        finally
        {
            // A request that nobody waits for is not drawn.
            next.Answer.TrySetCanceled(CancellationToken.None);
        }
    }

    private sealed record Waiting(PictureRequest Request, TaskCompletionSource<byte[]?> Answer);
}
