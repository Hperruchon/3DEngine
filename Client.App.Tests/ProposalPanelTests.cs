using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Preview;
using Design.Core.Proposing;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.13 (TASK-0680; screens.md 2.4): the proposal of the assistant in the window, with the real document, the real queue and the real
// previews. The computer has a mouse and the phone has a finger.
[Collection(DearImGui.Collection)]
public sealed class ProposalPanelTests
{

    private static Guid Block(StartScreen screen, double x = 40, double at = 0)
    {
        var body = screen.Sent(new CreateBoxCommand { SizeX = x, SizeY = 30, SizeZ = 20 }, "bodyId");
        if (at != 0)
            screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = at, Dy = 0, Dz = 0 });
        return body;
    }

    private static SetBoxSizeCommand Wider(Guid body, double x = 60) => new() { BoxId = body, SizeX = x, SizeY = 30, SizeZ = 20 };

    private static double Width(StartScreen screen, Guid body)
    {
        var (min, max) = screen.Box(body);
        return Math.Round(max.X - min.X, 6);
    }

    private static ProposalPanel Panel(StartScreen screen) => screen.Ui.Pieces.ProposalPanel;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Person_Accepts_And_Takes_It_Back(bool phone)
    {
        using var screen = new StartScreen(phone);
        var body = Block(screen);
        screen.Offer("Élargir le bloc à 60 mm", Wider(body));
        Assert.Equal(40, Width(screen, body));

        screen.Press(ProposalPanel.AcceptItem);
        screen.Answered();

        Assert.Equal(60, Width(screen, body));
        Assert.False(Panel(screen).Open);
        Assert.StartsWith("Proposition acceptée", Panel(screen).Shown[ProposalPanel.OutcomeItem], StringComparison.Ordinal);
        screen.Press(ProposalPanel.UndoItem);
        Assert.Equal(40, Width(screen, body));
        Assert.Null(screen.Ui.ItemRectangle(ProposalPanel.UndoItem));
    }
}
