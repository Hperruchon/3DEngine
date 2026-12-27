using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Core;
using Design.Core.Hosting;

namespace Client.App.Tests;

// Row P0.278 (TASK-1204): the messages, the reasons and the steps have a sentence in each language, and the French is complete.
public sealed class ReasonTextsTests
{
    // The codes of the HTTP surface and of a query that does not exist: a program reads them, and the window never shows one.
    private static readonly string[] ForPrograms = ["E-API-", "W-API-", "E-QRY-"];

    private static List<string> WithNoSentence(IEnumerable<string> codes)
        => [.. codes.Where(code => !ForPrograms.Any(start => code.StartsWith(start, StringComparison.Ordinal)) && ReasonTexts.Key(code) is null)];

    [Fact]
    public void Each_Code_That_The_Window_Can_Show_Has_A_Sentence()
    {
        var codes = typeof(DiagnosticCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()!).ToList();
        Assert.True(codes.Count > 100, $"The test found {codes.Count} codes only.");
        var absent = WithNoSentence(codes);

        Assert.True(absent.Count == 0, "Give each code a sentence in Client.App/Texts/ReasonTexts.cs and in each language file: " + string.Join(", ", absent));
        Assert.Equal(["E-PLANTED"], WithNoSentence(["E-PLANTED", "E-API-PLANTED", DiagnosticCodes.JointLoop]));
    }

    [Fact]
    public void Each_Step_Has_A_Text()
    {
        // An undo and a redo are no steps of the list, and a NoOp changes nothing.
        static List<string> Absent(IEnumerable<string> names) => [.. names.Where(name => name is not ("Undo" or "Redo" or "NoOp") && StepTexts.Key(name) is null)];
        var names = HandlerCatalog.CommandHandlers().Select(handler => handler.CommandName).ToList();
        Assert.True(names.Count > 50, $"The test found {names.Count} commands only.");
        var absent = Absent(names);

        Assert.True(absent.Count == 0, "Give each command a text in StepTexts.Key and in each language file: " + string.Join(", ", absent));
        Assert.Equal(["Planted"], Absent([.. names, "Planted"]));
    }
}
