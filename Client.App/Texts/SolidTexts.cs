using Design.Mechanics.Solid;

namespace Client.App;

// Row S8.2 (TASK-0814): the sentence that a person reads when the calculation of a whole part gives no number (docs/design/sheets/resistance.md, B4 and B9).
internal static class SolidTexts
{
    public static string Of(SolidFault fault) => WindowTexts.Say(fault switch
    {
        SolidFault.NotHeld => "strength.solid-not-held",
        SolidFault.CanStillMove => "strength.solid-can-move",
        SolidFault.TooThinForTheGrid => "strength.solid-thin-for-grid",
        SolidFault.TooManyFaces => "strength.solid-many-faces",
        SolidFault.TooNearALine => "strength.solid-near-line",
        SolidFault.TooRough => "strength.solid-rough",
        SolidFault.CrossesItself => "strength.solid-crosses",
        SolidFault.OnOnePoint => "strength.solid-one-point",
        SolidFault.NotRound => "strength.solid-axis",
        SolidFault.LiftsOff => "strength.solid-lifts",
        SolidFault.NotEnded => "strength.solid-not-ended",
        SolidFault.BesideASupport => "strength.solid-support-edge",
        SolidFault.NotAccurate => "strength.solid-too-thin",
        SolidFault.GridsDoNotMatch => "strength.solid-grids",
        SolidFault.NotOrderly => "strength.solid-not-steady",
        SolidFault.LetsGoInPart => "strength.solid-lets-go",
        SolidFault.TooLarge => "strength.solid-too-large",
        SolidFault.SharpCorner => "strength.solid-sharp-corner",
        SolidFault.StressNotAccurate => "strength.solid-stress-not-accurate",
        SolidFault.EndsNotKnown => "strength.solid-ends-not-known",
        _ => throw new ArgumentOutOfRangeException(nameof(fault)),
    });
}
