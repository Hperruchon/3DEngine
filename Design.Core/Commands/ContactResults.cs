using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Requirements;

namespace Design.Core.Commands;

// ADR-0254 items 2 and 4 (row P13b, TASK-0570): the shared checks and results of the intended contacts.
internal static class ContactResults
{
    public static Task<CommandHandlerResult> Refused(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));

    public static Task<CommandHandlerResult> Invalid(string message) => Refused(DiagnosticCodes.ContactInvalid, message);

    // True when the pair (a, b) is the pair (c, d) in either order.
    public static bool Same(Guid a, Guid b, Guid c, Guid d) => (a == c && b == d) || (a == d && b == c);

    // Item 2: the contact of the two identities, in either order, or null.
    public static IntendedContactRecord? Of(Document document, Guid a, Guid b)
        => document.IntendedContacts.FirstOrDefault(contact => Same(contact.BodyA, contact.BodyB, a, b));

    // Item 4: the pairs of the live bodies of a list whose contact the Document declares, each as the key of the pair check. A contact of a body that no live body continues gives no pair.
    public static HashSet<(Guid, Guid)> Pairs(Document document, IReadOnlyList<Guid> ids)
    {
        var identities = ids.Select(id => GroupResults.Identity(document.Bodies.First(body => body.Handle.Id == id))).ToList();
        var pairs = new HashSet<(Guid, Guid)>();
        for (var i = 0; i < ids.Count; i++)
        {
            for (var j = i + 1; j < ids.Count; j++)
            {
                if (Of(document, identities[i], identities[j]) is not null)
                    pairs.Add(Queries.CheckInterferenceQueryHandler.Key(ids[i], ids[j]));
            }
        }

        return pairs;
    }
}
