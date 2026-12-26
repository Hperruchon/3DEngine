using System.Globalization;
using System.Text.Json.Nodes;

namespace Client.App;

// One change of the list « Ordres ». A row is a line of the list that the person sees.
internal abstract record OrderChange;

// The new orders go after a line, or at the end. A joint with no « Départ » gets one, at the place that it has now.
internal sealed record AddOrders(JsonArray Orders, int? After) : OrderChange;

internal sealed record ReplaceOrder(int Row, JsonArray Orders) : OrderChange;

internal sealed record RemoveOrder(int Row) : OrderChange;

internal sealed record MoveOrder(int Row, bool Up) : OrderChange;

internal sealed record AllOrders(JsonArray Orders) : OrderChange;

// Row S3.8 (TASK-1687): what a change does to the stored orders. The hand, the typed line and the text of all the orders go through here.
internal static class OrderList
{
    // The new list, and the row that the person has in the hand after the change.
    public static (JsonArray Orders, int? Row) After(string? orders, OrderChange change, IReadOnlyList<OrderJoint> joints)
    {
        var all = OrderWords.Parse(orders);
        var rows = OrderWords.Rows(all, joints);
        var row = change switch
        {
            AddOrders { After: { } after } => rows.ElementAtOrDefault(after),
            ReplaceOrder replace => rows.ElementAtOrDefault(replace.Row),
            RemoveOrder remove => rows.ElementAtOrDefault(remove.Row),
            MoveOrder move => rows.ElementAtOrDefault(move.Row),
            _ => null,
        };
        var item = row?.List[row.At];
        switch (change)
        {
            case AllOrders whole:
                all.Clear();
                Put(whole.Orders);
                return (all, null);
            case AddOrders add:
                return (all, RowOf(Put(add.Orders)));
            case ReplaceOrder replace when item is not null:
                var put = Put(replace.Orders);
                Drop();
                return (all, RowOf(put));
            case RemoveOrder when item is not null:
                Drop();
                return (all, null);
            case MoveOrder move when item is not null:
                var to = row!.At + (move.Up ? -1 : 1);
                if (to >= 0 && to < row.List.Count && IsStart(item) == IsStart(row.List[to]))
                {
                    row.List.RemoveAt(row.At);
                    row.List.Insert(to, item);
                }

                return (all, RowOf(item));
            default:
                return (all, null);
        }

        // Puts the typed orders after the row, or at the end. A « Départ » goes to the head and takes the place of the old one of its joint.
        JsonNode? Put(JsonArray typed)
        {
            var items = typed.DeepClone().AsArray().ToList();
            JsonNode? last = null;
            foreach (var start in items.Where(IsStart))
                Head(last = Free(start!), true);
            items.RemoveAll(IsStart);
            foreach (var joint in items.SelectMany(Joints).Distinct().Select(id => joints.FirstOrDefault(joint => joint.Id == id)).OfType<OrderJoint>())
                Head(StartOf(joint), false);
            if (items.Count == 0)
                return last;
            var (list, at) = row is null ? (all, all.Count) : IsStart(item) ? (all, all.TakeWhile(IsStart).Count()) : (row.List, row.List.IndexOf(item) + 1);
            if (row is { Line: true })
                list.Insert(at, last = new JsonArray([.. items.Select(Free!)]));
            else
                items.ForEach(one => list.Insert(at++, last = Free(one!)));
            return last;
        }

        void Head(JsonNode start, bool over)
        {
            var starts = all.TakeWhile(IsStart).ToList();
            var at = starts.FindIndex(other => OrderWords.JointOf(other!.AsObject()) == OrderWords.JointOf(start.AsObject()));
            if (at < 0)
                all.Insert(starts.Count, start);
            else if (over)
                all[at] = start;
        }

        void Drop()
        {
            row!.List.Remove(item);
            Prune(all);
        }

        int? RowOf(JsonNode? node)
        {
            var now = OrderWords.Rows(all, joints);
            for (var index = 0; node is not null && index < now.Count; index++)
            {
                if (ReferenceEquals(now[index].List[now[index].At], node))
                    return index;
            }

            return null;
        }
    }

    // The place that a joint has now, for the first order that moves it.
    public static JsonObject StartOf(OrderJoint joint) => new()
    {
        ["do"] = "start",
        ["axis"] = $"joint:{joint.Id:D}",
        ["at"] = Place(joint.Now),
        ["unit"] = joint.Turns ? "deg" : "mm",
    };

    public static string Place(double value) => (Math.Round(value, 9) + 0d).ToString("0.#########", CultureInfo.InvariantCulture);

    // Each joint that an order moves, also in a block.
    public static IEnumerable<Guid> Joints(JsonNode? node) => node switch
    {
        JsonArray list => list.SelectMany(Joints),
        JsonObject order => (OrderWords.JointOf(order) is { } id ? [id] : Enumerable.Empty<Guid>()).Concat(Joints(order["lines"])).Concat(Joints(order["orders"])),
        _ => [],
    };

    private static bool IsStart(JsonNode? item) => item is JsonObject order && OrderWords.Member(order, "do") == "start";

    private static JsonNode Free(JsonNode node)
    {
        (node.Parent as JsonArray)?.Remove(node);
        return node;
    }

    // A block with no line left goes away.
    private static bool Prune(JsonNode? node)
    {
        var inside = node as JsonArray ?? (node!["lines"] ?? node["orders"]) as JsonArray;
        if (inside is null)
            return false;
        foreach (var empty in inside.Where(Prune).ToList())
            inside.Remove(empty);
        return inside.Count == 0;
    }
}
