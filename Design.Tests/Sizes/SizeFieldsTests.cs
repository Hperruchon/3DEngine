using Design.Contracts.Schema;
using Design.Core.Hosting;
using Design.Core.Sizes;

namespace Design.Tests.Sizes;

// SIZE-13 (ADR-0878): a new command that sets a length or a count has a line in SizeFields, or a line here with the reason.
public sealed class SizeFieldsTests
{
    private static readonly Dictionary<string, string> NoFormula = new()
    {
        ["SetCageCrease"] = "The crease of a free form is a number of rounds of the calculation, and not a size of a part.",
        ["SetContactShape"] = "The points of a rough shape for a motion are not sizes of a part.",
        ["SetFastening"] = "The lengths of a fixing are the lengths of the sheets of its pieces, and its holes take a formula by SetHole.",
        ["SetFit"] = "The wanted play between two parts is a wish of a check. It moves no shape.",
        ["SetFloor"] = "The height of the floor is a place for a motion, not a size of a part.",
        ["SetHardware"] = "The length of a bought piece is one of the lengths of its sheet, and its offset is its place.",
        ["SetJointLimits"] = "The limits of a joint are a length or an angle by the joint, and not a size of a part.",
        ["SetJointValue"] = "The place of a joint is not a size of a part.",
        ["SetMotion"] = "The orders and the conditions of a motion are not sizes of a part.",
        ["SetSavedView"] = "The place of a camera is not a size of a part.",
    };

    [Fact]
    public void Each_command_that_sets_a_length_has_a_line_or_a_reason()
    {
        var found = HandlerCatalog.CommandHandlers()
            .Where(handler => handler.CommandName.StartsWith("Set", StringComparison.Ordinal)
                && handler.Parameters.Any(field => field.Value.Unit is UnitKinds.Length or UnitKinds.Count || field.Value.UnitBy is not null))
            .Select(handler => handler.CommandName);
        Assert.Equal(SizeFields.Lines.Select(line => line.Set.CommandName).Concat(NoFormula.Keys).Order(), found.Order());
    }
}
