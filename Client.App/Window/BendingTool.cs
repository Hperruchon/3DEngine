using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0803 item 10 (row S4.1, TASK-1617): the tool "does it hold" over the view: an arrow where the force pushes, and the bar that the
// calculation found, from the force to the held end. The host gives the places on the display. The answer is on the answer card.
internal sealed class BendingTool
{
    // The arrow from its tail to its head, and the bar. Null for a part that is behind the eye or that nobody knows yet.
    public sealed record Marks((Vector2 Tail, Vector2 Head)? Push, (Vector2 Force, Vector2 Held)? Bar);

    private const float Width = 2.5f, Head = 11f, End = 5f;

    private Marks? _marks;

    // The body of the question, or null, and its last force in N.
    public Guid? Body { get; private set; }

    public double ForceN { get; private set; } = 10;

    // The number of marks that the last frame drew, for a test.
    internal int Drawn { get; private set; }

    // The name of the tool on the ring and in the command line.
    public static string Label(WindowTexts texts) => texts.Get("strength.open");

    public void Show(Guid? body, double forceN, Marks? marks) => (Body, ForceN, _marks) = (body, forceN, marks);

    public void Draw()
    {
        Drawn = 0;
        var list = ImGui.GetBackgroundDrawList();
        if (_marks?.Bar is { } bar)
        {
            Theme.Cased(list, bar.Force, bar.Held, Theme.Accent, Width);
            foreach (var end in new[] { bar.Force, bar.Held })
            {
                list.AddCircleFilled(end, End + 1.5f, Theme.Casing);
                list.AddCircleFilled(end, End, Theme.Accent);
            }
            Drawn++;
        }

        if (_marks?.Push is not { } push)
            return;
        var way = push.Head - push.Tail;
        way = way.Length() > 1f ? Vector2.Normalize(way) : Vector2.UnitY;
        var side = new Vector2(-way.Y, way.X);
        var back = push.Head - (way * Head);
        Theme.Cased(list, push.Tail, back, Theme.Accent, Width);
        list.AddTriangleFilled(push.Head + (way * 2f), back + (side * (Head * 0.6f)) - (way * 1.5f), back - (side * (Head * 0.6f)) - (way * 1.5f), Theme.Casing);
        list.AddTriangleFilled(push.Head, back + (side * (Head * 0.5f)), back - (side * (Head * 0.5f)), Theme.Accent);
        Drawn++;
    }
}
