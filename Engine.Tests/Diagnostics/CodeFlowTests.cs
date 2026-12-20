namespace Engine.Tests.Diagnostics;

// The walk of CodeFlow on small sources: the forms of finding T143 and the forms that a code may take.
public class CodeFlowTests
{
    private const string Source = """
        namespace Sample;
        public sealed record Detail(string Code, string Message);
        public enum Sev { E }
        public static class Codes { public const string Good = "E-GOOD-ONE"; }
        public sealed class Failure(string code) { public string FailedCode { get; } = code; }
        public static class Use
        {
            private static Detail Fail(string code) => new Detail(code, "m");
            public static object Run(int n) => Fail(VALUE);
        }
        """;

    [Theory]
    [InlineData("Codes.Good")]
    [InlineData("n > 0 ? Codes.Good : null")]
    [InlineData("n switch { 0 => Codes.Good, _ => (\"E-GOOD-ONE\") }")]
    [InlineData("new Failure(Codes.Good).FailedCode")]
    [InlineData("new Detail(Codes.Good, \"m\")?.Code ?? Codes.Good")]
    public void A_Registered_Code_Or_A_Value_That_Comes_From_One_Passes(string value)
        => Assert.Empty(Findings(value));

    [Theory]
    [InlineData("Sev.E + \"-GOOD-ONE\"")]
    [InlineData("(char)69 + \"-GOOD-ONE\"")]
    [InlineData("$\"{(char)69}-GOOD-ONE\"")]
    [InlineData("n switch { 0 => Codes.Good, _ => \"E-NOT-REGISTERED\" }")]
    [InlineData("n > 0 ? Codes.Good : \"E-GOOD-ONE\".Substring(0)")]
    [InlineData("\"e-good-one\".ToUpperInvariant()")]
    [InlineData("string.Concat(\"E\", \"-GOOD-ONE\")")]
    [InlineData("new Failure(\"E\" + n).FailedCode")]
    public void A_Code_That_The_Program_Builds_Is_Named(string value)
        => Assert.Single(Findings(value));

    private static IReadOnlyList<CodeFlow.Finding> Findings(string value)
    {
        var models = Engine.Tests.Governance.ConstantStrings.Models([("Sample/Use.cs", Source.Replace("VALUE", value, StringComparison.Ordinal))]);
        Assert.DoesNotContain(models.SelectMany(model => model.GetDiagnostics()), d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
        return CodeFlow.Check(models, code => code == "E-GOOD-ONE").Findings;
    }
}
