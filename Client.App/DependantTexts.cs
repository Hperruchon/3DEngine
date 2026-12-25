using Design.Core.Features;
using Client.App.Ui;

namespace Client.App;

// ADR-0246 items 8 and 9 (phase P25, TASK-0559): the words of a dependant of a body, for the card of the removal, the rows of the
// structure view and the panel of a preview. The texts are presentation (ADR-0007).
internal static class DependantTexts
{
    // The longest text of a requirement in a line. A longer one ends with "...".
    public const int RequirementLength = 40;

    // The words of one dependant: its kind and its name. ADR-0247 item 2 (phase R45, TASK-0560): a joint also names the body at its
    // other end, as "Joint fixed with Bas". Row B2.7 (TASK-0672): the words are in the language of the person.
    public static string Of(DependantEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind switch
        {
            Dependants.Joint => entry.OtherName is { } other ? WindowTexts.Say("dependant.joint-with", entry.Name, other) : WindowTexts.Say("dependant.joint", entry.Name),
            Dependants.Group => WindowTexts.Say("dependant.group", entry.Name),
            Dependants.Requirement => WindowTexts.Say("dependant.requirement", Short(entry.Name ?? string.Empty)),
            Dependants.Datum => entry.Name is { } datum ? WindowTexts.Say("dependant.datum", datum) : WindowTexts.Say("dependant.datum-face"),
            Dependants.Sketch => entry.Name is { } sketch ? WindowTexts.Say("dependant.sketch", sketch) : WindowTexts.Say("dependant.sketch-only"),
            Dependants.SheetDimension => WindowTexts.Say("dependant.dimension"),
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

    // Item 9: the rows of the list of the parts, in the order of the query.
    public static IReadOnlyList<UnresolvedRow> Rows(IReadOnlyList<DependantEntry> entries, IReadOnlySet<Guid> groupJoints)
        => [.. entries.Select(entry => new UnresolvedRow(entry, Removable(entry, groupJoints)))];

    private static string Short(string text)
        => text.Length <= RequirementLength ? text : text[..(RequirementLength - 3)] + "...";
}
