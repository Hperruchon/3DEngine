using System.Numerics;
using Design.Mechanics.Solid;
using ImGuiNET;

namespace Client.App.Ui;

// Row S8.11 (TASK-1691, sheet B9): the band of a bent part. It gives a word to each colour, the value of the tapped place, and how many times the bend is
// drawn larger than it is.
internal sealed class StrengthTool
{
    public const string FactorItem = "strength:factor";

    private const float Wide = 640f;

    public sealed record Band(double Factor, string Point);

    private Band? _band;

    public Vector4? Rectangle { get; private set; }

    public void Show(Band? band) => _band = band;

    public bool Covers(double x, double y) => Rectangle is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    public void Draw(bool shown, ImFontPtr font, Vector4 free, Vector4? card, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Rectangle = null;
        if (!shown || _band is not { } band)
            return;
        ImGui.PushFont(font);
        var lineHeight = ImGui.GetTextLineHeight() + 4f;
        var most = least + (4 * lineHeight) + 16f;
        free = Theme.Room(free, card, most);
        var width = Math.Min(Wide, free.Z - free.X - 8f);
        var inner = width - 16f;
        // One line of six colours, or two lines of three on a narrow window.
        var columns = inner >= 560f ? BentPart.Bands + 1 : 3;
        var lines = (BentPart.Bands + 1) / columns;
        var pointHeight = ImGui.CalcTextSize(band.Point, false, inner).Y + 4f;
        // On a narrow window the card is below: the band goes to the top, and the part stays visible between the two.
        var narrow = columns == 3;
        ImGui.SetNextWindowPos(new((free.X + free.Z) / 2f, narrow ? free.Y + 4f : free.W - 4f), ImGuiCond.Always, new(0.5f, narrow ? 0f : 1f));
        ImGui.SetNextWindowSize(new(width, (lines * lineHeight) + pointHeight + least + 16f));
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8f, 6f));
        if (ImGui.Begin("###StrengthTool", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var (draw, start) = (ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos());
            for (var at = 0; at <= BentPart.Bands; at++)
            {
                var corner = start + new Vector2(at % columns * (inner / columns), at / columns * lineHeight);
                var side = lineHeight - 6f;
                draw.AddRectFilled(corner + new Vector2(0f, 1f), corner + new Vector2(side, side + 1f), BentMeshes.Colour(at < BentPart.Bands ? at : null), 3f);
                draw.AddText(corner + new Vector2(side + 5f, 0f), Theme.BarText, texts.Get(at switch
                {
                    0 => "strength.load-1",
                    1 => "strength.load-2",
                    2 => "strength.load-3",
                    3 => "strength.load-4",
                    4 => "strength.load-5",
                    _ => "strength.load-none",
                }));
            }

            ImGui.SetCursorScreenPos(start + new Vector2(0f, lines * lineHeight));
            ImGui.PushTextWrapPos(width - 8f);
            ImGui.TextUnformatted(band.Point);
            ImGui.PopTextWrapPos();
            ImGui.SetCursorScreenPos(start + new Vector2(0f, (lines * lineHeight) + pointHeight));
            var factor = (float)band.Factor;
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (least - ImGui.GetFontSize()) / 2f));
            ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, 28f);
            ImGui.PushStyleColor(ImGuiCol.SliderGrab, Theme.Accent & 0x66FFFFFF);
            ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, Theme.Accent & 0x99FFFFFF);
            ImGui.SetNextItemWidth(inner);
            if (ImGui.SliderFloat("###factor", ref factor, 1f, (float)StrengthChecks.MostFactor, texts.Get("strength.exaggerate") + "\u00a0: ×%.0f", ImGuiSliderFlags.NoInput) && MathF.Round(factor) != band.Factor)
                actions.Add(new ExaggerateAction(MathF.Round(factor)));
            var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            items[FactorItem] = new(low.X, low.Y, high.X, high.Y);
            ImGui.PopStyleColor(2);
            ImGui.PopStyleVar(2);
            var (place, whole) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new(place.X, place.Y, place.X + whole.X, place.Y + whole.Y);
        }

        ImGui.End();
        ImGui.PopStyleVar();
        ImGui.PopFont();
    }
}
