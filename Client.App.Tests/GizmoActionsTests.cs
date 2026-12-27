using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Client.Core.Gizmo;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;

namespace Client.App.Tests;

// The drag of the gizmo in the desktop (ADR-0038 item 2, TASK-0113), with no GPU: the end of a
// drag sends one Translate with the offset and selects the new body, the drawing follows the
// offset during the drag, and a cancel or an offset of zero sends nothing. The native backend
// runs Translate.
public class GizmoActionsTests
{
    private const double Width = 800;
    private const double Height = 600;

    private static Camera Front() => new() { Target = (0, 0, 0), Distance = 10, YawDegrees = 0, PitchDegrees = 0 };

    private static double PerPoint => 2 * 10 * Math.Tan(Math.PI / 6) / Height;

    private static async Task<(DesignHost Host, BodyActions Actions, Guid Box)> OneBox()
    {
        var host = new DesignHost(new ManifoldGeometryBackend());
        var actions = new BodyActions(host.Session);
        Assert.Null(actions.CreateBox(1, 1, 1));
        var box = await host.Session.Read((document, _) => document.Bodies.Single().Handle.Id);
        actions.Select(box);
        return (host, actions, box);
    }

    private static int Count(DesignHost host) => host.Session.Read((document, _) => document.Log.Count).GetAwaiter().GetResult();

    // Each intent through GizmoActions, with the pivot (0, 0, 0) and a record of each preview.
    private static List<(Guid Body, Vector3 Offset)> Drag(GizmoActions gizmo, BodyActions actions, params Intent[] intents)
    {
        var previews = new List<(Guid, Vector3)>();
        foreach (var intent in intents)
            Assert.True(gizmo.Apply(intent, Front(), Width, Height, actions.Selection, _ => (0, 0, 0), (body, offset) => previews.Add((body, offset)), actions.Move, out var rejection) && rejection is null);
        return previews;
    }

    [Fact]
    public async Task The_End_Of_A_Drag_Sends_One_Translate_And_Selects_The_New_Body()
    {
        var (host, actions, box) = await OneBox();
        using var _ = host;
        var gizmo = new GizmoActions();

        var previews = Drag(gizmo, actions, new GizmoStartIntent(GizmoHandle.X, 450, 300), new GizmoMoveIntent(460, 300), new GizmoEndIntent(475, 300));

        var translate = await host.Session.Read((document, _) => (TranslateCommand)document.Log[^1].Command);
        Assert.Equal(box, translate.BodyId);
        Assert.Equal(25 * PerPoint, translate.Dx, 9);
        Assert.Equal((0.0, 0.0), (translate.Dy, translate.Dz));
        Assert.NotEqual(box, actions.Selection);
        Assert.Equal(await host.Session.Read((document, _) => document.Bodies.Single().Handle.Id), actions.Selection);

        // The drawing followed the drag, and went back to zero before the command.
        Assert.Equal((float)(10 * PerPoint), previews[0].Offset.X, 5);
        Assert.Equal(Vector3.Zero, previews[^1].Offset);
        Assert.Null(gizmo.Active);
    }
}
