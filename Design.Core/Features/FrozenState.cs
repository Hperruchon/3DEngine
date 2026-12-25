using Design.Contracts.Sketch;

namespace Design.Core.Features;

// R-0103 (ADR-0286, TASK-0634): the sketches and the frames of the datums of the Document at the step of a MakeIndependent. The
// owned kernel builds the frozen body from them, so a later move of a sketch point or of a datum does not change the body. The
// bus records them at the commit of the step; a replay and an open commit the same steps in the same order, so they record the
// same state.
internal sealed record FrozenState(IReadOnlyDictionary<Guid, SketchRecord> Sketches, IReadOnlyDictionary<Guid, DatumFrame> Frames);
