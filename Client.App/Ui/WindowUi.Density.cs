using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0175 (phase R31b, TASK-0420): the density of the rows of the structure view. "Compact" gives rows of 30 pixels with
// the text of a list, for a mouse or a pen; "For touch" gives rows of 44 pixels, the target of a finger of ADR-0027 item 6.
// The device gives the first density, and the net of the views changes it. Only the rows of the structure view change: the
// ring, the anchors, the pad, the filter, "Show all" and each other control keep 44 pixels.
// ADR-0221 item 4 (phase R47, TASK-0531): on a phone a row "For touch" and each other control are 48 units (48 dp), and a
// row "Compact" keeps 30 units.
internal sealed unsafe partial class WindowUi
{
    // ADR-0175 item 1: the two densities.
    internal enum RowDensity
    {
        Compact,
        ForTouch,
    }

    // ADR-0175 item 1: a phone starts "For touch", and each other device starts "Compact". The choice depends on the device
    // and on the net of the views, not on the last input, so the rows do not move under a finger.
    internal static RowDensity DeviceDensity => OperatingSystem.IsAndroid() ? RowDensity.ForTouch : RowDensity.Compact;

    private RowDensity _density = DeviceDensity;

    // ADR-0175 item 2: the density of this frame; a test sets it as a tap on its cell does.
    internal RowDensity Density
    {
        get => _density;
        set => _density = value;
    }
}
