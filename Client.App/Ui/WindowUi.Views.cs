using System.Numerics;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Models;

namespace Client.App.Ui;

// ADR-0138 (phase R21b, TASK-0370): the keys of the six flat views of the camera and of the return to the 3D view, the paper of their
// lines, and the free part of the scene. The menu of the views is a piece since row B2.7 (TASK-0672). The keys 1, 3 and 7 give Front, Right and
// Top, with Control Back, Left and Bottom, and 0 gives the 3D view.
internal sealed unsafe partial class WindowUi
{
    public const string HomeViewCommand = "Home view";

    // The view of the camera of this frame, from the host.
    private FlatView? _view;

    // The count of frames in which the keys of the views rest after Control and K (see Frame).
    private int _quietViewKeys;

    // The host gives the view of the camera before each frame.
    public void ShowView(FlatView? view) => _view = view;

    // ADR-0140 item 2 (phase R21c, TASK-0372): the display of the last frame, for the free part of the scene.
    private Vector2 _frameDisplay;

    // ADR-0140 item 2: the free part of the scene in the windows of the last frame, in normalized coordinates (left, bottom,
    // right, top): inside the safe area less 16 pixels; right of the panel or the rows at the left of a landscape display, 16
    // pixels from them; under the windows of the upper band (the top bar, the path line and the command line) and above the
    // windows of the lower band (the anchors), 8 pixels from them; on a portrait display above the rows under the part. A
    // part of less than 100 pixels on a side gives the whole picture.
    internal (double X0, double Y0, double X1, double Y1) FreePart()
    {
        var (width, height) = (Math.Max(_frameDisplay.X, 1f), Math.Max(_frameDisplay.Y, 1f));
        // ADR-0601: with no such part, the whole picture less the room of a docked answer card.
        var free = FreePixels(_panels.Concat(_fixed)) ?? Pieces.AnswerCard.Room(new(0f, 0f, width, height));
        return ((2.0 * free.X / width) - 1.0, 1.0 - (2.0 * free.W / height), (2.0 * free.Z / width) - 1.0, 1.0 - (2.0 * free.Y / height));
    }

    // ADR-0140 item 3: the free part in pixels (left, top, right, bottom) among the windows, or null for the whole picture.
    // ADR-0166 item 3 (TASK-0406): the paper of the lines takes it from the windows of the last frame.
    private Vector4? FreePixels(IEnumerable<Vector4> windows)
    {
        var (width, height) = (_frameDisplay.X, _frameDisplay.Y);
        if (!(width > 0 && height > 0))
            return null;
        var portrait = width < height;
        var (left, top, right, bottom) = (16f + _inset.X, 16f + _inset.Y, width - 16f - _inset.Z, height - 16f - _inset.W);
        foreach (var box in windows.Concat(_rowsArea is { } rows ? [rows] : Array.Empty<Vector4>()))
        {
            if (!portrait && box.X < width * 0.25f && box.Z < width * 0.6f && box.Y < height * 0.6f && box.W > height * 0.2f)
                left = Math.Max(left, box.Z + 16f);

            // Finding V191 of the codebase review of 2026-11-14 (e) (TASK-0379): a tall window at the right edge, as the
            // window of the live sketches, cuts the part as the panel at the left does. Until TASK-0379 Frame put the part
            // under it.
            if (!portrait && box.Z > width * 0.75f && box.X > width * 0.4f && box.Y < height * 0.6f && box.W > height * 0.2f)
                right = Math.Min(right, box.X - 16f);
            if (box.W < height * 0.2f)
                top = Math.Max(top, box.W + 8f);
            if (box.Y > height * 0.8f)
                bottom = Math.Min(bottom, box.Y - 8f);
        }

        bottom = portrait && _rowsUnder && _rowsArea is { } under ? Math.Min(bottom, under.Y - 8f) : bottom;
        (left, top, right, bottom) = Pieces.AnswerCard.Room(new(left, top, right, bottom)) is var room ? (room.X, room.Y, room.Z, room.W) : default;
        if (right - left < 100f || bottom - top < 100f)
            return null;
        return new Vector4(left, top, right, bottom);
    }
}
