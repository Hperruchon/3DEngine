using Design.Contracts.Joints;

namespace Design.Core.Queries;

// ADR-0311 item 5, through each chain of joints (R-0503): two bodies that an open joint can have moved against each other.
// The bodies are the points of a graph and the joints are its links. A body that no joint places has a link to the ground, so a lid on an
// open slider also moves against a box with no joint. The open joint counts when it is on the way between the two bodies. In a loop there
// are several ways, and the answer takes them all: more pairs have no word.
internal sealed class OpenJoints
{
    private static readonly Guid Ground = Guid.Empty;

    // The body before each body on the way from the ground, and the bodies whose last link is open or is in one loop with an open joint.
    private readonly Dictionary<Guid, (Guid Up, int Depth)> _before = new() { [Ground] = (Ground, 0) };
    private readonly HashSet<Guid> _moved = [];
    private readonly bool _none;

    public OpenJoints(IEnumerable<JointRecord> all, IReadOnlyCollection<Guid> bodies)
    {
        // A joint whose body a step consumed places nothing.
        var joints = all.Where(joint => bodies.Contains(joint.ParentBodyId) && bodies.Contains(joint.ChildBodyId) && joint.ParentBodyId != joint.ChildBodyId).ToList();
        _none = joints.All(joint => joint.Value == JointValue.None);
        if (_none)
            return;

        var placed = joints.Where(joint => joint.State == JointRecord.Tight).Select(joint => joint.ChildBodyId).ToHashSet();
        List<(Guid A, Guid B, bool Open)> links = [.. joints.Select(joint => (joint.ParentBodyId, joint.ChildBodyId, joint.Value != JointValue.None))];
        links.AddRange(bodies.Where(body => !placed.Contains(body)).Select(body => (Ground, body, false)));

        var next = links.Concat(links.Select(link => (A: link.B, B: link.A, link.Open))).ToLookup(link => link.A, link => link.B);
        var queue = new Queue<Guid>([Ground]);
        while (queue.TryDequeue(out var at))
        {
            foreach (var body in next[at].Where(body => _before.TryAdd(body, (at, _before[at].Depth + 1))))
                queue.Enqueue(body);
        }

        // Each link that is not on the way of a body closes a loop. Two loops with a common link are one.
        var loop = _before.Keys.ToDictionary(body => body);
        Guid First(Guid body) => loop[body] == body ? body : loop[body] = First(loop[body]);
        links.RemoveAll(link => !_before.ContainsKey(link.A) || !_before.ContainsKey(link.B));
        foreach (var way in links.Select(link => Way(link.A, link.B).ToList()))
            way.ForEach(body => loop[First(body)] = First(way[0]));
        var open = links.Where(link => link.Open).Select(link => First(Way(link.A, link.B).First())).ToHashSet();
        _moved.UnionWith(_before.Keys.Where(body => open.Contains(First(body))));
    }

    // A body that the ground does not reach has an unknown place, so it counts as moved.
    public bool Between(Guid a, Guid b)
        => !_none && (!_before.ContainsKey(a) || !_before.ContainsKey(b) || Way(a, b).Any(_moved.Contains));

    // The links between two bodies, each one by the body at its far end from the ground.
    private IEnumerable<Guid> Way(Guid a, Guid b)
    {
        while (a != b)
        {
            if (_before[a].Depth < _before[b].Depth)
                (a, b) = (b, a);
            yield return a;
            a = _before[a].Up;
        }
    }
}
