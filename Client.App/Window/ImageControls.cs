using System.Globalization;
using System.Numerics;
using Design.Contracts.Images;
using Design.Contracts.Sketch;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.14 (TASK-0682): the images. The page opens on the left, under the top bar: a file goes on an origin plane, two points and a distance
// give its size, and the assistant proposes a contour of it. It does not show while a sketch is active or a pad is open, and it comes back.
// ADR-0046, ADR-0047 and ADR-0172 give the rules, and they do not change.
internal sealed class ImageControls(WindowTexts texts)
{
    // Top is the place under the top bar, Right the right limit, and Bottom the lower limit. Least is the least height of a control.
    internal readonly record struct ImageFrame(float Left, float Top, float Right, float Bottom, float Least, string Unit);

    // The items of the page, for the rectangles. The person reads the texts of the language files.
    public const string ImagesName = "Images", CloseImagesLabel = "Close##Images", ImageFileLabel = "PNG file";
    public static readonly (string Label, Guid Datum)[] PlaceImageButtons =
        [("Place on XY", Datums.XY.Id), ("Place on XZ", Datums.XZ.Id), ("Place on YZ", Datums.YZ.Id)];
    public const string CalibrateLabel = "Calibrate", DistanceLabel = "Distance", ApplyCalibrationLabel = "Apply", CancelCalibrationLabel = "Cancel calibration";
    public const string ProposeLabel = "Propose contour", AcceptLabel = "Accept", RejectLabel = "Reject";

    private const float Width = 460f;

    private bool _open;
    private string _imagePath = string.Empty;
    private string _distance = "100";

    // The height of the content in the last frame, so the page is as high as its content.
    private float? _height;

    private IDictionary<string, Vector4> _items = new Dictionary<string, Vector4>();

    // The rectangle of the page in this frame; null when it does not show.
    public Vector4? ImagesRectangle { get; private set; }

    public void OpenImages() => _open = true;

    // Free is false while a sketch is active or a pad is open. True when the page shows in this frame.
    public void Take(ImagePanel? panel, bool free) => (Available, Shown) = (panel is not null, _open && panel is not null && free);

    // ADR-0172 item 4: true while the host has images, and when their page shows in this frame.
    public bool Available { get; private set; }

    public bool Shown { get; private set; }

    // The text of a distance. A comma is the decimal sign, as in the pad. A text that is not a number gives NaN, and the engine refuses it.
    internal static double CalibrationDistance(string text)
        => double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var distance) ? distance : double.NaN;

    // The short name of the asset of an image, its size in pixels, its plane and its scale.
    public static string ImageTitle(ImageRecord image)
        => WindowTexts.Say("image.title", $"{image.Asset[..8]} {image.Width}x{image.Height}", Datums.Find(image.DatumId)?.Name ?? "?", WindowTexts.Number(image.Scale.ToString("G4", CultureInfo.InvariantCulture)));

    private void Item(string item)
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        _items[item] = new Vector4(from.X, from.Y, to.X, to.Y);
    }

    private bool Button(string item, string text, float least, bool first = false)
    {
        if (!first)
            Theme.SameLineIfFits(Theme.ButtonWidth(text));
        var pressed = ImGui.Button($"{text}##{item}", new Vector2(0f, least));
        Item(item);
        return pressed;
    }

    private void Field(string item, ref string text, uint length, float width, float least)
    {
        ImGui.SetNextItemWidth(width);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X, Math.Max((least - ImGui.GetTextLineHeight()) / 2f, 0f)));
        ImGui.InputText($"##{item}", ref text, length);
        ImGui.PopStyleVar();
        Item(item);
    }

    public void Draw(ImagePanel? shown, ImageFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        ImagesRectangle = null;
        if (shown is not { } panel)
            return;
        _items = items;
        var least = frame.Least;
        var room = Math.Max(frame.Bottom - frame.Top, least);
        ImGui.SetNextWindowPos(new Vector2(frame.Left, frame.Top), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(Math.Clamp(frame.Right - frame.Left, 160f, Width), Math.Min(_height ?? room, room)), ImGuiCond.Always);
        // No bar while the display has room: a bar of one frame makes the buttons change their line, and a tap then misses them.
        var bar = _height < room ? ImGuiWindowFlags.NoScrollbar : ImGuiWindowFlags.None;
        if (ImGui.Begin($"###{ImagesName}", bar | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings))
        {
            ImGui.PushFont(Theme.BarFont);
            var name = texts.Get("tool.images");
            if (Theme.Line(CloseImagesLabel, "back", name, ImGui.GetCursorScreenPos(), new Vector2(60f + ImGui.CalcTextSize(name).X, least), Theme.BarText, false, items))
                _open = false;
            items[ImagesName] = items[CloseImagesLabel];
            ImGui.TextUnformatted(texts.Get("image.file"));
            Field(ImageFileLabel, ref _imagePath, 260, -1f, least);
            ImGui.TextUnformatted(texts.Get("image.place-on"));
            foreach (var (label, datum) in PlaceImageButtons)
            {
                if (Button(label, Datums.Find(datum)!.Name, least))
                    actions.Add(new PlaceImageAction(_imagePath, datum));
            }

            ImGui.Separator();
            foreach (var image in panel.Live)
            {
                Theme.Wrapped(ImageTitle(image));
                if (Button($"{CalibrateLabel} {ImageTitle(image)}", texts.Get("image.calibrate"), least, true))
                    actions.Add(new StartCalibrationAction(image.Id));
                if (Button($"{ProposeLabel} {ImageTitle(image)}", texts.Get("image.propose"), least))
                    actions.Add(new ProposeContourAction(image.Id));
            }

            // ADR-0047 item 3: the proposal shows on the scene until the person accepts or refuses it.
            if (panel.ProposalPoints > 0)
            {
                Theme.Wrapped(WindowTexts.Say("image.contour-of", panel.ProposalPoints));
                if (Button(AcceptLabel, texts.Get("proposal.accept"), least, true))
                    actions.Add(new AcceptContourAction());
                if (Button(RejectLabel, texts.Get("proposal.refuse"), least))
                    actions.Add(new RejectContourAction());
            }

            if (panel.Calibrating is not null)
            {
                Theme.Wrapped(WindowTexts.Say("image.tap-two", panel.Points));
                Field(DistanceLabel, ref _distance, 32, 120f, least);
                ImGui.SameLine();
                ImGui.TextUnformatted(frame.Unit);
                if (Button(ApplyCalibrationLabel, texts.Get("pad.apply"), least))
                    actions.Add(new CalibrateImageAction(CalibrationDistance(_distance)));
                if (Button(CancelCalibrationLabel, texts.Get("pad.cancel"), least))
                    actions.Add(new CancelCalibrationAction());
            }

            if (panel.Message is { } message)
                Theme.Wrapped(message);
            _height = ImGui.GetCursorPosY() + ImGui.GetStyle().WindowPadding.Y;
            ImGui.PopFont();
        }

        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        ImagesRectangle = new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y);
        ImGui.End();
    }
}
