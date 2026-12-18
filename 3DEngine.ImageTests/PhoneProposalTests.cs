using System.Text.Json;
using Engine.Contracts;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Proposing;
using Engine.Geometry.Manifold;
using ThreeDEngine.Desktop;

namespace ThreeDEngine.ImageTests;

// ADR-0251 (phase P29, TASK-0567): the queue of the proposals is in the session layer, so the host with no surface, which the
// phone runs (LocalSessionHost), keeps a queue and gives the window the desk of the proposals. The test adds a proposal in the
// process, with no HTTP, as a later source of the phone will, and reads it as the window reads it.
public sealed class PhoneProposalTests
{
    private static async Task<Guid> Box(DocumentSession session)
    {
        var result = await session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        Assert.Equal(CommandStatus.Applied, result.Status);
        return (Guid)result.Outputs.Values["bodyId"]!;
    }

    // One RenameBody as an agent would post it: the text of the envelope and the command.
    private static (ProposedCommand Text, Command Command) Rename(Guid body, string name)
    {
        var id = Guid.NewGuid();
        var parameters = new Dictionary<string, JsonElement>
        {
            ["bodyId"] = JsonSerializer.SerializeToElement(body),
            ["newName"] = JsonSerializer.SerializeToElement(name),
        };
        return (new ProposedCommand("RenameBody", 1, parameters, id, null), new RenameBodyCommand { CommandId = id, BodyId = body, NewName = name });
    }

    // Items 2 and 3: the window finds the desk on the host as it does on the desktop (NativeThreeDEngine casts the host); the card,
    // the preview on a fork and the accept come from the queue of the session, and the accept renames the body in the Document.
    [Fact]
    public async Task The_Host_Of_The_Phone_Shows_A_Proposal_With_No_Http()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend(), forks: () => new ManifoldGeometryBackend());
        var body = await Box(host.Session);
        var desk = Assert.IsAssignableFrom<IProposalDesk>((ISessionHost)host);
        Assert.Empty(desk.Waiting());

        var command = Rename(body, "Lid");
        var added = await host.Session.Read((document, _) => host.Proposals.Add("Name the box", [command], document))
            ?? throw new InvalidOperationException("The queue refused the proposal.");

        var card = Assert.Single(desk.Waiting());
        Assert.Equal((added.Id, "Name the box"), (card.Id, card.Summary));
        Assert.Equal([$"RenameBody {body.ToString()[..8]} Lid"], card.Commands);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        Assert.Equal(PreviewStates.Ready, (await host.Proposals.Preview(added.Id, limit.Token))?.State);
        var preview = desk.Preview(added.Id) ?? throw new InvalidOperationException("No preview.");
        Assert.True(preview.Current);

        var outcome = await desk.Accept(added.Id, preview.Version);
        Assert.Equal((ProposalStates.Accepted, 1, 1), (outcome.State, outcome.Applied, outcome.Count));
        Assert.Equal("Lid", await host.Session.Read((document, _) => document.Bodies.Single(record => record.Handle.Id == body).Name));
        Assert.Empty(desk.Waiting());
        Assert.Null(desk.Working());
        Assert.False(desk.AgentDirect);
    }

    // Item 2: a reject on the phone closes the proposal with the answer of the person, and no command applies.
    [Fact]
    public async Task A_Reject_On_The_Phone_Applies_Nothing()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var body = await Box(host.Session);
        IProposalDesk desk = host;
        var added = await host.Session.Read((document, _) => host.Proposals.Add("Name the box", [Rename(body, "Lid")], document))
            ?? throw new InvalidOperationException("The queue refused the proposal.");
        var version = await host.Session.Read((document, _) => document.Version);

        Assert.Equal(ProposalStates.Rejected, desk.Reject(added.Id, ProposalReasons.WrongValue, null).State);
        Assert.Equal(ProposalReasons.WrongValue, host.Proposals.Find(added.Id)?.Answer?.Reason);
        Assert.Equal(version, await host.Session.Read((document, _) => document.Version));
        Assert.Empty(desk.Waiting());
    }
}
