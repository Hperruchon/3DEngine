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

// ADR-0101 (phase R17b, TASK-0315): a focus on one body is a state of the client. It draws one body, it writes nothing to the
// log, and it ends with one action. ADR-0101 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class BodyFocusTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000");
    private static readonly Vector2 Landscape = new(1440, 900);
    private static readonly LiveBody Plate = new(A, "Box", "Plate", true);

    private static IntentMachine Keys => new();

    private static Intent Escape => Assert.Single(Keys.Step([new KeySample(InputKey.Escape, true, KeyModifiers.None, 0)]));

    // Items 1 and 3: a focus and each exit of it add no entry to the log, and the visibility of each body does not change. The
    // test fails when the focus hides the other bodies with SetBodyVisibility.
    [Fact]
    public async Task A_Focus_And_Its_Exits_Add_No_Entry_To_The_Log()
    {
        using var host = await TwoBoxes();
        var actions = new BodyActions(host.Session);
        var before = Count(host);

        actions.Select(A);
        actions.ToggleFocus();
        Assert.Equal(A, actions.Focus);
        actions.ToggleFocus();
        Assert.Null(actions.Focus);
        actions.ToggleFocus();
        actions.EndFocus();
        actions.ToggleFocus();
        Assert.True(actions.Apply(Escape, Top, []));

        Assert.Null(actions.Focus);
        Assert.Equal(A, actions.Selection);
        Assert.Equal(before, Count(host));
        Assert.All(Live(host), body => Assert.True(body.Visible, $"The body {body.Id} is hidden."));
    }

    // A hit on the top face of the box A, which is 10 units high around its centre.
    private static PickHit? Top(double x, double y) => new PickHit(A, 1) { Point = (0, 0, 5), Normal = (0, 0, 1) };

    private static DatumReference Face(string element) => new(A, element, null);

    private static int Count(DesignHost host) => host.Session.Read((document, _) => document.Log.Count).GetAwaiter().GetResult();

    private static IReadOnlyList<LiveBody> Live(DesignHost host)
        => host.Session.Read((document, _) => document.Bodies.Select(body => new LiveBody(body.Handle.Id, body.Kind, body.Name, body.Visible)).ToList()).GetAwaiter().GetResult();

    // Two boxes, A and B. Apart, B is 30 units along x, so the two bodies show in two places of the picture.
    private static async Task<DesignHost> TwoBoxes(bool apart = false)
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = A, SizeX = 10, SizeY = 10, SizeZ = 10 })).Status);
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { CommandId = B, SizeX = 6, SizeY = 6, SizeZ = 20 })).Status);
        if (apart)
        {
            var moved = await host.Session.Apply(new TranslateCommand { BodyId = B, Dx = 30, Dy = 0, Dz = 0 });
            Assert.Equal(CommandStatus.Applied, moved.Status);
        }

        return host;
    }
}
