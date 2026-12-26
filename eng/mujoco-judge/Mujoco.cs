using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text.Json;

namespace MujocoJudge;

// The functions of MuJoCo that the judge calls (docs/design/sheets/faits-a-confirmer.md, section 1.4). It reads no field of a structure of C: their
// places change with the version, and nothing says it.
internal sealed class Mujoco
{
    private const int Instant = 1, Places = 2, Speeds = 4;

    private readonly IntPtr library;

    public string Version { get; }
    public string Sha256 { get; }

    // The pin gives the version and the number of the file. Another one stops the judge.
    public Mujoco(string pins, string tools)
    {
        var pin = JsonDocument.Parse(pins).RootElement.EnumerateArray().Single(judge => judge.GetProperty("name").GetString() == "mujoco");
        var asks = pin.GetProperty("asks");
        var file = Path.Combine(tools, pin.GetProperty("folder").GetString()!, asks.GetProperty("library").GetString()!);
        if (!File.Exists(file))
            throw new JudgeException("not run: MuJoCo is not on this PC. Run node eng/judges/get.js mujoco.");
        if (!Avx.IsSupported)
            throw new JudgeException("not run: the processor has no AVX.");
        Sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
        if (Sha256 != asks.GetProperty("sha256").GetString())
            throw new JudgeException($"not run: the file {file} is not the one of the pin.");
        library = NativeLibrary.Load(file);
        Version = Marshal.PtrToStringUTF8(Call<Text>("mj_versionString")())!;
        if (Version != pin.GetProperty("version").GetString())
            throw new JudgeException($"not run: the library is version {Version}, and the pin says {pin.GetProperty("version").GetString()}.");
    }

    private T Call<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

    private delegate IntPtr Text();
    private delegate IntPtr LoadXml([MarshalAs(UnmanagedType.LPUTF8Str)] string file, IntPtr files, byte[] error, int size);
    private delegate IntPtr MakeData(IntPtr model);
    private delegate void OnData(IntPtr model, IntPtr data);
    private delegate void Delete(IntPtr item);
    private delegate int StateSize(IntPtr model, int parts);
    private delegate void State(IntPtr model, IntPtr data, double[] state, int parts);
    private delegate void FullMatrix(IntPtr model, IntPtr data, double[] matrix);
    private delegate void Bias(IntPtr model, IntPtr data, int withAcceleration, double[] efforts);

    // One model with its data. The text of the model goes through a file, in the working folder of the program.
    public sealed class Run : IDisposable
    {
        private readonly Mujoco mujoco;
        private readonly IntPtr model, data;
        private readonly OnData step, forward;
        private readonly State read, write;
        private readonly int count, joints;

        public Run(Mujoco mujoco, string text, double[] values, double[] speeds)
        {
            this.mujoco = mujoco;
            File.WriteAllText("model.xml", text);
            var error = new byte[1000];
            model = mujoco.Call<LoadXml>("mj_loadXML")("model.xml", IntPtr.Zero, error, error.Length);
            if (model == IntPtr.Zero)
                throw new JudgeException(System.Text.Encoding.UTF8.GetString(error).TrimEnd('\0'));
            data = mujoco.Call<MakeData>("mj_makeData")(model);
            (step, forward, read, write) = (mujoco.Call<OnData>("mj_step"), mujoco.Call<OnData>("mj_forward"), mujoco.Call<State>("mj_getState"), mujoco.Call<State>("mj_setState"));
            (count, joints) = (values.Length, speeds.Length);
            if (mujoco.Call<StateSize>("mj_stateSize")(model, Places) != count || mujoco.Call<StateSize>("mj_stateSize")(model, Speeds) != joints)
                throw new JudgeException("The model does not have one value for each joint of the case.");
            Put(values, speeds);
        }

        public void Put(double[] values, double[] speeds)
        {
            write(model, data, values, Places);
            write(model, data, speeds, Speeds);
        }

        public void Step() => step(model, data);

        public double Time()
        {
            var time = new double[1];
            read(model, data, time, Instant);
            return time[0];
        }

        // The places, then the speeds. A free body has its centre and the four numbers of its turn, then its speed in the world and its turn rate in the body.
        public double[] Read()
        {
            var (places, speeds) = (new double[count], new double[joints]);
            read(model, data, places, Places);
            read(model, data, speeds, Speeds);
            return [.. places, .. speeds];
        }

        // The efforts that give these accelerations: the matrix of the masses times them, and the bias of the weight and of the speeds.
        public double[] Efforts(double[] accelerations)
        {
            forward(model, data);
            var (matrix, bias) = (new double[joints * joints], new double[joints]);
            mujoco.Call<FullMatrix>("mj_fullM")(model, data, matrix);
            mujoco.Call<Bias>("mj_rne")(model, data, 0, bias);
            return [.. bias.Select((effort, i) => effort + accelerations.Select((acceleration, j) => matrix[i * joints + j] * acceleration).Sum())];
        }

        public void Dispose()
        {
            mujoco.Call<Delete>("mj_deleteData")(data);
            mujoco.Call<Delete>("mj_deleteModel")(model);
        }
    }
}

internal sealed class JudgeException(string message) : Exception(message);
