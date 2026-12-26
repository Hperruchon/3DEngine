using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;

namespace Design.Core.Commands;

// ADR-0810 item 1 (row S7.5, TASK-1632): the shared reads and checks of the commands of the floor and of a contact shape.
internal static class FloorResults
{
    // Two names and their sign '+' fit in the key of a data sheet, which has 100 signs at most.
    private const int LongestSurface = 49;

    public static FloorRecord? Of(Document document) => (FloorRecord?)document.FindRecord(typeof(FloorRecord), FloorRecord.Only);

    public static CommandHandlerResult Invalid(string message) => MechanicsResults.Failure(DiagnosticCodes.FloorInvalid, message + " (ADR-0810 item 1)");

    // The reason why a text is not the name of a surface, or null.
    public static string? SurfaceRefusal(string surface)
        => surface.Length is > 0 and <= LongestSurface && surface.All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter is '-' or '.')
            ? null : $"The name of a surface has 1 to {LongestSurface} small letters, digits and the signs '-' and '.', such as steel or painted-steel. '{surface}' is another text.";

    // The square of the length is finite and well above the smallest numbers, so each later calculation can divide by the length.
    public static bool IsDirection(double x, double y, double z) => (x * x) + (y * y) + (z * z) is >= 1e-200 and < double.PositiveInfinity;
}
