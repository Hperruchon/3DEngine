using System.Runtime.CompilerServices;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;

namespace Design.Tests.Features;

// ADR-0059 item 2: the projection makes the solid of a body by a recursive walk of its steps.
public sealed class KernelWalkTests
{
    // The stack of a thread of .NET, in bytes. On Linux a thread takes the limit of the system, which is 8 MB as a rule.
    private static readonly long ThreadStack = OperatingSystem.IsLinux() ? 8 * 1024 * 1024 : 1536 * 1024;

    // R-0106 (TASK-1653): DeepWalk gives the walk a new stack after each 32 steps, so 30 steps are on one stack and take a small part of it. The
    // extrude at the start of the history asks for its sketch at the deepest point of the walk, and the test reads the address of a local there.
    // The walk reads the log only, so the test needs no backend and no sketch. LongChainTests holds the long chains.
    [Fact]
    public void The_Steps_On_One_Stack_Take_A_Small_Part_Of_It()
    {
        Command step = new ExtrudeCommand { SketchId = Guid.NewGuid(), Distance = 1 };
        var log = new List<LogEntry> { new(step, new BackendIdentity("None", "1")) };
        for (var i = 0; i < 30; i++)
        {
            step = i % 3 == 1
                ? new RotateCommand { BodyId = step.CommandId, Qw = 1, Qx = 1, Qy = 0, Qz = 0 }
                : new TranslateCommand { BodyId = step.CommandId, Dx = 1, Dy = 0, Dz = 0 };
            log.Add(new(step, log[0].Backend));
        }

        var used = 0L;
        Exception? error = null;
        var walk = new Thread(
            () => error = Record.Exception(() =>
            {
                var top = Address();
                KernelProjection.Solid(new KernelWalk(Guid.NewGuid(), FeatureGraph.Of(log), _ =>
                {
                    used = top - Address();
                    return new DatumResolver.ExtrudeState(null, 1);
                }, _ => null), step.CommandId);
            }),
            16 * 1024 * 1024);
        walk.Start();
        walk.Join();

        Assert.Null(error);
        Assert.True(used > 0 && used < ThreadStack / 8, $"The walk of 30 steps takes {used} bytes of the stack, and a thread has {ThreadStack}. Put the new case of the member Solid of a step in a method of its own.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Address()
    {
        byte local = 0;
        return Unsafe.ByteOffset(ref Unsafe.NullRef<byte>(), ref local);
    }
}
