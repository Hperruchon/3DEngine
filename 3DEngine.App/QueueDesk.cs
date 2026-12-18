using Engine.Contracts;
using Engine.Core.Proposing;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.Desktop;

// ADR-0251 item 3 (phase P29, TASK-0567): the parts of the desk of the proposals that read the queue of the session layer. The
// desktop host (HostedSession) and the host with no surface (LocalSessionHost, the phone) give the window the same cards, the
// same outcomes and the same previews from the queue. Until P29 these parts were in HostedSession only, because the queue was
// in the surface library, which the phone does not have.
internal static class QueueDesk
{
    // ADR-0110 item 1 (TASK-0334): each card holds the proposed value of each command too, from the parameters that the queue
    // keeps. ADR-0177 item 1 (phase R30f, TASK-0422): and the sheet item of each command, for the sheet page.
    public static IReadOnlyList<ProposalCard> Waiting(Proposals queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return [.. queue.Waiting().Select(proposal => new ProposalCard(proposal.Id, proposal.Summary,
            [.. proposal.Commands.Select(command => ProposalCard.Line(command.Name, command.Parameters))], proposal.Stale, proposal.State == ProposalStates.Applying,
            [.. proposal.Commands.Select(command => ProposedValues.Of(command.Name, command.Parameters))], [.. proposal.Commands.Select(command => command.CommandId)],
            [.. proposal.Commands.Select(command => ProposedSheet.ItemOf(command.Name, command.Parameters, command.CommandId))],
            // ADR-0243 item 2 (phase R39, TASK-0556): the targets that the window draws in amber.
            [.. (proposal.Targets ?? []).Select(target => new ProposalTarget(target.BodyId, target.Face, target.Edge is { } edge ? (edge.First, edge.Second) : null))]))];
    }

    // ADR-0188 item 6 (phase P16, TASK-0463): seen is the version of the preview that the panel showed, or null.
    public static async Task<ProposalOutcome> Accept(Proposals queue, Guid id, long? seen)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return Outcome(await queue.Accept(id, seen).ConfigureAwait(false));
    }

    // ADR-0217 item 1 (phase P26, TASK-0526): the reason and the text of the person go to the answer of the proposal.
    public static ProposalOutcome Reject(Proposals queue, Guid id, string? reason, string? text)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return Outcome(queue.Reject(id, reason, text));
    }

    // ADR-0187 item 3 (phase R25, TASK-0462): the last preview of the proposal with its shapes, from the lock of the queue only, or
    // null. ADR-0188 item 6: with the code of the note of an accept that applied nothing because the result changed.
    public static PreviewCard? Preview(Proposals queue, Guid id)
    {
        ArgumentNullException.ThrowIfNull(queue);
        return queue.Kept(id) is not { Preview: var preview } kept
            ? null
            : new PreviewCard(preview.ProposalId, preview.DocumentVersion, kept.Current, preview.Error?.Code, preview.FailedIndex, preview.FailedCode,
                preview.Bodies, preview.Sketches ?? [], preview.Measures ?? [], preview.Checks ?? [], kept.Shapes, kept.ShapesLeftOut, kept.Held)
            {
                // ADR-0246 item 6 (phase P25, TASK-0559).
                Dependants = preview.Dependants ?? [],
                // ADR-0249 item 4 (phase K31, TASK-0564).
                Limits = preview.Limits ?? [],
            };
    }

    private static ProposalOutcome Outcome(Proposal? proposal)
        => proposal is null ? ProposalOutcome.Gone
            : new(proposal.State, proposal.Results.Count(result => result.Status == CommandStatus.Applied), proposal.Commands.Count, proposal.FailedIndex, proposal.FailedCode, proposal.Held?.Code);
}
