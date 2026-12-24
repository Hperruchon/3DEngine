using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Queries;

namespace Engine.Tests;

// TASK-0034, scope item 1: a command, a query and a read of one session never run at the same time. The codebase review of
// 2026-09-30, section 5, saw thousands of exceptions with no common section.
public class DocumentSessionConcurrencyTests
{
    // It only ends a test that waits for ever.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    // A read holds the section, and each other call waits for it. A call with no wait ends before it gives its task, so no time
    // decides this test.
    [Fact]
    public async Task Each_Call_Waits_While_A_Read_Holds_The_Section()
    {
        var box = new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 };
        var session = new DocumentSession(EngineHosting.CreateDefault(new InProcessMeshBackend()));
        await session.Apply(box);
        using var entered = new ManualResetEventSlim();
        using var end = new ManualResetEventSlim();
        var holder = Task.Run(() => session.Read((document, _) =>
        {
            entered.Set();
            end.Wait(Limit);
            return document.Bodies.Count;
        }));
        Assert.True(entered.Wait(Limit), "The read did not start.");

        var group = Guid.NewGuid();
        var calls = new Dictionary<string, Task>
        {
            ["Apply"] = session.Apply(box with { CommandId = Guid.NewGuid() }),
            ["ApplyGroup"] = session.ApplyGroup([box with { CommandId = Guid.NewGuid(), GroupId = group }], version: null),
            ["RefuseUnknown"] = session.RefuseUnknown("NoSuchCommand", 1, Guid.NewGuid()),
            ["Query"] = session.Query<object>(new GetBoundingBoxQuery { BodyId = box.CommandId }),
            ["Read"] = session.Read((document, _) => document.Bodies.Count),
            ["ReadGeometry"] = session.ReadGeometry((document, _) => document.Bodies.Count),
            // The session has no document file, so this save ends with an error and writes nothing.
            ["SaveAs"] = session.SaveAs("none.3de"),
        };
        var early = calls.Where(call => call.Value.IsCompleted).Select(call => call.Key).ToList();
        end.Set();
        await Task.WhenAll(calls.Values).WaitAsync(Limit);

        Assert.True(early.Count == 0, $"These calls did not wait for the read: {string.Join(", ", early)}.");
        Assert.Equal(1, await holder);
        Assert.Equal(3, await session.Read((document, _) => document.Bodies.Count));
    }
}
