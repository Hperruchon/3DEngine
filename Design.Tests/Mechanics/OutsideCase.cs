using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Design.Tests.Mechanics;

// One case of the outside judge of the motion, in eng/judges/cases/motion/cases.json (row S2.7, ADR-0600). The program eng/mujoco-judge and the tests
// read the same file. A case has a motion from one start (Values, Speeds, Seconds, Rows), or some motions whose efforts the judge gives (Motions).
//
// Values, Speeds  the start, for each joint that moves, in the order of the model file, in rad and m.
// Rows            the count of instants, at equal times. The last one is Seconds.
// Motions         for each motion and each joint: value, speed, acceleration.
// Tolerance       the part of the largest number of the joint that a difference can have.
// FormulaOnly     why the judge cannot say this. Its number then never decides.
internal sealed record OutsideCase(
    string Case, string Model, double[]? Values, double[]? Speeds, double Seconds, int Rows, double[][][]? Motions, double Tolerance, string? FormulaOnly)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web) { WriteIndented = true, NewLine = "\n" };

    public static OutsideCase[] Read(string text) => JsonSerializer.Deserialize<OutsideCase[]>(text, Format)!;

    // The case and its model as one number. A result of another input has another number, so nobody compares with it.
    public string Inputs(string model) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(this, Format) + model.ReplaceLineEndings("\n"))));
}

// What the judge gave, in eng/judges/cases/motion/results.json. Numbers has a row for each instant (the places, then the speeds) or for each motion (the
// efforts), with half of the step of the model file. Changes is how much each column changed at most when the step became half as long.
internal sealed record OutsideResult(string Case, string Inputs, double[][] Numbers, double[] Changes);

internal sealed record OutsideResults(string Program, string Version, string Sha256, string Date, OutsideResult[] Results)
{
    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    public static OutsideResults Read(string text) => JsonSerializer.Deserialize<OutsideResults>(text, Format)!;
}
