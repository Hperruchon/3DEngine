using Engine.Core.Features;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.Desktop;

// ADR-0246 items 8 and 9 (phase P25, TASK-0559): the words of a dependant of a body, for the card of the removal, the rows of the
// structure view and the panel of a preview. The texts are presentation (ADR-0007).
internal static class DependantTexts
{
    // The longest text of a requirement in a line; a longer one ends with "...".
    public const int RequirementLength = 40;

    public const string DimensionText = "Dimension on a sheet";

    // The words of one dependant: its kind and its name. ADR-0247 item 2 (phase R45, TASK-0560): a joint also names the body at its
    // other end, as "Joint fixed with Bas".
    public static string Of(DependantEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind switch
        {
            Dependants.Joint => entry.OtherName is { } other ? $"Joint {entry.Name} with {other}" : $"Joint {entry.Name}",
            Dependants.Group => $"Group {entry.Name}",
            Dependants.Requirement => $"Requirement {Short(entry.Name ?? string.Empty)}",
            Dependants.Datum => entry.Name is { } datum ? $"Datum {datum}" : "Datum on a face",
            Dependants.Sketch => entry.Name is { } sketch ? $"Sketch {sketch}" : "Sketch",
            Dependants.SheetDimension => DimensionText,
            _ => entry.Kind,
        };
    }

    // Item 9: true when a command removes the dependant. A joint that a group made goes with its group (RemoveGroup), and a
    // datum and a sketch have no command that removes them, so they stay.
    public static bool Removable(DependantEntry entry, IReadOnlySet<Guid> groupJoints)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(groupJoints);
        return entry.Kind switch
        {
            Dependants.Joint => !groupJoints.Contains(entry.Id),
            Dependants.Group or Dependants.Requirement or Dependants.SheetDimension => true,
            _ => false,
        };
    }

    // Item 9: the rows of the structure view, in the order of the query.
    public static IReadOnlyList<UnresolvedRow> Rows(IReadOnlyList<DependantEntry> entries, IReadOnlySet<Guid> groupJoints)
        => [.. entries.Select(entry => new UnresolvedRow(entry, Of(entry), Removable(entry, groupJoints)))];

    private static string Short(string text)
        => text.Length <= RequirementLength ? text : text[..(RequirementLength - 3)] + "...";
}
