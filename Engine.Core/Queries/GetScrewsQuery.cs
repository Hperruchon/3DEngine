using Engine.Contracts;
using Engine.Contracts.Sketch;

namespace Engine.Core.Queries;

// ADR-0255 item 5 (row P19, TASK-0571): the screws of the Document, with the values of the table and the place now.
public sealed record GetScrewsQuery : Query
{
    public override string Name => "GetScrews";
    public override int SchemaVersion => 1;
}

// One screw: its record; Body, the live body of its identity or null; the nominal diameter, the pitch, and the diameter and the
// height of the head from the table; Frame, the place in the frame of the Document (ADR-0255 item 4), and HoleDiameter, the
// diameter of the hole face now. When no place can be computed, Frame and HoleDiameter are null and Fault says why.
public sealed record ScrewEntry(
    Guid Id,
    string Size,
    double Length,
    string Head,
    Guid BodyId,
    DatumReference Hole,
    DatumReference Seat,
    Guid? Body,
    double Diameter,
    double Pitch,
    double HeadDiameter,
    double HeadHeight,
    DatumFrame? Frame,
    double? HoleDiameter,
    string? Fault);

// The result of GetScrews: each screw in the order of the log of its AddScrew.
public sealed record ScrewsInfo(IReadOnlyList<ScrewEntry> Screws);
