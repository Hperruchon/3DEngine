using System.Numerics;
using ImGuiNET;
using Client.Core.Numeric;

namespace Client.App.Ui;

// Phase R15 (TASK-0234): the panel of the bodies, of the selected body and of the document file, a part of
// WindowUi. Until TASK-0234 it was in WindowUi.cs; no line changed in the split.
internal sealed unsafe partial class WindowUi
{
    // The rectangle of the open list of a cut in this frame, or null.
    private Vector4? _cutList;

    // ADR-0093 item 2: the panel takes the height of its content, up to the room above the anchors, and scrolls past it.
    // It has no title bar and no border, and the person does not move or size it. ADR-0174 item 3 (TASK-0419): it has the
    // ground of a window, so its text does not draw over the part; until TASK-0419 it had no ground.
    private const ImGuiWindowFlags PanelFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings;

    // The pad of an entry of "New", for the ring of the part and for the command line (ADR-0098 item 3, TASK-0312; ADR-0174
    // item 2, TASK-0419). Phase K5e
    // (ADR-0089 item 5, TASK-0298): the cone, the sphere and the torus each have a pad; the defaults of the torus keep the
    // tube inside the ring.
    // ADR-0172 item 2 (TASK-0418): internal, so a test opens a pad of three fields.
    internal void OpenNew(string label)
    {
        switch (label)
        {
            case NewBoxLabel:
                OpenPad(new NumericPad(NewBoxLabel, _unit, new("x", "10"), new("y", "10"), new("z", "10")), values => new CreateBoxAction(values[0], values[1], values[2]));
                break;
            case NewCylinderLabel:
                OpenPad(new NumericPad(NewCylinderLabel, _unit, new("radius", "5"), new("height", "10")), values => new CreateCylinderAction(values[0], values[1]));
                break;
            case NewConeLabel:
                OpenPad(new NumericPad(NewConeLabel, _unit, new("radius", "5"), new("height", "10")), values => new CreateConeAction(values[0], values[1]));
                break;
            case NewSphereLabel:
                OpenPad(new NumericPad(NewSphereLabel, _unit, new PadField("radius", "5")), values => new CreateSphereAction(values[0]));
                break;
            case NewTorusLabel:
                OpenPad(new NumericPad(NewTorusLabel, _unit, new("radius", "10"), new("tube radius", "3")), values => new CreateTorusAction(values[0], values[1]));
                break;
        }
    }

    // ADR-0093 item 2: the top of the panel, under the top bar. ADR-0100 item 5 (phase R17a, TASK-0314): on a portrait
    // display, under the path line.
    // ADR-0113 item 3 (phase R19, TASK-0336): and under "AGENT IS WAITING" when it is a line of its own there. Finding V235
    // (TASK-0461): on a landscape display too.
    private float PanelTop => 16f + _inset.Y + _waitingLine;

    // The width of the open images on a display that is wide enough (V142, TASK-0302). Until TASK-0419 the panel had it too.
    private const float PanelWidth = 460f;

    // The width of a button with this label.
    private static float ButtonWidth(string label)
        => ImGui.CalcTextSize(label, true).X + 2f * ImGui.GetStyle().FramePadding.X;

    // The width of a check box with this label: the box, the inner spacing and the text.
    private static float CheckboxWidth(string label)
        => ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X + ImGui.CalcTextSize(label, true).X;

    // ADR-0113 item 2 (phase R19, TASK-0336): the next item stays on the line when it fits, else it starts a new line, so no
    // item of the panel goes past its right edge on a narrow display.
    private static void SameLineIfFits(float width)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < width)
            ImGui.NewLine();
    }
}
