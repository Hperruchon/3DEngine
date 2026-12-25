using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0174 (phase R31a, TASK-0419): the ring with no selected body. Since row B2.7 (TASK-0672) it shows
// for a section only: the tools of the part are in the spaces.
internal sealed unsafe partial class WindowUi
{
    // ADR-0174 item 1: the caption of a landscape ring of the part, after "TOOLS FOR".
    internal const string PartCaption = "the part";

    // ADR-0174 item 1: true when the ring of this frame holds the tools of the part.
    private bool _partRing;

    // ADR-0174 item 1: true when the frame shows the ring of the part: no selected body, no active sketch, no open pad, no open
    // images, no sheet page, no home screen, no lines of a flat view and no open net of the views. On the light paper of the
    // lines of a flat view the labels of the ring do not read, and the ring covers the drawing. The open net covered the ring
    // at 640 by 360 and at 560 by 560.
    private bool PartRingShows(LiveBody? body)
        => body is null && !_sketchActive && _pad is null && !_imagesShown && !PageOpen && _home is null && _viewLines is null && _section is not null;

    // ADR-0174 item 1: with no centre from the host, the middle of the scene less the fixed controls of the last frame, else of
    // the display. The structure view does not count, so the ring does not move when the view opens or folds.
    private Vector2 PartCentre(Vector2 displaySize)
    {
        if (FreePixels(_lastFixed) is { } free)
            return new Vector2((free.X + free.Z) / 2f, (free.Y + free.W) / 2f);
        return displaySize / 2f;
    }
}
