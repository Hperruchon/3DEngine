using System.Text.Json;
using Engine.Contracts;

namespace ThreeDEngine.Desktop;

// Finding V242 of the codebase review of 2026-11-29 (TASK-0553): the reads of the window that hold the serial section of the session
// (CheckTravel, the marks of the constraints with GetFreeMotions, and the count of the overlaps) start again only after an event that
// can change a shape, a place or a joint. Until TASK-0553 each event started them again, also a hide and a rename, and a command of
// the window then waited for them on the thread of the frame.
internal sealed class ShapeChanges
{
    // The last payload of each body, with no name and no visibility.
    private readonly Dictionary<Guid, string> _bodies = [];

    private long _count;

    // The count of the events that changed a shape, a place or a joint. The events come inside each commit, and the frame reads the
    // count on its own thread.
    public long Count => Interlocked.Read(ref _count);

    // Counts one event, and gives true when it counted. An event of a sheet, of a requirement or of a group changes no shape, place or
    // joint: a group sends an event of each joint that it adds or removes. A body.changed counts when a part other than its name and
    // its visibility changed: its geometry, its placement, its fault or its role. Each other event counts, so a new kind of event
    // starts the reads again.
    public bool Take(EventRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (record.Kind.StartsWith("sheet.", StringComparison.Ordinal) || record.Kind.StartsWith("requirement.", StringComparison.Ordinal)
            || record.Kind.StartsWith("group.", StringComparison.Ordinal))
            return false;
        if (record.Kind == "body.changed" && record.Payload is IReadOnlyDictionary<string, object?> payload
            && payload.TryGetValue("bodyId", out var id) && id is Guid body)
        {
            var shape = JsonSerializer.Serialize(payload.Where(part => part.Key is not ("name" or "visible")).OrderBy(part => part.Key, StringComparer.Ordinal).ToDictionary());
            if (_bodies.TryGetValue(body, out var last) && last == shape)
                return false;
            _bodies[body] = shape;
        }

        Interlocked.Increment(ref _count);
        return true;
    }
}
