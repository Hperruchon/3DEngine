using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Tests.Mechanics;
using Design.Values;
using MujocoJudge;

// ADR-0600 (row S2.7): MuJoCo judges our motion of linked parts. A person runs it on the PC, from the folder of the repository:
//
//   dotnet run -c Release --project eng/mujoco-judge -- run      writes eng/judges/cases/motion/results.json. The tests compare our code with it.
//   dotnet run -c Release --project eng/mujoco-judge -- ground   writes eng/judges/cases/ground/results.json, with free bodies on the floor (row S7.11).
//   dotnet run -c Release --project eng/mujoco-judge -- times    prints how long our code and MuJoCo take. It writes nothing.
//
// The variable ENGINE_JUDGE_TOOLS names the folder of the judges. Without it, the folder is C:\Outils-de-test. When MuJoCo is absent, or is not the one of
// the pin, the program says "not run" and gives the exit code 3. It never says that something is good: the tests compare.
var folder = Path.GetFullPath(Path.Combine("eng", "judges", "cases", args is ["ground"] ? "ground" : "motion"));
if (args is not ["run" or "ground" or "times"] || !Directory.Exists(folder))
{
    Console.Error.WriteLine("usage, in the folder of the repository: dotnet run -c Release --project eng/mujoco-judge -- run|ground|times");
    return 2;
}

// MuJoCo writes its messages in the working folder.
var work = Directory.CreateTempSubdirectory("mujoco-judge-");
try
{
    var pins = File.ReadAllText(Path.Combine(folder, "..", "..", "judges.json"));
    var mujoco = new Mujoco(pins, Environment.GetEnvironmentVariable("ENGINE_JUDGE_TOOLS") ?? @"C:\Outils-de-test");
    Directory.SetCurrentDirectory(work.FullName);
    if (args[0] == "run")
        Judge(mujoco);
    else if (args[0] == "ground")
        Ground(mujoco);
    else
        Times(mujoco);
    return 0;
}
catch (JudgeException stop)
{
    Console.Error.WriteLine(stop.Message);
    return 3;
}
finally
{
    Directory.SetCurrentDirectory(folder);
    work.Delete(recursive: true);
}

string Model(string name) => File.ReadAllText(Path.Combine(folder, name + ".xml"));

void Judge(Mujoco mujoco)
{
    var results = new List<OutsideResult>();
    foreach (var one in OutsideCase.Read(File.ReadAllText(Path.Combine(folder, "cases.json"))))
    {
        var model = Model(one.Model);
        var (numbers, before) = one.Motions is null ? (Linked(2), Linked(1)) : (Efforts(mujoco, one, model), null);
        results.Add(Result(one.Case, one.Inputs(model), numbers, before));

        double[][] Linked(int parts) => Motion(mujoco, one.Case, WithStep(model, StepOf(model) / parts), one.Seconds, one.Rows, one.Values!, one.Speeds!);
    }
    Write(mujoco, results);
}

// The free bodies on the floor. The second run has half of the step, and a contact that is two times faster: how much it is soft is its largest error.
void Ground(Mujoco mujoco) => Write(mujoco, OutsideGroundCase.Read(File.ReadAllText(Path.Combine(folder, "cases.json"))).Select(one =>
{
    var (place, turn, speed, rate) = (one.Place, one.StartTurn, one.Speeds, one.StartTurn.Inverse() * new Vector3D(one.Speeds[3], one.Speeds[4], one.Speeds[5]));
    double[][] Free(int parts) => [.. Motion(mujoco, one.Case, one.Model(parts), one.Seconds, one.Rows,
        [place.X, place.Y, place.Z, turn.W, turn.X, turn.Y, turn.Z], [speed[0], speed[1], speed[2], rate.X, rate.Y, rate.Z]).Select(state =>
        {
            var now = new UnitQuaternion(state[3], state[4], state[5], state[6]);
            return one.Numbers(new(state[0], state[1], state[2]), now, new(state[7], state[8], state[9]), now * new Vector3D(state[10], state[11], state[12]));
        })];
    return Result(one.Case, one.Inputs(), Free(2), Free(1));
}).ToList());

static OutsideResult Result(string name, string inputs, double[][] numbers, double[][]? before)
{
    Console.WriteLine($"{name}: {string.Join(" ", numbers[^1].Select(number => number.ToString("G7", CultureInfo.InvariantCulture)))}");
    return new(name, inputs, numbers, [.. numbers[0].Select((_, i) => before is null ? 0 : numbers.Zip(before, (now, last) => Math.Abs(now[i] - last[i])).Max())]);
}

