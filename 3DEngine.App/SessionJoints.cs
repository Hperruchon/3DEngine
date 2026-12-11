using System.Collections.Concurrent;
using Engine.Contracts;
using Engine.Contracts.Joints;

namespace ThreeDEngine.Desktop;

// ADR-0199 item 1 (phase R23, TASK-0497): the joints of the session in the window, as SessionSheets holds the sheets. One read gives
// the joints and the subscription, so no joint is missed. The events joint.created and joint.changed carry the whole record
// (CommandBus.JointFields), so the window needs no query: the action of the subscription runs inside the commit and only puts the
// record in a queue, and the render loop calls Apply.
internal sealed class SessionJoints : IDisposable
{
    private readonly ConcurrentQueue<(Guid Id, JointRecord? Joint)> _changes = new();
    private readonly IDisposable _subscription;
    private readonly List<JointRecord> _live = [];

    public SessionJoints(ISessionHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        _subscription = host.Session.Read((document, _) =>
        {
            foreach (var joint in document.Joints)
                _changes.Enqueue((joint.Id, joint));
            return host.Subscribe(OnEvent);
        }).GetAwaiter().GetResult();
        Apply();
    }

    // Inside the commit: no call of the session, and no wait.
    private void OnEvent(EventRecord record)
    {
        if (record.Payload is not IReadOnlyDictionary<string, object?> payload || payload.GetValueOrDefault("jointId") is not Guid id)
            return;
        switch (record.Kind)
        {
            case "joint.created":
            case "joint.changed":
                _changes.Enqueue((id, Record(id, payload)));
                break;
            case "joint.removed":
                _changes.Enqueue((id, null));
                break;
        }
    }

    // The record of the fields of the event (CommandBus.JointFields).
    private static JointRecord Record(Guid id, IReadOnlyDictionary<string, object?> payload) => new(
        id,
        (string)payload["kind"]!,
        (Guid)payload["parentBodyId"]!,
        (JointConnector)payload["parent"]!,
        (Guid)payload["childBodyId"]!,
        (JointConnector)payload["child"]!,
        (JointValue)payload["value"]!,
        (JointLimits?)payload["limits"],
        (string)payload["state"]!,
        // ADR-0231 item 1 (phase P11c2, TASK-0543): "opposite" or "same".
        (string)payload["alignment"]!,
        // ADR-0232 item 1 (phase R38a, TASK-0544): true for a joint as placed.
        payload["asPlaced"] is true);

    // The joints of the Document, as the last call of Apply left them: a new joint at the end, a changed joint at its place.
    public IReadOnlyList<JointRecord> Live => _live;

    // ADR-0232 item 4 (phase R38a, TASK-0544): the count of the calls of Apply that changed the list, so the host reads the marks
    // again after a joint changes and no body moves, as after an AddJoint as placed.
    public long Changes { get; private set; }

    // On the render loop: a created joint goes at the end, a changed joint keeps its place, and a removed joint goes.
    public void Apply()
    {
        while (_changes.TryDequeue(out var change))
        {
            Changes++;
            var index = _live.FindIndex(joint => joint.Id == change.Id);
            if (change.Joint is null)
            {
                if (index >= 0)
                    _live.RemoveAt(index);
            }
            else if (index >= 0)
                _live[index] = change.Joint;
            else
                _live.Add(change.Joint);
        }
    }

    public void Dispose() => _subscription.Dispose();
}
