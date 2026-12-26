using System.Numerics;
using ImGuiNET;
using Client.Core.Numeric;

namespace Client.App.Ui;

// Phase R15 (TASK-0234): the panel of the bodies, of the selected body and of the document file, a part of
// WindowUi. Until TASK-0234 it was in WindowUi.cs; no line changed in the split.
internal sealed unsafe partial class WindowUi
{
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
                Pieces.NumberPad.Open(new NumericPad(NewBoxLabel, _unit, new("x", "10"), new("y", "10"), new("z", "10")), values => new CreateBoxAction(values[0], values[1], values[2]));
                break;
            case NewCylinderLabel:
                Pieces.NumberPad.Open(new NumericPad(NewCylinderLabel, _unit, new("radius", "5"), new("height", "10")), values => new CreateCylinderAction(values[0], values[1]));
                break;
            case NewConeLabel:
                Pieces.NumberPad.Open(new NumericPad(NewConeLabel, _unit, new("radius", "5"), new("height", "10")), values => new CreateConeAction(values[0], values[1]));
                break;
            case NewSphereLabel:
                Pieces.NumberPad.Open(new NumericPad(NewSphereLabel, _unit, new PadField("radius", "5")), values => new CreateSphereAction(values[0]));
                break;
            case NewTorusLabel:
                Pieces.NumberPad.Open(new NumericPad(NewTorusLabel, _unit, new("radius", "10"), new("tube radius", "3")), values => new CreateTorusAction(values[0], values[1]));
                break;
        }
    }

    // ADR-0093 item 2: the top of the panel, under the top bar. ADR-0100 item 5 (phase R17a, TASK-0314): on a portrait
    // display, under the path line.
    // Row B2.13 (TASK-0680): and on a phone, under the line of a folded proposal.
    private float PanelTop => 16f + _inset.Y + Pieces.ProposalPanel.PillRoom;
}
