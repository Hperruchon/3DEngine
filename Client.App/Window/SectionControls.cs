using Client.Core.Input;
using Client.Core.Numeric;

namespace Client.App.Ui;

// Row B2.14 (TASK-0682): the section of the parts. « Couper » starts a section on the plane XZ through the middle of the visible bodies, and a
// second touch ends it. While it lasts, « Tourner la coupe », the distance and the other side change it. The section is a state of the client
// (ADR-0007): no control of it sends an action to the host. ADR-0184 gives the rules, and they do not change.
internal sealed class SectionControls(WindowTexts texts)
{
    // The commands of the section, as the tools name them.
    public const string SectionLabel = "Section", SectionPlaneLabel = "Plane", SectionOffsetLabel = "Offset", SectionFlipLabel = "Flip";

    // The window sets it: it opens the numeric pad, whose value changes this state only.
    public Action<NumericPad, Action<double[]>> Open { get; set; } = (_, _) => { };

    // The unit of the document, which the window gives.
    public string Unit { get; set; } = string.Empty;

    // ADR-0184 item 3: the apply of the open pad of the distance, which changes a state of the window only, or null.
    public Action<double[]>? PadApply { get; set; }

    // ADR-0184 item 2: the three origin planes. The direction of each is the side of the eye of the start view (yaw 135 degrees,
    // pitch 30 degrees), so a new section shows its caps: +z for XY, +y for XZ and +x for YZ.
    internal static readonly IReadOnlyList<SectionPlane> OriginSectionPlanes =
    [
        new(Design.Contracts.Sketch.Datums.XY.Name, (0, 0, 0), (0, 0, 1)),
        new(Design.Contracts.Sketch.Datums.XZ.Name, (0, 0, 0), (0, 1, 0)),
        new(Design.Contracts.Sketch.Datums.YZ.Name, (0, 0, 0), (1, 0, 0)),
    ];

    // ADR-0184 item 2: a new section starts on XZ, the plane of the front view.
    internal static SectionPlane DefaultSectionPlane => OriginSectionPlanes[1];

    private SectionState? _section;
    private IReadOnlyList<SectionPlane> _sectionDatums = [];

    // ADR-0184: the section of the window, or null; the host gives its cut to the renderer before each frame.
    internal SectionState? Section => _section;

    // ADR-0184 item 2: the box of the visible bodies, which the host gives before each frame, for the offset of a new section.
    internal ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? SectionBox { get; set; }

    // ADR-0184 item 2: the named datums of the document with no fault, which the host gives while a section lasts. TASK-0449
    // (finding V232 of the third codebase review of 2026-11-21): a section on a datum takes the plane of the same datum, by its
    // identity, so a move, a rename or an undo of the datum moves the section; it keeps its offset and its flip. A datum that is
    // gone gives the plane of a new section, XZ, with the flip.
    internal void ShowSectionDatums(IReadOnlyList<SectionPlane> datums)
    {
        ArgumentNullException.ThrowIfNull(datums);
        _sectionDatums = datums;
        if (_section is not { Plane.Datum: { } datum } shown)
            return;
        var now = datums.FirstOrDefault(plane => plane.Datum == datum);
        if (now is null)
            _section = new SectionState(DefaultSectionPlane, DefaultOffset(DefaultSectionPlane), shown.Flip);
        else if (now != shown.Plane)
            _section = shown with { Plane = now };
    }

    // ADR-0184 item 2: the planes that "Plane" goes through, in order: the origin planes, then each named datum.
    internal IReadOnlyList<SectionPlane> SectionPlanes => [.. OriginSectionPlanes, .. _sectionDatums];

    // ADR-0184 item 1: a tap on "Section" starts a section, and a second tap ends it; for a test, as the tap does.
    internal void StartSection() => _section = new SectionState(DefaultSectionPlane, DefaultOffset(DefaultSectionPlane), false);

    // ADR-0184 item 2: the offset of a new plane. An origin plane goes through the middle of the box of the visible bodies,
    // rounded to a whole unit, so the pad shows a short number; a datum is at its own place, an offset of 0.
    private double DefaultOffset(SectionPlane plane)
    {
        if (!OriginSectionPlanes.Contains(plane) || SectionBox is not { } box)
            return 0;
        var (d, min, max) = (plane.Direction, box.Min, box.Max);
        var middle = (((min.X + max.X) * d.X) + ((min.Y + max.Y) * d.Y) + ((min.Z + max.Z) * d.Z)) / 2;
        return double.IsFinite(middle) ? Math.Round(middle, MidpointRounding.AwayFromZero) : 0;
    }

    // ADR-0184 items 1 to 3: the tool of a segment of the ring of the part that belongs to the section; false for another tool.
    internal bool UseSection(string label)
    {
        switch (label)
        {
            case SectionLabel:
                if (_section is null)
                    StartSection();
                else
                    _section = null;
                return true;
            case SectionPlaneLabel when _section is { } shown:
                var planes = SectionPlanes;
                var next = planes[(planes.ToList().FindIndex(plane => plane == shown.Plane) + 1) % planes.Count];
                _section = new SectionState(next, DefaultOffset(next), shown.Flip);
                return true;
            case SectionOffsetLabel when _section is { } shown:
                OpenSectionPad(shown.Offset);
                return true;
            case SectionFlipLabel when _section is { } shown:
                _section = shown with { Flip = !shown.Flip };
                return true;
            default:
                return false;
        }
    }

    // ADR-0184 item 3: the pad of the distance, in the unit of the document. Its value changes the section and gives no action to the host.
    private void OpenSectionPad(double offset)
    {
        var name = texts.Get("view.section-offset");
        Open(new NumericPad(name, Unit, new PadField(name, SketchText.Number(offset))), values =>
        {
            if (_section is { } shown)
                _section = shown with { Offset = values[0] };
        });
    }

    // ADR-0184 item 6: Escape ends the section, with no selected body and no active sketch.
    public void TakeKeys(IReadOnlyList<InputSample> samples)
    {
        if (samples.Any(sample => sample is KeySample { Down: true, Key: InputKey.Escape }))
            _section = null;
    }

    // ADR-0184 item 6: the section ends with no live body, and on the start page.
    public void Leave() => _section = null;
}
