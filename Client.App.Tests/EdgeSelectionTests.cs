using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0077 (phase R12b, TASK-0245): a tap near an edge of the selected face selects the edge, with no GPU. ADR-0077 names
// this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class EdgeSelectionTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");

    private static PickHit? Top(double x, double y) => new PickHit(A, 1) { Point = (0, 0, 0.5), Normal = (0, 0, 1) };

    private static async Task<DesignHost> OneBox()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = A, SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        return host;
    }

    private static DatumReference Face(string element) => new(A, element, null);

    // Item 3: with a face selected, a tap that the host finds near an edge selects that edge and keeps the face; Escape goes
    // back from the edge to the face, and then to the body; a tap away from each edge selects the face again, with no edge.
    [Fact]
    public async Task A_Tap_Near_An_Edge_Of_The_Selected_Face_Selects_The_Edge()
    {
        using var host = await OneBox();
        var actions = new BodyActions(host.Session);
        var near = (First: Face("+x"), Second: Face("+z"));
        (DatumReference, DatumReference)? Near(double x, double y) => x > 100 ? near : null;
        actions.Apply(new SelectIntent(0, 0), Top, [], Near);
        Assert.Null(actions.Edge);
        actions.Apply(new SelectIntent(0, 0), Top, [], Near);
        Assert.Equal((Face("+z"), ((DatumReference, DatumReference)?)null), (actions.Face, actions.Edge));

        actions.Apply(new SelectIntent(200, 0), Top, [], Near);
        Assert.Equal((Face("+z"), ((DatumReference, DatumReference)?)near), (actions.Face, actions.Edge));
        var entry = actions.SelectedEdge();
        Assert.NotNull(entry);
        Assert.Equal((Face("+x"), Face("+z"), 1.0), (entry.First, entry.Second, entry.Length));
        Assert.Equal(4, actions.EdgesOfFace().Count);

        var escape = new CancelIntent(ByKey: true);
        Assert.True(actions.Apply(escape, Top, []));
        Assert.Equal((Face("+z"), ((DatumReference, DatumReference)?)null), (actions.Face, actions.Edge));
        actions.Apply(new SelectIntent(200, 0), Top, [], Near);
        actions.Apply(new SelectIntent(0, 0), Top, [], Near);
        Assert.Equal((Face("+z"), ((DatumReference, DatumReference)?)null), (actions.Face, actions.Edge));
        Assert.True(actions.Apply(escape, Top, []));
        Assert.Equal((A, (DatumReference?)null), (actions.Selection, actions.Face));
    }
}
