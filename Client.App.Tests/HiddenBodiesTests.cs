using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0124 (phase R20b2, TASK-0351): the selection after a hide, and the hidden bodies in the status line. ADR-0124 names this
// file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class HiddenBodiesTests
{
    private static readonly Guid A = Guid.Parse("66000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = Guid.Parse("66000000-0000-0000-0000-00000000000b");
    private static readonly Guid C = Guid.Parse("66000000-0000-0000-0000-00000000000c");

    private static async Task<IReadOnlyList<LiveBody>> Live(DesignHost host)
        => await host.Session.Read((document, _) => document.Bodies.Select(body => new LiveBody(body.Handle.Id, body.Kind, body.Name, body.Visible)).ToArray());

    private static PickHit? NoPick(double x, double y) => null;

    // Item 1: when the selected body hides, the selection goes to the next visible body in the order of the list, else to the
    // nearest visible body before it, else to none; a hide of a body that is not selected keeps the selection.
    [Fact]
    public async Task The_Selection_Goes_To_A_Neighbour_After_A_Hide()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        foreach (var id in new[] { A, B, C })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = id, SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        var actions = new BodyActions(host.Session);

        actions.Select(B);
        actions.Apply(new HideIntent(null, null), NoPick, await Live(host));
        Assert.Equal(C, actions.Selection);

        // C is the last, and B is hidden, so the selection goes back to A.
        actions.SetVisible(C, false, await Live(host));
        Assert.Equal(A, actions.Selection);

        actions.SetVisible(B, true, await Live(host));
        actions.SetVisible(C, true, await Live(host));
        actions.SetVisible(B, false, await Live(host));
        Assert.Equal(A, actions.Selection);

        actions.SetVisible(C, false, await Live(host));
        actions.SetVisible(A, false, await Live(host));
        Assert.Null(actions.Selection);
    }
}
