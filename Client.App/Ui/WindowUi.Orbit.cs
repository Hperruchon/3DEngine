using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0095 (the redesign, slice l, TASK-0306): the look of the orbit ring of the render "mix". A landscape ring has a faint
// guide circle at its inner and outer edges; each segment has a light ground, an outline, a drawn icon above its label and
// the short label of the render; and a caption "TOOLS FOR" and the name of the selection is to the right of a body ring.
// The places of the segments and the taps do not change (ADR-0081 and its amendments).
internal sealed unsafe partial class WindowUi
{
    // The item of the icon of a segment, and of the caption of the ring.
    public static string RingIconItem(string label) => $"RingIcon:{label}";

    public const string RingCaptionItem = "Ring:caption";

    // The half size of an icon, and the space between the icon and the label under it.
    private const float IconHalf = 9f;
    private const float IconGap = 4f;

    // The short label of a segment, as the render writes it; the key of the segment stays its label.
    internal static string RingText(string label) => label switch
    {
        SetDistanceLabel => "Distance",
        SetSizeLabel => "Size",
        SketchOnFaceButtonLabel => "Sketch",
        // ADR-0174 item 2 (phase R31a, TASK-0419): the second level of the ring of the part gives the kind or the plane only.
        NewBoxLabel => "Box",
        NewCylinderLabel => "Cylinder",
        NewConeLabel => "Cone",
        NewSphereLabel => "Sphere",
        NewTorusLabel => "Torus",
        SketchOnFaceLabel => "Face",
        _ when NewSketchButtons.Any(button => button.Label == label) => label[^2..],
        _ => label,
    };

