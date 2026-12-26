using Design.Contracts.Sketch;

namespace Design.Contracts.View;

// ADR-0317 item 1 (row B7.13, TASK-0695): a view with a name. It keeps where the eye is and how the sun shines; no check and no calculation reads it.
// Eye and Target are in millimetres. Up, and LightDirection toward the sun, are directions of any length, never an angle.
// Lens is in millimetres for a film of 24 mm on the short side of the picture. With no lens there is no perspective, and Height is the short side of the
// picture in millimetres. A view has exactly one of the two. LightForce and Shadow, the softness of its edge, go from 0 to 1.
public sealed record SavedViewRecord(
    Guid Id, string Name, DatumPoint Eye, DatumPoint Target, DatumAxis Up, double? Lens, double? Height,
    DatumAxis LightDirection, double LightForce, double Shadow) : IDesignRecord;
