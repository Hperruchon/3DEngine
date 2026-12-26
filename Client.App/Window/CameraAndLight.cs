using System.Numerics;
using Design.Contracts.View;
using ImGuiNET;

namespace Client.App.Ui;

// Row B7.13 (TASK-0695, ADR-0317 item 6, docs/design/screens.md): the card « Caméra et lumière ». The camera has the saved views, the lens and the picture
// with no perspective. The light has its three ready lights, its force, its shadow, and a sun that the person pulls around the part.
internal sealed class CameraAndLight
{
    // The part to follow, or the followed part when On. No Body: no part is chosen. No Name: the part left the project.
    internal sealed record FollowLine(Guid? Body, string? Name, bool On);

    public const string CameraItem = "CameraLight camera", LightItem = "CameraLight light", CloseItem = "CameraLight close", NameItem = "CameraLight name", KeepItem = "CameraLight keep",
        RenameItem = "CameraLight rename", RemoveItem = "CameraLight remove", LensItem = "CameraLight lens", FlatItem = "CameraLight flat", ForceItem = "CameraLight force",
        ShadowItem = "CameraLight shadow", SunItem = "CameraLight sun", FollowItem = "CameraLight follow";

    private const float Wide = 440f, Gap = 6f, Edge = 8f, HintHeight = 24f;
    private const uint NameLength = 128;

    private static readonly (string Text, SunLight Light)[] Ready = [("light.work", SunLight.Work), ("light.photo", SunLight.Photo), ("light.against", SunLight.Against)];

    private IReadOnlyList<SavedViewRecord> _views = [];
    private double? _lens;
    private Vector3 _right = Vector3.UnitX, _up = Vector3.UnitZ, _forward = Vector3.UnitY;
    private FollowLine? _follow;
    private bool _open, _lightTab, _behind, _past;
    private string _name = "";

    public bool Open
    {
        get => _open;
        set => (_open, Rectangle, Sun, _views) = (value, null, null, []);
    }

    // The light in the hand: a state of the window. Only a saved view keeps a light (ADR-0317 item 5).
    public SunLight Light { get; set; } = SunLight.Work;

    public Guid? Chosen { get; private set; }

    public Vector4? Rectangle { get; private set; }

    public Vector4? Sun { get; private set; }

    public static string ViewItem(int row) => $"CameraLight view {row}";

    public static string ReadyItem(int light) => $"CameraLight ready {light}";

    public bool Covers(double x, double y) => (Rectangle is { } card && Theme.Within(card, x, y)) || (Sun is { } sun && Theme.Within(sun, x, y));

    // The host gives the views of the project, the lens in the hand (null for no perspective), the axes of the picture, and the part to follow (null where nothing moves).
    public void Show(IReadOnlyList<SavedViewRecord> views, double? lens, Vector3 right, Vector3 up, Vector3 forward, FollowLine? follow)
    {
        (_views, _lens, _right, _up, _forward, _follow) = (views, lens, right, up, forward, follow);
        if (Chosen is { } id && views.All(view => view.Id != id))
            Choose(null, "");
    }

    public void Choose(Guid? view, string name) => (Chosen, _name) = (view, name);

