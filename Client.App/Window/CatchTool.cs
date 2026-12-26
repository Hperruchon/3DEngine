using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B5.7 (TASK-0692, docs/design/sheets/resistance.md, A9): the band under the box of a lid with a catch. It has the slider « Pencher la boîte » and
// what the lid does at this angle. When the filling decides, the two choices of the filling take the place of the slider. An arrow on the lid shows where
// it wants to go. The host gives each of them.
internal sealed class CatchTool
{
    // Angle is null when no number says what the lid does. Asks is true for the choices of the filling.
    public sealed record Band(string Sentence, float? Angle, bool Asks, (Vector2 Tail, Vector2 Head)? Pull);

    public const string TiltItem = "CatchTool tilt", FullItem = "CatchTool full", FillingItem = "CatchTool filling";

    private const float Wide = 600f, Beside = 12f;

    private Band? _band;

    // The body of the card, or null.
    public Guid? Body { get; private set; }

    public Vector4? Rectangle { get; private set; }

    public void Show(Guid? body, Band? band) => (Body, _band) = (body, band);

    public bool Covers(double x, double y) => Rectangle is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    public void DrawMarks()
    {
        if (_band?.Pull is { } pull)
            Theme.ForceArrow(ImGui.GetBackgroundDrawList(), pull.Tail, pull.Head);
    }

    // The band stands at the bottom of the free part of the view, beside the card. A wide card at the bottom of a phone sends it to the
    // top, so that the box shows between them.
    // The free place of a band of this height beside the card, or over a card that takes the bottom of a narrow window.
    internal static Vector4 Room(Vector4 free, Vector4? card, float height)
    {
        if (card is { } box && box.Z - box.X > (free.Z - free.X) / 2f && box.Y > (free.Y + free.W) / 2f)
            free.W = free.Y + height + 8f;
        else if (card is { } side && side.X < free.Z && side.Z > free.X && side.W > free.W - height && side.Y < free.W)
        {
            if (side.X + side.Z > free.X + free.Z)
                free.Z = side.X - Beside;
            else
                free.X = side.Z + Beside;
        }

        return free;
    }

    public void Draw(bool shown, Vector4 free, Vector4? card, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Rectangle = null;
        if (!shown || _band is not { } band || (band.Angle is null && !band.Asks))
            return;
        var height = least + 38f;
        free = Room(free, card, height);

        var width = Math.Min(Wide, free.Z - free.X - 8f);
        ImGui.SetNextWindowPos(new((free.X + free.Z) / 2f, free.W - 4f), ImGuiCond.Always, new(0.5f, 1f));
        ImGui.SetNextWindowSize(new(width, height));
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 6f));
        if (ImGui.Begin("###CatchTool", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var inner = width - 16f;
            Fit(band.Sentence, inner);
            ImGui.TextUnformatted(band.Sentence);
            ImGui.SetCursorPosY(height - least - 6f);
            if (band.Asks)
            {
                var gap = ImGui.GetStyle().ItemSpacing.X;
                var size = new Vector2((inner - gap) / 2f, least);
                Fit(texts.Get("catch.percent"), size.X - (2f * ImGui.GetStyle().FramePadding.X));
                if (ImGui.Button(texts.Get("catch.full"), size))
                    actions.Add(new FillingAction(Full: true));
                Keep(FullItem, items);
                ImGui.SameLine();
                if (ImGui.Button(texts.Get("catch.percent"), size))
                    actions.Add(new FillingAction(Full: false));
                Keep(FillingItem, items);
            }
            else if (band.Angle is { } angle)
            {
                ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (least - ImGui.GetFontSize()) / 2f));
                ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, 28f);
                ImGui.PushStyleColor(ImGuiCol.SliderGrab, Theme.Accent & 0x66FFFFFF);
                ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, Theme.Accent & 0x99FFFFFF);
                ImGui.SetNextItemWidth(inner);
                if (ImGui.SliderFloat("###tilt", ref angle, 0f, 180f, texts.Get("catch.tilt") + " : %.0f°", ImGuiSliderFlags.NoInput))
                    actions.Add(new TiltBoxAction(MathF.Round(angle)));
                Keep(TiltItem, items);
                ImGui.PopStyleColor(2);
                ImGui.PopStyleVar(2);
            }

            var (at, whole) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new(at.X, at.Y, at.X + whole.X, at.Y + whole.Y);
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    // The largest letters that keep the text whole.
    private static void Fit(string text, float room)
    {
        ImGui.SetWindowFontScale(1f);
        ImGui.SetWindowFontScale(Math.Clamp(room / Math.Max(ImGui.CalcTextSize(text).X, 1f), 0.6f, 0.9f));
    }

    private static void Keep(string item, IDictionary<string, Vector4> items)
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[item] = new(from.X, from.Y, to.X, to.Y);
    }
}
