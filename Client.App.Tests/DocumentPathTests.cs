using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Picking;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0100 (phase R17a, TASK-0314): Escape goes up to the document. The path line and the rows of the document left with row B2.7. ADR-0100 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class DocumentPathTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000");

    private static readonly LiveBody Plate = new(A, "Box", "Plate", true);
    // Item 3: Escape goes up one level each time, from the edge to the document, and with nothing selected it gives nothing.
    // The test fails when Escape stops at the body again (ADR-0075 item 2 and ADR-0077 item 3 before this record).
    [Fact]
    public async Task Escape_Goes_Up_From_The_Edge_To_The_Document()
    {
        using var host = await OneBox();
        var actions = new BodyActions(host.Session);
        var edge = (First: Face("+x"), Second: Face("+z"));
        (DatumReference, DatumReference)? Near(double x, double y) => x > 100 ? edge : null;
        actions.Apply(new SelectIntent(0, 0), Top, [], Near);
        actions.Apply(new SelectIntent(0, 0), Top, [], Near);
        actions.Apply(new SelectIntent(200, 0), Top, [], Near);

        var escape = Assert.Single(new IntentMachine().Step([new KeySample(InputKey.Escape, true, KeyModifiers.None, 0)]));
        Assert.True(actions.Apply(escape, Top, []));
        Assert.Equal((A, Face("+z"), ((DatumReference, DatumReference)?)null), (actions.Selection, actions.Face, actions.Edge));
        Assert.True(actions.Apply(escape, Top, []));
        Assert.Equal((A, (DatumReference?)null), (actions.Selection, actions.Face));
        Assert.True(actions.Apply(escape, Top, []));
        Assert.Null(actions.Selection);
        Assert.False(actions.Apply(escape, Top, []));
    }

    private static PickHit? Top(double x, double y) => new PickHit(A, 1) { Point = (0, 0, 0.5), Normal = (0, 0, 1) };

    private static DatumReference Face(string element) => new(A, element, null);

    private static async Task<DesignHost> OneBox()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = A, SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        return host;
    }
}