    public void Draw(bool shown, Vector4 free, float least, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        (Rectangle, Sun) = (null, null);
        if (!shown || !_open)
            return;
        var width = Math.Min(Wide, free.Z - free.X - Edge);
        var line = least + Gap;
        // The height does not follow the number of views: the free part above the card places the picture, and it is the same after each opening.
        var fixedLines = _follow is null ? 3f : 4f;
        var rows = Math.Clamp((int)((((free.W - free.Y) * 0.5f) - (fixedLines * line)) / line), 1, 2);
        var list = rows * line;
        var height = (2f * Edge) + (_lightTab ? (3f * line) + HintHeight : (fixedLines * line) + list) - Gap;
        ImGui.SetNextWindowPos(new((free.X + free.Z) / 2f, free.W - 4f), ImGuiCond.Always, new(0.5f, 1f));
        ImGui.SetNextWindowSize(new(width, height));
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Edge, Edge));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Gap, Gap));
        if (ImGui.Begin("###CameraAndLight", Bare))
        {
            var inner = width - (2f * Edge);
            var tab = new Vector2((inner - least - (2f * Gap)) / 2f, least);
            if (Button(CameraItem, texts.Get("camera-light.camera"), tab, !_lightTab, items))
                _lightTab = false;
            ImGui.SameLine();
            if (Button(LightItem, texts.Get("camera-light.light"), tab, _lightTab, items))
                _lightTab = true;
            ImGui.SameLine();
            if (Theme.Round(CloseItem, "close", texts.Get("camera-light.close"), ImGui.GetCursorScreenPos(), least, false, items))
                _open = false;
            if (_lightTab)
                DrawLight(inner, least, texts, items);
            else
                DrawCamera(inner, least, list, texts, actions, items);
            var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
        if (_lightTab && _open && Rectangle is { } card)
            DrawSun(free with { W = card.Y }, least, items);
    }

    private const ImGuiWindowFlags Bare = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    private void DrawCamera(float inner, float least, float list, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (_views.Count == 0)
        {
            var top = ImGui.GetCursorPosY();
            ImGui.SetCursorPosY(top + ((list - Gap - HintHeight) / 2f));
            Hint(texts.Get("camera-light.none"), inner);
            ImGui.SetCursorPosY(top + list);
        }
        else
            DrawViews(inner, least, list, texts, actions, items);

        // The name of a view in the project replaces that view; another name keeps a new one.
        var given = _name.Trim();
        var same = _views.FirstOrDefault(view => view.Id == Chosen && view.Name == given) ?? _views.FirstOrDefault(view => view.Name == given);
        var keep = new Vector2(Math.Min(150f, inner * 0.38f), least);
        ImGui.SetWindowFontScale(0.8f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (least - ImGui.GetFontSize()) / 2f));
        ImGui.SetNextItemWidth(inner - keep.X - Gap);
        ImGui.InputTextWithHint("###name of the view", NewName(texts), ref _name, NameLength);
        ImGui.PopStyleVar();
        Keep(NameItem, items);
        ImGui.SameLine();
        if (Button(KeepItem, texts.Get(same is null ? "camera-light.keep" : "camera-light.replace"), keep, false, items))
            actions.Add(new KeepViewAction(same?.Id, given.Length == 0 ? NewName(texts) : given));

        var flat = new Vector2(Math.Min(170f, inner * 0.45f), least);
        // With no perspective, the slider waits at the lens of an eye, 50 mm; a pull on it gives the perspective back.
        var lens = (float)(_lens ?? 50.0);
        if (Slider(LensItem, texts.Get(_lens is null ? "camera-light.lens" : "camera-light.lens-size"), ref lens, 12f, 200f, inner - flat.X - Gap, least, items, ImGuiSliderFlags.Logarithmic))
            actions.Add(new LensAction(lens));
        ImGui.SameLine();
        if (Button(FlatItem, texts.Get("camera-light.flat"), flat, _lens is null, items))
            actions.Add(new LensAction(_lens is null ? 50.0 : null));
        if (_follow is { } follow)
            DrawFollow(follow, new Vector2(inner, least), texts, actions, items);
    }

    // Row B7.14: one line. The button starts and stops; with no part it says how to have one.
    private static void DrawFollow(FollowLine follow, Vector2 size, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (follow.Body is not { } body)
        {
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((size.Y - HintHeight) / 2f));
            Hint(texts.Get("camera-light.follow-none"), size.X);
        }
        else if (Named(FollowItem, follow.Name is { } name ? WindowTexts.Say(follow.On ? "camera-light.follows" : "camera-light.follow", name) : texts.Get("camera-light.follow-gone"), size, follow.On, items))
            actions.Add(new FollowAction(follow.On ? null : body));
    }

    private void DrawViews(float inner, float least, float list, WindowTexts texts, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        // The last gap of the list is the gap under it.
        if (ImGui.BeginChild("views", new Vector2(inner, list - Gap)))
        {
            Theme.Scroll();
            var room = ImGui.GetContentRegionAvail().X;
            for (var row = 0; row < _views.Count; row++)
            {
                var view = _views[row];
                var chosen = view.Id == Chosen;
                var given = _name.Trim();
                var rename = chosen && given.Length > 0 && given != view.Name;
                var side = Math.Min(130f, room * 0.3f);
                var width = room - (chosen ? side + Gap : 0f) - (rename ? side + Gap : 0f);
                ImGui.PushID(row);
                if (Named(ViewItem(row), view.Name, new Vector2(width, least), chosen, items))
                    actions.Add(new ShowViewAction(view.Id));
                if (rename)
                {
                    ImGui.SameLine();
                    if (Button(RenameItem, texts.Get("camera-light.rename"), new Vector2(side, least), false, items))
                        actions.Add(new RenameViewAction(view.Id, given));
                }

                if (chosen)
                {
                    ImGui.SameLine();
                    if (Button(RemoveItem, texts.Get("camera-light.remove"), new Vector2(side, least), false, items))
                        actions.Add(new RemoveViewAction(view.Id));
                }

                ImGui.PopID();
            }
        }

        ImGui.EndChild();
    }

    private void DrawLight(float inner, float least, WindowTexts texts, IDictionary<string, Vector4> items)
    {
        var third = new Vector2((inner - (2f * Gap)) / 3f, least);
        for (var ready = 0; ready < Ready.Length; ready++)
        {
            if (ready > 0)
                ImGui.SameLine();
            if (Button(ReadyItem(ready), texts.Get(Ready[ready].Text), third, Light == Ready[ready].Light, items))
                Light = Ready[ready].Light;
        }

        var half = (inner - Gap) / 2f;
        var force = Light.Force * 100f;
        if (Slider(ForceItem, texts.Get("camera-light.force") + " : %.0f %%", ref force, 0f, 100f, half, least, items))
            Light = Light with { Force = MathF.Round(force) / 100f };
        ImGui.SameLine();
        // The square root gives the usual suns, 0.04 to 0.1, a good part of the slider.
        var soft = MathF.Sqrt(Light.Softness) * 100f;
        if (Slider(ShadowItem, texts.Get("camera-light.soft") + " : %.0f %%", ref soft, 0f, 100f, half, least, items))
            Light = Light with { Softness = MathF.Round(soft) * MathF.Round(soft) / 10_000f };
        Hint(texts.Get("camera-light.pull"), inner);
    }

    // The sun is a point of a ball around the part. A pull past the edge of the ball and back takes it to the other side, behind the part, where
    // it shows as a ring. It stays above the floor.
    private void DrawSun(Vector4 room, float least, IDictionary<string, Vector4> items)
    {
        var centre = new Vector2((room.X + room.Z) / 2f, (room.Y + room.W) / 2f);
        var radius = 0.35f * Math.Min(room.Z - room.X, room.W - room.Y);
        if (radius < least)
            return;
        var toward = Vector3.Normalize(Light.Toward);
        var at = centre + (radius * new Vector2(Vector3.Dot(toward, _right), -Vector3.Dot(toward, _up)));
        var half = new Vector2(least / 2f, least / 2f);
        ImGui.SetNextWindowPos(at - half);
        ImGui.SetNextWindowSize(2f * half);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin("###Sun", Bare | ImGuiWindowFlags.NoBackground))
        {
            ImGui.InvisibleButton("sun", 2f * half);
            Keep(SunItem, items);
            if (ImGui.IsItemActivated())
                (_behind, _past) = (Vector3.Dot(toward, _forward) > 0f, false);
            if (ImGui.IsItemActive())
                Light = Light with { Toward = Pulled((ImGui.GetIO().MousePos - centre) / radius) };
            Sun = new(at.X - half.X, at.Y - half.Y, at.X + half.X, at.Y + half.Y);
            var behind = Vector3.Dot(toward, _forward) > 0f;
            var list = ImGui.GetWindowDrawList();
            list.AddCircleFilled(at, 13f, Theme.Casing);
            if (behind)
                list.AddCircle(at, 10f, Theme.Amber, 0, 3f);
            else
                list.AddCircleFilled(at, 11f, Theme.Amber);
            var ray = centre - at;
            if (ray.Length() > 60f)
                Theme.ForceArrow(ImGui.GetBackgroundDrawList(), at + (ray * (20f / ray.Length())), at + (ray * 0.6f));
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    private Vector3 Pulled(Vector2 at)
    {
        var length = at.Length();
        if (length > 1f)
            (at, _past) = (at / length, true);
        else if (_past)
            (_behind, _past) = (!_behind, false);
        var depth = MathF.Sqrt(Math.Max(0f, 1f - at.LengthSquared()));
        var toward = (at.X * _right) - (at.Y * _up) + ((_behind ? depth : -depth) * _forward);
        return Vector3.Normalize(toward with { Z = Math.Max(toward.Z, 0.15f) });
    }

    private string NewName(WindowTexts texts)
    {
        var number = 1;
        while (_views.Any(view => view.Name == $"{texts.Get("camera-light.view")} {number}"))
            number++;
        return $"{texts.Get("camera-light.view")} {number}";
    }

    private static bool Button(string item, string text, Vector2 size, bool on, IDictionary<string, Vector4> items)
    {
        Fit(text, size.X - (2f * ImGui.GetStyle().FramePadding.X));
        if (on)
            ImGui.PushStyleColor(ImGuiCol.Button, ImGui.ColorConvertU32ToFloat4(Theme.Accent) with { W = 0.3f });
        var pressed = ImGui.Button(text + "###" + item, size);
        if (on)
            ImGui.PopStyleColor();
        Keep(item, items);
        return pressed;
    }

    // A name of the person can hold "##", so it is a drawn text and not a label.
    private static bool Named(string item, string name, Vector2 size, bool on, IDictionary<string, Vector4> items)
    {
        var at = ImGui.GetCursorScreenPos();
        var pressed = Button(item, "", size, on, items);
        ImGui.SetWindowFontScale(0.8f);
        ImGui.GetWindowDrawList().AddText(at + new Vector2(10f, (size.Y - ImGui.GetFontSize()) / 2f), Theme.BarText, Theme.Fit(name, size.X - 20f));
        return pressed;
    }

    private static bool Slider(string item, string format, ref float value, float low, float high, float width, float least, IDictionary<string, Vector4> items, ImGuiSliderFlags flags = ImGuiSliderFlags.None)
    {
        Fit(format, width - 12f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8f, (least - ImGui.GetFontSize()) / 2f));
        ImGui.PushStyleVar(ImGuiStyleVar.GrabMinSize, 24f);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, Theme.Accent & 0x66FFFFFF);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, Theme.Accent & 0x99FFFFFF);
        ImGui.SetNextItemWidth(width);
        var pulled = ImGui.SliderFloat("###" + item, ref value, low, high, format, ImGuiSliderFlags.NoInput | flags);
        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
        Keep(item, items);
        return pulled;
    }

    private static void Hint(string text, float room)
    {
        Fit(text, room);
        ImGui.TextUnformatted(text);
    }

    // The largest letters that keep the text whole.
    private static void Fit(string text, float room)
    {
        ImGui.SetWindowFontScale(1f);
        ImGui.SetWindowFontScale(Math.Clamp(room / Math.Max(ImGui.CalcTextSize(text).X, 1f), 0.55f, 0.8f));
    }

    private static void Keep(string item, IDictionary<string, Vector4> items)
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[item] = new(from.X, from.Y, to.X, to.Y);
    }
}