void Write(Mujoco mujoco, List<OutsideResult> results)
{
    // One result in one line: a person sees in a difference which case changed.
    var format = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    string Text(object item) => JsonSerializer.Serialize(item, format);
    File.WriteAllText(Path.Combine(folder, "results.json"),
        $"{{\n  \"program\": \"MuJoCo\", \"version\": {Text(mujoco.Version)}, \"sha256\": {Text(mujoco.Sha256)}, \"date\": {Text(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))},\n"
        + $"  \"results\": [\n    {string.Join(",\n    ", results.Select(Text))}\n  ]\n}}\n");
}

// The step of the model file, or a part of it.
static double StepOf(string model) => double.Parse(Regex.Match(model, "timestep=\"([^\"]+)\"").Groups[1].Value, CultureInfo.InvariantCulture);

static string WithStep(string model, double step) => Regex.Replace(model, "timestep=\"[^\"]+\"", FormattableString.Invariant($"timestep=\"{step:R}\""));

static double[][] Motion(Mujoco mujoco, string name, string model, double seconds, int count, double[] places, double[] speeds)
{
    var step = StepOf(model);
    var steps = (int)Math.Round(seconds / count / step);
    if (Math.Abs(steps * step * count - seconds) > 1e-9)
        throw new JudgeException($"{name}: the steps do not end at the instants of the rows.");
    using var run = new Mujoco.Run(mujoco, model, places, speeds);
    var rows = new double[count][];
    for (var row = 0; row < rows.Length; row++)
    {
        for (var i = 0; i < steps; i++)
            run.Step();
        // MuJoCo starts again from 0 when a number is not finite, and it only writes a message.
        rows[row] = Math.Abs(run.Time() - (row + 1) * steps * step) < step / 2 ? run.Read() : throw new JudgeException($"{name}: MuJoCo did not come to the end.");
    }
    return rows;
}

static double[][] Efforts(Mujoco mujoco, OutsideCase one, string model)
{
    var still = new double[one.Motions![0].Length];
    using var run = new Mujoco.Run(mujoco, model, still, still);
    return [.. one.Motions.Select(motion =>
    {
        run.Put([.. motion.Select(joint => joint[0])], [.. motion.Select(joint => joint[1])]);
        return run.Efforts([.. motion.Select(joint => joint[2])]);
    })];
}

// The times of one step of 1 ms, and of the whole answer for 3 s of motion with a motor on each joint.
void Times(Mujoco mujoco)
{
    var cases = OutsideCase.Read(File.ReadAllText(Path.Combine(folder, "cases.json")));
    Console.WriteLine("joints | our step, us | step of MuJoCo, us | our answer for 3 s of motion with motors, s");
    foreach (var name in (string[])["MOT-06 swing", "leg that swings with friction", "eighteen joints"])
    {
        var one = cases.Single(item => item.Case == name);
        var text = WithStep(Model(one.Model), 0.001);
        var ours = OutsideModel.Read(text);
        const int Steps = 500;
        var start = new MotionState(0, ours.ForEachJoint(one.Values!), ours.ForEachJoint(one.Speeds!), []);
        var step = Fastest(() =>
        {
            for (var (i, state) = (0, start); i < Steps; i++)
                state = ours.Motion.Next(state, 0.001, out var fault)?[^1].End ?? throw new JudgeException($"{name}: {fault}");
        }) / Steps;
        using var run = new Mujoco.Run(mujoco, text, one.Values!, one.Speeds!);
        var judge = Fastest(() =>
        {
            run.Put(one.Values!, one.Speeds!);
            for (var i = 0; i < Steps; i++)
                run.Step();
        }) / Steps;

        // Each joint goes 0.02 rad or m to each side and back, in three moves of 1 s, on a motor that is strong enough.
        JointMotor[] motors = [.. ours.Moving.Select((joint, i) => new JointMotor(joint, new(0.01, 0.05), SpeedLine.Of(200, 20),
            JointOrder.Hold(one.Values![i]).GoTo(one.Values[i] + 0.02, 1).GoTo(one.Values[i] - 0.02, 1).GoTo(one.Values[i], 1), ValueState.Typed))];
        var driven = new MotionStep(ours.Linked, ours.Springs, [], motors: motors);
        var answer = Fastest(() =>
        {
            var (follows, fault) = FollowedOrder.Of(driven, OutsideTimes.None, start with { Speeds = new double[start.Values.Length] }, 3, 1e-4);
            if (follows is null)
                throw new JudgeException($"{name}: {fault}");
        }, 3);
        Console.WriteLine(FormattableString.Invariant($"{one.Values!.Length} | {step * 1e6:F1} | {judge * 1e6:F1} | {answer:F3}"));
    }
}

// The fastest of some runs: the other programs of the PC only make a run slower.
static double Fastest(Action run, int times = 30)
{
    var fastest = double.PositiveInfinity;
    for (var i = 0; i < times; i++)
    {
        var watch = Stopwatch.StartNew();
        run();
        fastest = Math.Min(fastest, watch.Elapsed.TotalSeconds);
    }
    return fastest;
}
