using System.Numerics;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Client.Core.Models;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0243 (phase R39, TASK-0556): the window sends the context of the person to its host on each change, draws the targets of the
// shown proposal in amber, and shows a proposal with targets and no command as the question "Is this the piece?". ADR-0243 names
// this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class PersonContextWindowTests
{
    private static readonly DatumReference Top = new(Guid.Parse("74000000-0000-0000-0000-000000000001"), "+z", null);
    private static readonly DatumReference Side = new(Guid.Parse("74000000-0000-0000-0000-000000000001"), "+x", null);

    private static PersonContextCard Context(Guid? body = null, (double X, double Y, double Z)? view = null, string? tool = null, IReadOnlyList<Guid>? hidden = null, DatumReference? face = null)
        => new(body, face, null, null, hidden ?? [], view ?? (0, 0, -1), tool, null);

    // Item 1: the first frame sends; a frame with the same state and view sends nothing; a change of the selection, of a face, of
    // the tool or of the hidden bodies sends with the view of that frame; a new list with the same hidden bodies sends nothing.
    [Fact]
    public void The_Window_Sends_The_Context_On_Each_Change_And_Only_Then()
    {
        var sender = new PersonContextSender();
        var (panel, other) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.NotNull(sender.Next(Context()));
        Assert.Null(sender.Next(Context()));
        Assert.Equal(panel, sender.Next(Context(panel))?.Body);
        Assert.Equal(Top, sender.Next(Context(panel, face: Top))?.Face);
        Assert.Equal(PersonContextSender.SnapTool, sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top))?.Tool);
        Assert.NotNull(sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top, hidden: [other])));
        Assert.Null(sender.Next(Context(panel, tool: PersonContextSender.SnapTool, face: Top, hidden: [other])));
        Assert.Equal(other, sender.Last?.Hidden.Single());
    }

    // A box of 40 by 30 by 10 and its faces.
    private static async Task<(DesignHost Host, Guid Box, FacesInfo Faces)> Box()
    {
        var host = new DesignHost(new Design.Geometry.Manifold.ManifoldGeometryBackend());
        var session = host.Session;
        var result = await session.Apply(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 });
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var box));
        var faces = (await session.Query<FacesInfo>(new GetFacesQuery { BodyId = box })).Result!;
        return (host, box, faces);
    }

    private static readonly TargetLines Lines = new([(new Vector2(100, 100), new Vector2(200, 100))], [(new Vector2(100, 120), new Vector2(200, 120))],
        [[new Vector2(100, 120), new Vector2(200, 120), new Vector2(200, 200), new Vector2(100, 200)]], [(new Vector2(100, 220), new Vector2(200, 220))]);
}
