using System.Diagnostics;
using Design.Contracts;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Tests.Analysis;

// ADR-0605 items 1 to 7 (row B2.2, TASK-1206): the one runner of the long calculations, and a result that is out of date.
public sealed class CalculationRunnerTests : IDisposable
{
    private static readonly Query Question = new LengthCalculation.LengthQuery();

    private readonly string _folder = Directory.CreateTempSubdirectory("runner-").FullName;
    private readonly List<DocumentSession> _sessions = [];

    public void Dispose()
    {
        _sessions.ForEach(session => session.Close());
        Directory.Delete(_folder, recursive: true);
    }

    private DocumentSession New(LengthCalculation calculation)
    {
        var kit = DesignHosting.CreateDefault(new InProcessMeshBackend(), app: "v0.1");
        kit.QueryRegistry.Register(calculation);
        var session = new DocumentSession(kit);
        _sessions.Add(session);
        return session;
    }

    private static async Task<Guid> Box(DocumentSession session, double size = 10)
    {
        var command = new CreateBoxCommand { SizeX = size, SizeY = 10, SizeZ = 10 };
        await Applied(session, command);
        return command.CommandId;
    }

    private static async Task Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name} gave {result.Error}");
    }

    private static async Task<CalculationRun> Started(DocumentSession session)
    {
        var (run, refusal) = await session.Runs.Start(session, Question);
        Assert.Null(refusal);
        return run!;
    }

    private static async Task<CalculationRun> Until(DocumentSession session, Guid id, params RunState[] states)
    {
        var clock = Stopwatch.StartNew();
        while (true)
        {
            var run = await session.Runs.Get(id);
            if (states.Contains(run!.State))
                return run;
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"The run stays {run.State}.");
            await Task.Delay(5);
        }
    }

    // The proof of the row, also after an open of the project.
    [Fact]
    public async Task A_New_Name_Keeps_The_Result_And_A_New_Size_Makes_It_Out_Of_Date()
    {
        var file = Path.Combine(_folder, "box.3de");
        var session = New(new LengthCalculation());
        DocumentFile.Create(session, file);
        var body = await Box(session);
        Assert.Null(await session.Runs.Kept(session, Question));
        var run = await Until(session, (await Started(session)).Id, RunState.Done);
        Assert.Equal((true, 100, false, 1), (run.Saved, run.Percent, run.Stale, run.Version));
        Assert.Equal((Verdict.Good, "v0.1", 1), (run.Result!.Answer.Verdict, run.Result.App, run.Result.Method));

        await Applied(session, new RenameBodyCommand { BodyId = body, NewName = "Lid" });
        await Applied(session, new SetBodyLookCommand { BodyId = body, Colour = "#4f7fe8" });
        Assert.False((await session.Runs.Get(run.Id))!.Stale);
        await Applied(session, new SetBoxSizeCommand { BoxId = body, SizeX = 11, SizeY = 10, SizeZ = 10 });
        Assert.True((await session.Runs.Get(run.Id))!.Stale);
        await Applied(session, new UndoCommand());
        Assert.False((await session.Runs.Get(run.Id))!.Stale);
        session.Close();

        var calculation = new LengthCalculation();
        var next = New(calculation);
        await DocumentFile.Open(next, file);
        Assert.False((await next.Runs.Kept(next, Question))!.Stale);
        await Applied(next, new SetBoxSizeCommand { BoxId = body, SizeX = 11, SizeY = 10, SizeZ = 10 });
        var kept = await next.Runs.Kept(next, Question);
        Assert.Equal((true, 10), (kept!.Stale, kept.Result.Answer.Lines[0].Numbers[0].Value));
        await Applied(next, new UndoCommand());
        calculation.Method = 2;
        Assert.True((await next.Runs.Kept(next, Question))!.Stale);
    }

    // Charter, promises 1 and 4: a result is never in the Document and never in the file of the project.
    [Fact]
    public async Task A_Result_Changes_Neither_The_Document_Nor_The_Project_File()
    {
        var file = Path.Combine(_folder, "box.3de");
        var session = New(new LengthCalculation());
        DocumentFile.Create(session, file);
        await Box(session);
        byte[] Bytes()
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            return bytes;
        }

        var before = Bytes();
        var events = await session.Read((_, log) => log.Count);

        await Until(session, (await Started(session)).Id, RunState.Done);

        Assert.Equal(before, Bytes());
        Assert.Equal((1, events), await session.Read((document, log) => (document.Version, log.Count)));
        Assert.True(File.Exists(Path.Combine(_folder, "box.3de-results", LengthCalculation.KeptAs + ".json")));
    }

    [Fact]
    public async Task A_Save_Takes_The_Results_With_The_Project()
    {
        var session = New(new LengthCalculation());
        await Box(session);
        var run = await Until(session, (await Started(session)).Id, RunState.Done);
        Assert.Equal((false, "The project has no file."), (run.Saved, run.NotSaved));

        var other = New(new LengthCalculation());
        DocumentFile.Create(other, Path.Combine(_folder, "a.3de"));
        await Box(other);
        await Until(other, (await Started(other)).Id, RunState.Done);
        Assert.Null(await other.SaveAs(Path.Combine(_folder, "b.3de"), []));

        Assert.False(Directory.Exists(Path.Combine(_folder, "a.3de-results")));
        Assert.True(File.Exists(Path.Combine(_folder, "b.3de-results", LengthCalculation.KeptAs + ".json")));
        Assert.False((await other.Runs.Kept(other, Question))!.Stale);
    }

    [Fact]
    public async Task Two_Runs_Go_One_After_The_Other()
    {
        var (inside, most) = (0, 0);
        using var go = new SemaphoreSlim(0);
        var calculation = new LengthCalculation
        {
            During = (_, stop) =>
            {
                most = Math.Max(most, Interlocked.Increment(ref inside));
                go.Wait(stop);
                Interlocked.Decrement(ref inside);
            },
        };
        var session = New(calculation);
        await Box(session);
        var first = await Started(session);
        await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 10 });
        var second = await Started(session);
        await Until(session, first.Id, RunState.Running);

        Assert.Equal(RunState.Waiting, (await session.Runs.Get(second.Id))!.State);
        go.Release();
        await Until(session, first.Id, RunState.Done);
        await Until(session, second.Id, RunState.Running);
        go.Release();
        var last = await Until(session, second.Id, RunState.Done);

        // Each run answers for the design of its own start.
        Assert.Equal(1, most);
        Assert.Equal(2, last.Result!.Answer.Lines.Count);
        Assert.Single((await session.Runs.Get(first.Id))!.Result!.Answer.Lines);
        Assert.True((await session.Runs.Get(first.Id))!.Stale);
    }

    [Fact]
    public async Task A_Stop_Ends_A_Run_In_Progress_And_Keeps_The_Last_Result()
    {
        var calculation = new LengthCalculation();
        var session = New(calculation);
        DocumentFile.Create(session, Path.Combine(_folder, "box.3de"));
        await Box(session);
        await Until(session, (await Started(session)).Id, RunState.Done);
        var kept = Path.Combine(_folder, "box.3de-results", LengthCalculation.KeptAs + ".json");
        var old = File.ReadAllBytes(kept);

        var (steps, ended) = (0, new TaskCompletionSource());
        calculation.During = (progress, _) =>
        {
            try
            {
                while (true)
                {
                    Interlocked.Increment(ref steps);
                    progress(40, LengthCalculation.Answer([1]));
                    progress(30);
                    Thread.Sleep(1);
                }
            }
            finally
            {
                ended.TrySetResult();
            }
        };
        var run = await Started(session);
        await Until(session, run.Id, RunState.Running);
        while ((await session.Runs.Get(run.Id))!.Partial is null)
            await Task.Delay(1);
        // The lines of the part are good, and the part proves nothing.
        var running = (await session.Runs.Get(run.Id))!;
        Assert.Equal((40, Verdict.Good, Verdict.NotVerified), (running.Percent, running.Partial!.Lines[0].Verdict, running.Partial.Verdict));
        var waiting = await Started(session);

        // A stop is quick when the calculation begins no more than one step after it. A clock would measure the load of the PC.
        Assert.Equal(RunState.Stopped, session.Runs.Stop(waiting.Id)!.State);
        session.Runs.Stop(run.Id);
        var before = Volatile.Read(ref steps);
        var stopped = await Until(session, run.Id, RunState.Stopped);
        await ended.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.InRange(steps - before, 0, 1);
        Assert.Equal((null, null, null), (stopped.Result, stopped.Partial, stopped.Error));
        Assert.Equal(old, File.ReadAllBytes(kept));
        Assert.Null(session.Runs.Stop(Guid.NewGuid()));
    }

    // A calculation that does not see the stop and gives an answer: the run is stopped, and no file takes the answer.
    [Fact]
    public async Task A_Late_Answer_Of_A_Stopped_Run_Is_Not_Kept()
    {
        using var started = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        var session = New(new LengthCalculation { During = (_, _) => { started.Set(); go.Wait(); } });
        await Box(session);
        var run = await Started(session);
        started.Wait();
        session.Runs.Stop(run.Id);
        go.Set();

        Assert.Null((await Until(session, run.Id, RunState.Stopped, RunState.Done)).Result);
        Assert.Null(session.Results.Read(LengthCalculation.KeptAs));
    }

    [Fact]
    public async Task A_Fault_Of_A_Calculation_Gives_No_Answer_And_The_Next_Run_Starts()
    {
        var calculation = new LengthCalculation { During = (_, _) => throw new InvalidOperationException("planted") };
        var session = New(calculation);
        await Box(session);

        var failed = await Until(session, (await Started(session)).Id, RunState.Failed);
        Assert.Equal("E-RUN-FAILED", failed.Error!.Code);
        Assert.Contains("planted", failed.Error.Message, StringComparison.Ordinal);
        Assert.Null(failed.Result);

        calculation.During = (_, _) => { };
        await Until(session, (await Started(session)).Id, RunState.Done);
    }

    [Fact]
    public async Task A_Start_That_Cannot_Run_Gives_Its_Reason()
    {
        using var go = new ManualResetEventSlim();
        var session = New(new LengthCalculation { During = (_, stop) => go.Wait(stop) });
        Assert.Equal("E-GEOM-BODY-NOT-FOUND", (await session.Runs.Start(session, Question)).Refusal!.Code);
        var (_, refusal) = await session.Runs.Start(session, new Design.Core.Queries.GetBodiesQuery());
        Assert.Equal("E-RUN-QUERY", refusal!.Code);
        Assert.Contains("TestLength", refusal.Message, StringComparison.Ordinal);

        await Box(session);
        var first = await Started(session);
        await Until(session, first.Id, RunState.Running);
        for (var i = 0; i < CalculationRunner.MostWaiting; i++)
            await Started(session);
        Assert.Equal("E-RUN-BUSY", (await session.Runs.Start(session, Question)).Refusal!.Code);

        // The end of the session stops each run.
        session.Close();
        Assert.Equal("E-RUN-FAILED", (await session.Runs.Start(session, Question)).Refusal!.Code);
        await Until(session, first.Id, RunState.Stopped);
    }

    // A callback of a calculation runs at the stop. Its fault does not hold the runner, and it does not stop the end of the session.
    [Fact]
    public async Task A_Fault_In_A_Stop_Does_Not_Keep_The_Session_Open()
    {
        using var started = new ManualResetEventSlim();
        var file = Path.Combine(_folder, "box.3de");
        var session = New(new LengthCalculation
        {
            During = (progress, stop) =>
            {
                using var planted = stop.Register(() => throw new InvalidOperationException("planted"));
                started.Set();
                while (true)
                    progress(1);
            },
        });
        DocumentFile.Create(session, file);
        await Box(session);
        var run = await Started(session);
        started.Wait();

        session.Close();

        await Until(session, run.Id, RunState.Stopped);
        Assert.Equal("The project is closed.", session.Results.Write("a", new CalculationResult("Q", 1, null, "", DateTime.UtcNow, LengthCalculation.Answer([1]))));
        Assert.False(Directory.Exists(file + "-results"));
        using var free = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    [Fact]
    public async Task The_Runner_Keeps_The_Last_Ended_Runs()
    {
        var session = New(new LengthCalculation { Keeps = false });
        await Box(session);
        var first = await Until(session, (await Started(session)).Id, RunState.Done);
        Assert.Null(first.Saved);
        Assert.Null(session.Results.Read(LengthCalculation.KeptAs));

        for (var i = 0; i < CalculationRunner.MostEnded; i++)
            await Until(session, (await Started(session)).Id, RunState.Done);

        Assert.Null(await session.Runs.Get(first.Id));
    }
}