    // The guide of a landscape ring: a faint circle at its inner edge and one at its outer edge.
    private static void RingGuide(ImDrawListPtr list, RingLayout ring)
    {
        var faint = ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Border] with { W = 0.35f });
        list.AddCircle(ring.Centre, ring.Inner, faint, 128, 1f);
        list.AddCircle(ring.Centre, ring.Outer, faint, 128, 1f);
    }

    // The caption of a body ring: "TOOLS FOR" and the name, in capitals with a space after each letter, to the right of the
    // middle of the band, in the dim colour; none when it does not fit in the display.
    private void RingCaption(ImDrawListPtr list, RingLayout ring, string name, Vector2 displaySize)
    {
        var caption = Spaced($"TOOLS FOR {name}");
        var size = ImGui.CalcTextSize(caption);
        var place = new Vector2(ring.Centre.X + ring.Outer + 24f, ring.Centre.Y - (size.Y / 2f));
        if (place.X + size.X > Pieces.AnswerCard.Room(new(0f, 0f, displaySize.X - 16f - _inset.Z, displaySize.Y)).Z)
            return;
        list.AddText(place, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]), caption);
        _items[RingCaptionItem] = new Vector4(place.X, place.Y, place.X + size.X, place.Y + size.Y);
    }

    // A caption of the render: capitals with a space after each letter.
    internal static string Spaced(string text)
        => string.Join(" ", text.ToUpperInvariant().ToCharArray()).Replace("   ", "  ");

    // The labels that RingIcon draws an icon for. A kind of a constraint has none, so it keeps the plate of a wide label.
    private static readonly HashSet<string> RingIconLabels =
        [EditSketchLabel, RenameLabel, DimensionsLabel, NextPointLabel, ExtrudeLabel, MoveLabel, SetDistanceLabel, SetSizeLabel, HideLabel, ShowLabel, RemoveBodyLabel, SketchOnFaceButtonLabel, LineToolLabel, SelectToolLabel, CircleToolLabel, ArcToolLabel, ConstrainLabel, FinishLabel, BackLabel, NewLabel, PartSketchLabel, BodiesLabel, PartImagesLabel, ShowHiddenLabel,
         // ADR-0184 item 1 (phase R26, TASK-0447): the tools of the section.
         SectionLabel, SectionPlaneLabel, SectionOffsetLabel, SectionFlipLabel,
         // ADR-0199 item 2 (phase R23, TASK-0497): the tool of a pivot.
         TurnLabel,
         // ADR-0202 item 3 (phase R27, TASK-0503): the snap of a body.
         SnapLabel,
         // ADR-0212 item 5 (phase R36, TASK-0520): "Joint" and two kinds of a joint. "Fixed" is also the label of a kind of a
         // constraint, so it keeps the plate of a wide label, as that kind does.
         JointLabel, PivotLabel, SliderLabel];

    // The icon of a segment, drawn with the draw list at its centre: none for a label with no icon.
    private static bool RingIcon(ImDrawListPtr list, string label, Vector2 c, uint ink)
    {
        const float h = IconHalf;
        const float w = 1.6f;
        switch (label)
        {
            case MoveLabel:
                list.AddLine(c - new Vector2(h, 0f), c + new Vector2(h, 0f), ink, w);
                list.AddLine(c - new Vector2(0f, h), c + new Vector2(0f, h), ink, w);
                foreach (var d in new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY })
                {
                    var tip = c + (d * h);
                    var side = new Vector2(-d.Y, d.X) * 3f;
                    list.AddLine(tip, tip - (d * 3f) + side, ink, w);
                    list.AddLine(tip, tip - (d * 3f) - side, ink, w);
                }

                return true;
            case SetDistanceLabel:
                list.AddLine(c - new Vector2(0f, h), c + new Vector2(0f, h), ink, w);
                list.AddLine(c + new Vector2(-h * 0.6f, -h), c + new Vector2(h * 0.6f, -h), ink, w);
                list.AddLine(c + new Vector2(-h * 0.6f, h), c + new Vector2(h * 0.6f, h), ink, w);
                return true;
            // ADR-0245 item 7 (phase P12, TASK-0558): a square with a line from its centre to a corner, the size of a body.
            case SetSizeLabel:
                list.AddRect(c - new Vector2(h * 0.8f, h * 0.8f), c + new Vector2(h * 0.8f, h * 0.8f), ink, 0f, ImDrawFlags.None, w);
                list.AddLine(c, c + new Vector2(h, -h), ink, w);
                return true;
            // ADR-0246 item 8 (phase P25, TASK-0559): a bin with a lid for "Remove".
            case RemoveBodyLabel:
                list.AddLine(c + new Vector2(-h, -h * 0.6f), c + new Vector2(h, -h * 0.6f), ink, w);
                list.AddLine(c + new Vector2(-h * 0.3f, -h), c + new Vector2(h * 0.3f, -h), ink, w);
                list.AddQuad(c + new Vector2(-h * 0.7f, -h * 0.6f), c + new Vector2(h * 0.7f, -h * 0.6f), c + new Vector2(h * 0.55f, h), c + new Vector2(-h * 0.55f, h), ink, w);
                return true;
            case HideLabel:
            case ShowLabel:
            // ADR-0178 item 1 (phase R20e, TASK-0424): the open eye of "Show" for "Show hidden" of the ring of the part.
            case ShowHiddenLabel:
                list.PathArcTo(c + new Vector2(0f, h * 1.1f), h * 1.5f, -MathF.PI * 0.8f, -MathF.PI * 0.2f);
                list.PathArcTo(c - new Vector2(0f, h * 1.1f), h * 1.5f, MathF.PI * 0.2f, MathF.PI * 0.8f);
                list.PathStroke(ink, ImDrawFlags.Closed, w);
                list.AddCircle(c, h * 0.35f, ink, 12, w);
                if (label == HideLabel)
                    list.AddLine(c + new Vector2(-h, h), c + new Vector2(h, -h), ink, w);
                return true;
            // ADR-0119 item 1 (phase R18e, TASK-0346): a pencil for "Edit sketch" and a letter T for "Rename", as the render.
            case EditSketchLabel:
                list.AddQuad(c + new Vector2(-h, h * 0.55f), c + new Vector2(h * 0.55f, -h), c + new Vector2(h, -h * 0.55f), c + new Vector2(-h * 0.55f, h), ink, w);
                list.AddLine(c + new Vector2(-h, h * 0.55f), c + new Vector2(-h, h), ink, w);
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(-h * 0.55f, h), ink, w);
                return true;
            case RenameLabel:
                list.AddLine(c + new Vector2(-h * 0.8f, -h), c + new Vector2(h * 0.8f, -h), ink, w);
                list.AddLine(c + new Vector2(0f, -h), c + new Vector2(0f, h), ink, w);
                list.AddLine(c + new Vector2(-h * 0.35f, h), c + new Vector2(h * 0.35f, h), ink, w);
                return true;
            // ADR-0120 item 2 (phase R18f, TASK-0347): a point with a line to it for "Next point", and a plate with an arrow up
            // for "Extrude".
            case NextPointLabel:
                list.AddLine(c + new Vector2(-h, h * 0.6f), c + new Vector2(h * 0.4f, -h * 0.4f), ink, w);
                list.AddCircleFilled(c + new Vector2(h * 0.55f, -h * 0.55f), 3f, ink, 12);
                return true;
            case ExtrudeLabel:
                list.AddLine(c + new Vector2(-h, h * 0.7f), c + new Vector2(h, h * 0.7f), ink, w);
                list.AddLine(c + new Vector2(0f, h * 0.5f), c + new Vector2(0f, -h), ink, w);
                list.AddLine(c + new Vector2(0f, -h), c + new Vector2(-h * 0.45f, -h * 0.5f), ink, w);
                list.AddLine(c + new Vector2(0f, -h), c + new Vector2(h * 0.45f, -h * 0.5f), ink, w);
                return true;
            // ADR-0122 item 1 (phase R20b, TASK-0348): a dimension line with an arrow head at each end, between two extension
            // lines, for "Dimensions".
            case DimensionsLabel:
                list.AddLine(c + new Vector2(-h, -h), c + new Vector2(-h, h), ink, w);
                list.AddLine(c + new Vector2(h, -h), c + new Vector2(h, h), ink, w);
                list.AddLine(c + new Vector2(-h, 0f), c + new Vector2(h, 0f), ink, w);
                foreach (var d in new[] { -1f, 1f })
                {
                    list.AddLine(c + new Vector2(d * h, 0f), c + new Vector2(d * h * 0.55f, -h * 0.4f), ink, w);
                    list.AddLine(c + new Vector2(d * h, 0f), c + new Vector2(d * h * 0.55f, h * 0.4f), ink, w);
                }

                return true;
            case SketchOnFaceButtonLabel:
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(h * 0.6f, -h * 0.6f), ink, w + 1f);
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(-h * 0.4f, h), ink, w);
                return true;
            case LineToolLabel:
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(h, -h), ink, w);
                return true;
            case SelectToolLabel:
                list.AddTriangle(c + new Vector2(-h * 0.6f, -h), c + new Vector2(-h * 0.6f, h * 0.7f), c + new Vector2(h * 0.6f, h * 0.2f), ink, w);
                return true;
            case CircleToolLabel:
                list.AddCircle(c, h, ink, 24, w);
                return true;
            case ArcToolLabel:
                list.PathArcTo(c + new Vector2(0f, h * 0.6f), h, -MathF.PI * 0.85f, -MathF.PI * 0.15f);
                list.PathStroke(ink, ImDrawFlags.None, w);
                return true;
            case ConstrainLabel:
                list.AddLine(c + new Vector2(-h, -h * 0.35f), c + new Vector2(h, -h * 0.35f), ink, w);
                list.AddLine(c + new Vector2(-h, h * 0.35f), c + new Vector2(h, h * 0.35f), ink, w);
                return true;
            case FinishLabel:
                list.AddLine(c + new Vector2(-h, 0f), c + new Vector2(-h * 0.25f, h * 0.7f), ink, w + 0.4f);
                list.AddLine(c + new Vector2(-h * 0.25f, h * 0.7f), c + new Vector2(h, -h * 0.7f), ink, w + 0.4f);
                return true;
            case BackLabel:
                list.AddLine(c + new Vector2(h, 0f), c - new Vector2(h, 0f), ink, w);
                list.AddLine(c - new Vector2(h, 0f), c + new Vector2(-h * 0.3f, -h * 0.6f), ink, w);
                list.AddLine(c - new Vector2(h, 0f), c + new Vector2(-h * 0.3f, h * 0.6f), ink, w);
                return true;
            // ADR-0174 item 1 (phase R31a, TASK-0419): the tools of the part: a plus, a pencil, three rows and a picture.
            case NewLabel:
                list.AddLine(c - new Vector2(h, 0f), c + new Vector2(h, 0f), ink, w);
                list.AddLine(c - new Vector2(0f, h), c + new Vector2(0f, h), ink, w);
                return true;
            case PartSketchLabel:
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(h * 0.6f, -h * 0.6f), ink, w);
                list.AddLine(c + new Vector2(h * 0.6f, -h * 0.6f), c + new Vector2(h, -h * 0.2f), ink, w);
                list.AddLine(c + new Vector2(-h, h), c + new Vector2(-h * 0.6f, h * 0.2f), ink, w);
                return true;
            case BodiesLabel:
                foreach (var y in new[] { -h * 0.7f, 0f, h * 0.7f })
                    list.AddLine(c + new Vector2(-h, y), c + new Vector2(h, y), ink, w);
                return true;
            case PartImagesLabel:
                list.AddRect(c - new Vector2(h, h * 0.8f), c + new Vector2(h, h * 0.8f), ink, 2f, ImDrawFlags.None, w);
                list.AddLine(c + new Vector2(-h, h * 0.6f), c + new Vector2(-h * 0.2f, -h * 0.1f), ink, w);
                list.AddLine(c + new Vector2(-h * 0.2f, -h * 0.1f), c + new Vector2(h, h * 0.6f), ink, w);
                return true;
            // ADR-0184 item 1: the icons of the section. ADR-0199 item 2 (phase R23, TASK-0497): the icon of "Turn". ADR-0212 item 5
            // (phase R36, TASK-0520): the icons of "Joint" and of its three kinds.
            default:
                return SectionIcon(list, label, c, ink, h, w) || TurnIcon(list, label, c, ink, h, w) || SnapIcon(list, label, c, ink, h, w)
                    || JointIcon(list, label, c, ink, h, w);
        }
    }
}
