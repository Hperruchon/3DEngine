using System.Text.Json;

namespace Client.App.Ui;

// ADR-0092 items 4 and 5 (TASK-0326): one waiting proposal as the window shows it: its identifier, its summary, the text of
// each command, true when the Document changed after the post, and true while its commands apply.
// ADR-0110 item 1 (TASK-0334): Values holds the proposed value of each command, in the order of Commands, or null for a
// command with no value. A card with no Values shows no pending chip.
// ADR-0129 item 3 (finding V177, TASK-0356): CommandIds holds the identifier of each command, in the order of Commands, so
// the text of the step of an accepted value goes to its own command.
// ADR-0177 item 1 (phase R30f, TASK-0422): Sheet holds the sheet item of each command, in the order of Commands, or null for a
// command that the sheet page does not show.
// ADR-0243 item 2 (phase R39, TASK-0556): Targets holds the bodies, faces and edges that the proposal names, which the window draws
// in amber while the card shows; empty for none. A card with targets and no command is a question (item 3).
internal sealed record ProposalCard(Guid Id, string Summary, IReadOnlyList<string> Commands, bool Stale = false, bool Applying = false,
    IReadOnlyList<ProposedValue?>? Values = null, IReadOnlyList<Guid>? CommandIds = null, IReadOnlyList<ProposedSheetItem?>? Sheet = null,
    IReadOnlyList<ProposalTarget>? Targets = null)
{
    // ADR-0243 item 3: a proposal with targets and no command asks the person "Is this the piece?".
    public bool IsQuestion => Commands.Count == 0 && Targets is { Count: > 0 };

    // Item 5: the text of a command: its name and the value of each parameter, in the order of the envelope. An identifier
    // shows its first 8 characters, as a row of a body does; another value shows its JSON text.
    public static string Line(string name, IEnumerable<KeyValuePair<string, JsonElement>> parameters)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(parameters);
        return string.Join(" ", parameters.Select(parameter => Value(parameter.Value)).Prepend(name));
    }

    private static string Value(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
            return value.GetRawText();
        try
        {
            var text = value.GetString() ?? string.Empty;
            return Guid.TryParse(text, out var id) ? id.ToString()[..8] : text;
        }
        catch (InvalidOperationException)
        {
            return value.GetRawText();
        }
    }
}

// ADR-0092 item 6 (TASK-0326): the outcome of an accept or a reject, for the status line: the state of the proposal, the
// count of the applied commands and of the commands, and for a failed proposal the index and the code of the command that
// stopped it. A proposal that is no longer open has no state. ADR-0188 items 3, 6 and 7 (phase P16, TASK-0463): an accepted
// proposal is one step of undo; a failed proposal applied nothing, because one Undo reversed its group; an accept whose result
// changed applied nothing, the proposal is open again, and Held gives the code of its note.
internal sealed record ProposalOutcome(string? State, int Applied, int Count, int? FailedIndex = null, string? FailedCode = null, string? Held = null)
{
    public static readonly ProposalOutcome Gone = new(null, 0, 0);

    // Row B2.13 (TASK-0680): each outcome in the language of the person.
    public string Text => State switch
    {
        "accepted" when Count == 0 => WindowTexts.Say("proposal.answered"),
        "accepted" => Applied == 1 ? WindowTexts.Say("proposal.applied.one") : WindowTexts.Say("proposal.applied.many", Applied),
        "rejected" => WindowTexts.Say("proposal.rejected"),
        "failed" => FailedIndex is { } index
            ? WindowTexts.Say("proposal.failed-at", index + 1, Count, ReasonTexts.Of(FailedCode, FailedCode))
            : WindowTexts.Say("proposal.failed"),
        "open" when Held is not null => WindowTexts.Say("proposal.changed"),
        _ => WindowTexts.Say("proposal.gone"),
    };

    // ADR-0130 item 4 (phase R18i, TASK-0358): the line after an accept names the body that was selected at the accept.
    // R45 run of 2026-12-17 (TASK-0561): a proposal that removes the selected body says that it is removed.
    public string AppliedText(string? body, bool removed = false)
        => Count == 0 || body is null ? Text : WindowTexts.Say(removed ? "proposal.applied.removed" : "proposal.applied.body", body);
}
