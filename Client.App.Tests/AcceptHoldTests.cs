using System.Text.Json;
using Client.Core.Input;
using Client.App;
using Client.Desktop;
using Client.App.Ui;

namespace Client.App.Tests;

// What waits while an accept runs (ADR-0111, ADR-0114), and the way of a proposal from the surface of the desktop to the window (ADR-0092).
[Collection(DearImGui.Collection)]
public sealed class AcceptHoldTests
{
    // ADR-0111 item 3 (TASK-0331): while an accept runs, the host holds each action and each intent that can change the
    // Document; the selection, the camera, the frame and the tools that open a pad stay free. An action that the list does not
    // name is held. Finding V163 of the codebase review of 2026-11-09 (b): until TASK-0331 an Undo ran between two commands of
    // an accept.
    [Fact]
    public void The_Actions_That_Change_The_Document_Wait_For_An_Accept()
    {
        var body = Guid.NewGuid();
        WindowAction[] held =
        [
            new UndoAction(), new RedoAction(), new CreateBoxAction(10, 10, 10), new MoveBodyAction(body, 1, 0, 0),
            new SetDistanceAction(body, 20), new RenameBodyAction(body, "Plate"), new SetVisibleAction(body, false),
            new ShowAllAction(), new OpenProjectAction(), new NewPartAction(), new ImportStlAction(), new FinishSketchAction(),
        ];
        foreach (var action in held)
            Assert.True(AcceptHold.Holds(action), $"{action.GetType().Name} is not held.");
        WindowAction[] free =
        [
            new SelectBodyAction(body), new FrameAction(), new HomeAction(), new HomeViewAction(), new CloseHomeAction(), new EditDistanceAction(body),
            new AcceptProposalAction(body), new RejectProposalAction(body),
        ];
        foreach (var action in free)
            Assert.False(AcceptHold.Holds(action), $"{action.GetType().Name} is held.");

        foreach (var intent in new Intent[] { new UndoIntent(), new RedoIntent(), new HideIntent(1, 1), new ShowAllIntent(), new SketchPointIntent(1, 1), new GizmoEndIntent(1, 1) })
            Assert.True(AcceptHold.Holds(intent), $"{intent.GetType().Name} is not held.");
        foreach (var intent in new Intent[] { new OrbitIntent(1, 1), new PanIntent(1, 1), new ZoomIntent(2), new SelectIntent(1, 1), new GizmoMoveIntent(1, 1) })
            Assert.False(AcceptHold.Holds(intent), $"{intent.GetType().Name} is held.");
    }

    // ADR-0114 item 3 (finding V165 of the codebase review of 2026-11-10, TASK-0339): a tap on the path line and a focus on one
    // body write nothing to the log, so they stay free while an accept runs. Escape, which goes up one level too, was free.
    [Fact]
    public void The_Path_Line_And_The_Focus_Are_Free_During_An_Accept()
    {
        foreach (var action in new WindowAction[] { new SelectBodyAction(Guid.NewGuid()), new FocusAction(), new EndFocusAction() })
            Assert.False(AcceptHold.Holds(action), $"{action.GetType().Name} is held.");
    }

    // ADR-0114 item 4 (finding T181, TASK-0339): the decision of the host. With no accept each action and each intent passes;
    // while the task of an accept is not null, an action or an intent that changes the Document is held and the host shows the
    // text, the end of a drag of the gizmo becomes a cancel, and the camera passes.
    [Fact]
    public void The_Host_Holds_Only_While_An_Accept_Runs()
    {
        var running = new TaskCompletionSource<ProposalOutcome>().Task;
        Assert.False(AcceptHold.Held(new UndoAction(), null));
        Assert.True(AcceptHold.Held(new UndoAction(), running));
        Assert.False(AcceptHold.Held(new FrameAction(), running));

        Intent undo = new UndoIntent(), end = new GizmoEndIntent(1, 1), orbit = new OrbitIntent(1, 1);
        Assert.Equal((undo, false), AcceptHold.Pass(undo, null));
        Assert.Equal(((Intent?)null, true), AcceptHold.Pass(undo, running));
        Assert.Equal((end, false), AcceptHold.Pass(end, null));
        Assert.Equal((new GizmoCancelIntent(), true), AcceptHold.Pass(end, running));
        Assert.Equal((orbit, false), AcceptHold.Pass(orbit, running));
    }

    // ADR-0092 items 2, 6 and 7 (TASK-0326): the desktop host gives the window the queue of its surface. A proposal that an
    // agent posts over HTTP to the desktop reaches the window through HostedSession, an accept there applies its command,
    // and a reject applies nothing. Until the review of TASK-0326 the class did not give the queue, so the real window
    // showed no proposal although each test of the window passed.
    [Fact]
    public async Task A_Proposal_Posted_To_The_Desktop_Reaches_The_Window_And_Its_Accept_Applies()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-proposal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "plate.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
            ];
            var (surface, code, message) = DesktopHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            using var session = surface.Session;
            using (surface)
            {
                using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
                const string box = "{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":75,\"sizeY\":40,\"sizeZ\":10}}";
                async Task Post(string summary)
                {
                    using var body = new StringContent($"{{\"summary\":\"{summary}\",\"commands\":[{box}]}}", System.Text.Encoding.UTF8, "application/json");
                    Assert.Equal(System.Net.HttpStatusCode.Created, (await client.PostAsync("/proposals", body)).StatusCode);
                }

                await Post("A plate");
                await Post("A second plate");

                IProposalDesk desk = new HostedSession(surface.Host);
                var waiting = desk.Waiting();
                Assert.Equal(["A plate", "A second plate"], waiting.Select(card => card.Summary));
                Assert.StartsWith("CreateBox", Assert.Single(waiting[0].Commands));

                // ADR-0188 item 6 (TASK-0463): the person saw the preview of the proposal, so the accept compares with it.
                var accepted = await desk.Accept(waiting[0].Id, (await surface.Host.Proposals.Preview(waiting[0].Id))!.DocumentVersion);
                Assert.Equal(("accepted", 1, 1), (accepted.State, accepted.Applied, accepted.Count));
                // ADR-0217 item 1 (phase P26, TASK-0526): the reason and the text of the window reach the answer of the proposal.
                var rejected = desk.Reject(waiting[1].Id, "wrong-value", "keep 70");
                Assert.Equal(("rejected", 0), (rejected.State, rejected.Applied));
                using (var read = JsonDocument.Parse(await client.GetStringAsync($"/proposals/{waiting[1].Id}")))
                {
                    var answer = read.RootElement.GetProperty("answer");
                    Assert.Equal(("wrong-value", "keep 70"), (answer.GetProperty("reason").GetString(), answer.GetProperty("text").GetString()));
                }

                Assert.Empty(desk.Waiting());
                Assert.Equal(1, await surface.Host.Session.Read((document, _) => document.Bodies.Count));
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
