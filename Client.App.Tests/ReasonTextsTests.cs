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

    // The French text leaves out an identifier, an English word of the design or a number of bytes. The start gives one more value.
    private static readonly string[] OtherValues =
        ["body.above-zero", "body.no-remove", "body.remove-nothing", "body.resize-nothing", "file.asset-over-limit", "file.asset-too-large", "image.too-large", "sheet.no-sheet", "sheet.view-gone", "start.file"];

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

    [Fact]
    public void The_French_Texts_Use_The_Values_And_The_Spaces_Of_French()
    {
        static Dictionary<string, string> File(string language)
            => JsonSerializer.Deserialize<Dictionary<string, string>>(typeof(WindowTexts).Assembly.GetManifestResourceStream($"Client.App.Texts.{language}.json")!)!;
        static HashSet<string> Places(string text) => [.. Regex.Matches(text, @"\{\d+\}").Select(match => match.Value)];
        var (french, english) = (File("fr"), File("en"));

        Assert.All(french, text =>
        {
            // The French sentence of a code can leave the English message out.
            if (!text.Key.StartsWith("reason.", StringComparison.Ordinal) && !OtherValues.Contains(text.Key))
                Assert.True(Places(text.Value).SetEquals(Places(english[text.Key])), $"{text.Key} does not have the values of the English text.");
            Assert.False(Regex.IsMatch(text.Value, @"[^\u00A0][:;?!»]|«[^\u00A0]|'|\.\.\."), $"{text.Key} has a wrong space, a straight apostrophe or three points: {text.Value}");
        });
    }

    // The start of the program gives the reason of a project that does not open: a path that cannot be made, and a file that cannot be read.
    [Fact]
    public void The_Start_Gives_The_Reason_Of_A_File()
    {
        Assert.Contains("cannot be made", ProjectFiles.FailureText("C:/absent/a.3de", "The file a.3de cannot be made: no folder."), StringComparison.Ordinal);
        Assert.Contains("could not be read", ProjectFiles.FailureText(typeof(ReasonTextsTests).Assembly.Location, "The file a.3de cannot be read: a lock."), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_Person_Reads_The_Reason_And_The_Step_In_French()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            var loop = new ErrorDetail(DiagnosticCodes.JointLoop, "The joint closes a loop.");
            Assert.Equal("E-JOINT-LOOP\u00A0: Cette pièce tient déjà l’autre par des liaisons. Ce serait une boucle.", ReasonTexts.Line(loop));
            Assert.Equal("Action refusée. Détail\u00A0: The reason.", ReasonTexts.Of("E-PLANTED", "The reason."));
            Assert.Equal("Percer un trou", StepTexts.StepName("Hole"));
            Assert.Equal("Taille = 12,5 × 40 × 3", StepTexts.BoxSizeText(12.5, 40, 3));

            // A command of the window runs on another thread, and it keeps the language.
            Assert.Equal("Touche l’autre pièce.", await Task.Run(() => SnapArm.MeshArmedMessage));
        }
        finally
        {
            TestLanguage.UseEnglish();
        }

        Assert.Equal("E-JOINT-LOOP: The joint closes a loop.", ReasonTexts.Line(DiagnosticCodes.JointLoop, "The joint closes a loop."));
    }
}
