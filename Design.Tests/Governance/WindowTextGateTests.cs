using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Tests.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Xunit;

namespace Design.Tests.Governance;

// The gate of ADR-0800 (row P0.277, TASK-1603): the texts of the window are in the language files, Client.App/Texts/<language>.json.
//
// Drawing calls. The gate binds each source of Client.App with the compiler. It starts at each text that a call of Dear ImGui
// draws, and it goes back through each value that the compiler sends to it: a constant, a variable, an argument to its parameter,
// a return to its method, a part of an interpolation, an item of a list, a field of a tuple or of a record. A text of the source with
// two letters in a row at the end of this walk is a literal text. The part after "##" is an identifier that nobody sees.
// The old places are in window-text-known-places.txt, and this list can only become shorter. A piece of Client.App/Window/ has no
// old place: a literal text that it draws fails, also when an old file holds the text.
//
// A unit such as "mm" is a text too: it comes from the document or from a language file.
//
// The walk does not follow a text that comes from outside Client.App (a message of the design side), a function that the code keeps
// in a variable, the variable of a query, a list that Array.ForEach gives to a function, and a text that a method writes into an
// argument.
//
// Language files. Each key that the code gives to WindowTexts.Get is in each file, and the code uses each key of the files.
// WindowTexts.Say takes a key too, and each value that it puts in the sentence is a drawn text.
// The key is a constant, a choice between constants, or an item of a loop on an array. A dictionary or a filter of keys fails: use a switch.
public class WindowTextGateTests
{
    private const string ListPath = "Design.Tests/Governance/window-text-known-places.txt";
    private const string TextFolder = "Client.App/Texts/";
    private const string NewWindow = "Client.App/Window/";
    private static readonly string[] Projects = ["Client.App", "Client.Desktop", "Client.Android"];

    // The first eight signs of the SHA-256 of each line of the list on the day of the gate. A new line has another value, so it fails.
    // Never add a value. A task that renames a file of the list changes its values here and its lines in the list.
    private const string FirstPlaces = """
        000a1e58 009c0abc 01005ac8 01caef3a 01da75c7 0267a9c3 02b2a5c4 02c719dc 03275237 0386434b 040a7b16 0410fe05 0453773b 048fda07 04e5352e 0589c847
        06044b51 07a7d6a9 08a727ae 08d98d06 094ad679 098b0577 0a3066af 0add68f5 0b17f9b9 0b8961ca 0b8c1618 0bbbfa25 0bcdf115 0c232706 0cbed13d 0cc32fcf
        0d003231 0d05bb0e 0d23e219 0e46d009 0e9b5ed0 0ec31180 0f1697ce 0f7bb20d 0f93d157 10223d13 1036e865 111e3231 116e2149 11cdf97d 11d88bd3 138daabe
        13ce7714 1401b9a3 14b0af5c 151d79c0 155760de 158fe0ab 160833a6 16677216 167e3005 16fca6a1 177cab5b 1787f600 18abce3c 1a374ac2 1a4d7e8d 1b0c8b80
        1b3d116e 1bc328d8 1ca594b2 1ce28e07 1d3e1377 1d5eb625 1d78982f 1d871bae 1defe085 1e0f70b3 1e37aab4 1e675964 1f280716 20c9b15f 20d9faad 20faf3a7
        21065028 2164d1b9 217a6d65 21d53c3b 22056d49 2255ee04 23bbdc75 23efd450 250eba4a 253b7ee3 2618027f 2642cd33 265bb122 2777e760 288fcaf1 28a3a72d
        293600b6 299e6cac 29e349db 2b5a314b 2ba9c7eb 2bcfa55b 2be36c9a 2bfa0a1a 2c96c637 2cd4d956 2d69fb77 2d8fd61e 2e01e563 2e109c4a 2e7265f4 2ee2b9b7
        2efdb0fb 2f6dcf36 2fa83484 2fd70525 2fd8c9af 31c76730 3239dbba 32a5b0d9 330ae9a3 33d5a4c3 3426c8d5 34ab5c4f 34da76fc 34f95aef 364fffff 365581bb
        375345bb 377eedc1 3889caa8 38b24345 38dc6cf6 39630c53 3b0d87ba 3b51c0a6 3b5bbc62 3b7ffd98 3c9549a4 3d27a982 3d59d118 3d87ffe1 3e8a7ed5 3ed157b5
        3f0ecccf 3f349503 3f7f845b 3fe7c072 401fd87c 40a94a0f 4126e009 42068f1a 42c05155 4448898a 44fbd263 4553efe2 46a6a4ac 47b8eda8 48357399 48efab41
        49f3b3bb 4a0a0584 4a82d5c6 4ab0fb41 4ae127ee 4b45b929 4bb60ff3 4c12249a 4c1b99fc 4c8abbcd 4d0eee03 4ddaa4d7 4e472845 4e917e7a 4f55db72 4fa6d63c
        5000c72b 50844ecc 510857d6 52107951 523bcfc0 5265ece8 52e0392e 54964efe 563cc836 56d74a48 5703b3f6 573ae4f1 58173616 5834c9a0 588067db 5897a29d
        58ff6b96 59666fc8 597c31f8 5a134c16 5a5876c4 5a649efb 5ab1f885 5b42d5ab 5b603329 5ba9f580 5bbf639e 5cb726d1 5cdba062 5cdfdbc8 5cfae4ca 5d117ee9
        5d8a03ad 5dd3bc5c 5ebf24dc 5f1b9a56 5f48a905 5f6481ee 5f7c465e 607c142f 60a79a5c 60c0787b 6107c4d4 61591e47 61b4ebfa 61ccdd6e 63070de7 64278132
        64c62913 6530c31a 6587d33c 65faf110 661b8ffc 664cdb51 667c02ed 6807b750 6864be21 6873a0b0 693ad90b 6946f5a5 69af1a9c 6a8b046c 6ac7ad91 6b2aa44e
        6b2b75b0 6b334d2e 6b3c87bc 6bbf8ce6 6bd97ae1 6c19add8 6d26f25a 6df6e859 6e83b9d0 6e931bce 6f8a238d 6fadc2e8 702602f8 7031756b 70cad862 711941e8
        7147c43d 7169de65 7212d84a 7262de92 72ef54a5 7307a3f0 7382066b 73d5ddd2 75560335 75d8afd3 76c35190 7721d46a 7753d895 778b2e14 77c8447a 77fb0915
        785e7f89 7a06a6b7 7a201b05 7a552cc8 7abecbea 7b8c2e2e 7c19a21f 7c7b639e 7d1e68e4 7d29155e 7ddab783 7deb13d1 7e985ed2 7e9f2ff2 7f3b09b2 7f486888
        7f5f3707 8202df11 822b1273 82abc2d0 830498f6 83313f28 849716a1 84b7cacb 84ddf5ca 85427e40 85684b46 85a2b6ad 86083514 863abda1 86f95912 86ffc186
        87933140 890f2760 897a783f 89f46743 8a681f23 8b40202b 8d22511a 8e76fe4b 8f1cb2af 92bd87fe 936edde8 941f5355 945bf1e8 945ec281 9572e445 957765a1
        959235f5 9672d7c6 967f4c25 96e747c9 97c8bd2c 97dbe6eb 98569c5e 98ddb187 98fad119 9907530c 9919bd1b 9919f6a9 99fb4531 9a504431 9a76c80d 9a8478b4
        9a88c5c5 9b7e96dd 9c922758 9d0c7f22 9d0e1ec2 9d2e7545 9dc886a3 9e064e8a 9ecb9210 9fd3e3b1 9fda940d 9fe3a1e5 a0094d16 a021ebd9 a038ae64 a17a9d05
        a22f349a a241c730 a27d0591 a28fc018 a432dab6 a433d2d5 a4edcdad a4f95fc9 a519e0bc a5ba5a91 a7172dc3 a7f869ce a81b3fb1 a8444d11 a846bbb4 a87a12b4
        a94344b7 aa11bd1e aa8f39e2 acee03c7 ad595628 ad9df356 adc3bc5f ade1f956 ae2676c5 ae4a41f3 ae5d7e47 aed1a16f aef24b3a af4d5f4f b0eed9fe b0f2cea1
        b19ff091 b214751f b22f389b b2a72453 b2bc0319 b3719183 b374ffb6 b4f6471c b59c5574 b5cceca8 b7079f59 b7ad581a b7c6765b b859b12a b8bb73d6 b8d8ece1
        b9586dbf b9e71bba b9f1728d ba38970b ba7b9e7b ba9e10c2 bae62392 bb1dd0e9 bb2e5695 bba472ee bbc25136 bd23c2f2 bd413e01 bdff90cc be5a6ecb bee1a6ca
        bf4a3a19 bf55ef0a bf704ed5 c02742e7 c048b52a c1562da3 c193c343 c1e8805a c20dab9e c2ceaf99 c30abd87 c3674277 c3a07bd2 c3e39369 c45ad99b c5517a70
        c60b9132 c79326fe c7ef903f c8931319 c91fe7b6 c9a2fc95 ca6115dd ca6f1635 ca9e447b cb8b51ad cbc2f99f cbfbe5bb cc43b2b9 cc7c0e42 cd1e21db cd28897b
        cd912ec2 cf6a3114 cff0ed78 d036606c d07a98f7 d14d12a2 d17d8a40 d1ab6011 d1ab6ca9 d1df1ce8 d1e347ce d31682d5 d3417eb0 d367c514 d3f502f4 d4635bd2
        d5bd7dca d626ad97 d64939d6 d6dfda68 d6f6cfde d701fff5 d72c11f8 d7793ad8 d7803772 d7bd8689 d8285ed2 d9875426 d9b9e3c3 da0bc6c9 da2d544a dabade0b
        db097f1c db187eb9 db33da2c db4134c1 db8c2a9b dbdf15ce dc17a5c9 dc6fe294 dcc8eb18 dcd5ddf4 dcf75b79 dd1a974d ddffd703 de2ec6d9 def4298e defa82af
        df0a012b df31a951 dfe5cb3b e043de0b e0e934f1 e1161cd7 e179b791 e198d0d9 e2023360 e26499b5 e2775733 e2bd8c9d e36eb7ec e477f9c1 e4f024e7 e5cfe448
        e5d1c206 e683d182 e7073c45 e71fd24a e732c586 e77919f2 e91f901d e923d41e e9dba93f eaa675cf eadfc298 ec780e9d ecd2adfe ed4de58d edff4f0d ee4ba9ab
        ee4bc19a ef1525ac ef39bb2e ef7ddc00 efd8b12c f06d8de0 f0811c58 f200f446 f2b0647b f32224d6 f3c0980e f3f50254 f453becc f455ada9 f47ddc79 f4c2a608
        f4c85b86 f500612d f53b0695 f59f365a f5a70dbb f6417853 f7971557 f804bd6e f80f0064 f85550e9 f8e3bcf9 f94db667 f9b1ac57 f9cbf81e fabd21ca fb6b2adb
        fbf4d107 fbfc8e23 fcbee9f5 fcd6527b fd2f9dce fd669670 fd6acb0c fd772fda fd97d8a7 ff010aee ff5a69f8 ff7aea51 ff7b136d
        """;

    private static readonly Regex Word = new(@"\p{L}\p{L}", RegexOptions.Compiled);
    private static readonly Regex KeyForm = new(@"^[a-z][a-z0-9-]*(\.[a-z][a-z0-9-]*)+$", RegexOptions.Compiled);

    // The calls of Dear ImGui whose string is an identifier or is only measured.
    private static readonly HashSet<string> NotDrawn = new(StringComparer.Ordinal)
        { "PushID", "GetID", "OpenPopup", "BeginPopup", "BeginPopupContextItem", "IsPopupOpen", "BeginChild", "BeginTable", "InvisibleButton", "CalcTextSize",
          "BeginPopupContextWindow", "BeginTabBar", "SetWindowFocus", "SetWindowPos", "SetWindowSize", "SetWindowCollapsed", "SetDragDropPayload" };

    // The calls that draw their complete text, also the part after "##".
    private static readonly HashSet<string> DrawnWhole = new(StringComparer.Ordinal)
        { "AddText", "TextUnformatted", "Text", "TextWrapped", "TextDisabled", "TextColored", "BulletText", "SetTooltip" };

    // The methods of the framework that turn an enumeration into its name.
    private static readonly HashSet<string> Joins = new(StringComparer.Ordinal) { "Format", "Concat", "Join", "Append", "AppendLine", "AppendJoin", "AppendFormat" };

    private sealed record Place(string File, string Text)
    {
        public override string ToString() => $"{File} | \"{Text.Replace("\r", string.Empty).Replace("\n", "\\n")}\"";
    }

    [Fact]
    public void Each_Text_That_The_Window_Draws_Comes_From_The_Language_Files()
    {
        var walk = new Walk(ConstantStrings.Models(Sources(["Client.App"])));
        var (places, drawn) = walk.DrawnTexts();
        Assert.True(drawn > 100, $"The gate found {drawn} texts in the drawing calls only.");

        var problems = PlaceProblems(places, RepositoryFiles.Read(ListPath.Split('/')), FirstPlaces.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.True(problems.Count == 0,
            "ADR-0800: a text that a person reads is in Client.App/Texts/, and the window takes it with WindowTexts.Get.\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void Each_Key_Has_A_Text_In_Each_Language()
    {
        var files = Directory.EnumerateFiles(RepositoryFiles.Path(TextFolder.TrimEnd('/').Split('/')), "*.json")
            .Select(file => (RepositoryFiles.Relative(file), File.ReadAllText(file))).ToList();
        Assert.Contains(files, file => file.Item1 == TextFolder + "fr.json");
        var problems = KeyProblems(new Walk(ConstantStrings.Models(Sources(Projects))).Keys(), files);

        Assert.True(problems.Count == 0, "ADR-0800: a missing text shows a key to a person.\n  " + string.Join("\n  ", problems));
    }

    // Each planted form is the body of a class of a file, and the drawing library is not there, as in the real scan.
    [Theory]
    [InlineData("void F() { ImGui.Button(\"Save\"); }", "Save")]
    [InlineData("void F() { ImGui.Button($\"Save {1}##Hidden\"); }", "Save ")]
    [InlineData("const string Label = \"Sa\" + \"ve\"; void F() { ImGui.Button(Label); }", "Save")]
    [InlineData("static readonly string Label = \"Save\"; void F(dynamic list) { list.AddText(1, 2, Label); }", "Save")]
    [InlineData("string _label = \"\"; void Set() => _label = \"Save\"; void F() { ImGui.Button(_label + \"##x\"); }", "Save")]
    [InlineData("void Row(int a, string label) { ImGui.Button(label); } void F() { Row(1, \"Save\"); }", "Save")]
    [InlineData("static string Of(bool a) => a ? \"Save\" : \"\"; void F() { ImGui.Button(Of(true)); }", "Save")]
    [InlineData("string Label { get { return \"Save\"; } } void F() { ImGui.Button(Label); }", "Save")]
    [InlineData("static string Of(int a) => a switch { 0 => \"Save\", _ => \"\" }; void F() { var text = Of(1); ImGui.Button(text); }", "Save")]
    [InlineData("void F() { foreach (var (label, id) in new[] { (\"Save\", \"Hidden\") }) ImGui.Button(label); }", "Save")]
    [InlineData("void F() { foreach (var label in new[] { \"Save\" }.Select(one => one.Trim())) ImGui.Button(label); }", "Save")]
    [InlineData("void F() { var lines = new List<(string Id, string Text)>(); lines.Add((\"Hidden\", \"Save\")); foreach (var line in lines) ImGui.Button(line.Text); }", "Save")]
    [InlineData("record Line(string Text); static Line Of() => new Line(\"Save\"); void F() { ImGui.Button(Of().Text); }", "Save")]
    [InlineData("void F() { ImGui.Button(string.Format(\"Save {0}\", 1)); }", "Save {0}")]
    [InlineData("enum Saving { Save } void F(Saving how) { ImGui.Button($\"{how}\"); }", "Saving")]
    [InlineData("enum Saving { Save } void F(Saving how) { ImGui.Button(how.ToString()); }", "Saving")]
    [InlineData("interface IPiece { string Title { get; } } class One : IPiece { public string Title => \"Save\"; } void F(IPiece piece) { ImGui.Button(piece.Title); }", "Save")]
    [InlineData("interface IPiece { string Title(); } class One { public string Title() => \"Save\"; } class Two : One, IPiece { } void F(IPiece piece) { ImGui.Button(piece.Title()); }", "Save")]
    [InlineData("abstract class Piece { public abstract string Title { get; } } class One : Piece { public override string Title { get { return \"Save\"; } } } void F(Piece piece) { ImGui.Button(piece.Title); }", "Save")]
    [InlineData("class Piece { public virtual void Row(string label) { } } class One : Piece { public override void Row(string label) => ImGui.Button(label); } void F(Piece piece) { piece.Row(\"Save\"); }", "Save")]
    [InlineData("void Row(object list, string label) => ImGui.Button(label); void F() { Row(ImGui.GetWindowDrawList(), \"Save\"); }", "Save")]
    [InlineData("void Row(ImDrawListPtr list, string label) => ImGui.Button(label); void F() { Row(label: \"Save\", list: ImGui.GetWindowDrawList()); }", "Save")]
    [InlineData("static string Of(int at) => \"Save\"; void F() { ImGui.Button(Of(ImGui.GetFrameCount())); }", "Save")]
    [InlineData("void Row(string label = \"Save\") => ImGui.Button(label); void F() { Row(); }", "Save")]
    [InlineData("void Row(params string[] labels) => ImGui.Button(labels[0]); void F() { Row(\"Save\"); }", "Save")]
    [InlineData("static string Of(int at) => \"Save\"; void F(int[] all) { foreach (var label in all.Select(Of)) ImGui.Button(label); }", "Save")]
    [InlineData("void F(int[] all) { foreach (var label in from one in all select \"Save\") ImGui.Button(label); }", "Save")]
    [InlineData("void F(System.Text.StringBuilder text) { text.Append(1).Append(\"Save\"); ImGui.Button(text.ToString()); }", "Save")]
    [InlineData("void F() { ImGui.TextUnformatted(\"Save\"u8); }", "Save")]
    [InlineData("void F() { ImGui.TextUnformatted(\"##Save\"); }", "##Save")]
    [InlineData("void F() { Action<string> draw = ImGui.TextUnformatted; }", "another name of the library")]
    [InlineData("void F(Dictionary<string, string> all) { ImGui.Button(all.GetValueOrDefault(\"Hidden\", \"Save\")); }", "Save")]
    [InlineData("void F(Dictionary<string, string> all) { ImGui.Button(all.GetValueOrDefault(\"Hidden\")); }", null)]
    [InlineData("void F(string typed) { ImGui.Button(typed.Replace(\"_\", \" \", StringComparison.Ordinal).Split(' ', StringSplitOptions.RemoveEmptyEntries)[0]); }", null)]
    [InlineData("enum Saving { Save } void F(Saving how, Dictionary<Saving, string> names) { ImGui.Button(names.GetValueOrDefault(how, \"-\")); ImGui.Button($\"{(int)how}/3\"); }", null)]
    [InlineData("void F() { ImGui.Button(\"##Hidden\"); ImGui.PushID(\"Hidden\"); ImGui.Button($\"{1:0.0}##Hidden\"); ImGui.Button(\"X\"); }", null)]
    [InlineData("void F() { var id = \"Hidden\"; ImGui.Button(\"##\" + id); }", null)]
    [InlineData("void F() { ImGui.Button(new WindowTexts().Get(\"a.b\")); }", null)]
    [InlineData("void F(string name) { ImGui.Button(WindowTexts.Say(\"a.b\", name)); }", null)]
    [InlineData("void F() { ImGui.Button(WindowTexts.Say(\"a.b\", \"Save\")); }", "Save")]
    [InlineData("static string Other() => WindowTexts.Say(\"a.b\", \"Other\"); void F(Unknown.Entry entry) { ImGui.Button(WindowTexts.Say(\"a.b\", entry.Name)); }", null)]
    [InlineData("void F(Unknown.Entry entry) { ImGui.Button(WindowTexts.Say(\"a.b\", entry.Name, \"Save\")); }", "Save")]
    [InlineData("void F(dynamic session) { var result = session.Apply(new Unknown.AddCommand { Kind = \"Hidden\" }); ImGui.Button(result.Error.Message); }", null)]
    [InlineData("static class StlOpening { public static string FileName(string path) => path; } void F() { ImGui.Button(StlOpening.FileName(\"hidden\")); }", null)]
    [InlineData("static class Other { public static string FileName(string path) => path; } void F() { ImGui.Button(Other.FileName(\"Save\")); }", "Save")]
    public void The_Gate_Finds_A_Literal_Text(string body, string? expected)
    {
        var (places, _) = Planted("Client.App/Ui/Planted.cs", body).DrawnTexts();

        Assert.Equal(expected is null ? [] : [new Place("Client.App/Ui/Planted.cs", expected)], places.Select(place => place.Place));
    }

    [Theory]
    [InlineData("using static Library.ImGui;")]
    [InlineData("using Gui = Library.ImGui;")]
    public void Another_Name_Of_The_Library_Is_An_Offence(string line)
        => Assert.Single(new Walk(ConstantStrings.Models([("Client.App/Ui/Planted.cs", line)])).DrawnTexts().Places);

    // A line of the list permits its place in an old file, and never in Client.App/Window/.
    [Theory]
    [InlineData("Client.App/Ui/Old.cs", "Client.App/Ui/Old.cs | \"Save\"", "Client.App/Ui/Old.cs | \"Save\"", 0)]
    [InlineData("Client.App/Ui/Old.cs", "", "Client.App/Ui/Old.cs | \"Save\"", 1)]                              // a text that is not in the list
    [InlineData("Client.App/Ui/Old.cs", "Client.App/Ui/Old.cs | \"Save\"", "", 1)]                              // a new line
    [InlineData("Client.App/Ui/Old.cs", "Client.App/Ui/Old.cs | \"Save\"\nClient.App/Ui/Old.cs | \"Gone\"", "Client.App/Ui/Old.cs | \"Save\"\nClient.App/Ui/Old.cs | \"Gone\"", 1)]
    [InlineData("Client.App/Window/New.cs", "Client.App/Window/New.cs | \"Save\"", "Client.App/Window/New.cs | \"Save\"", 1)]
    public void The_List_Only_Becomes_Shorter(string file, string list, string first, int problems)
    {
        var (places, _) = Planted(file, "void F() { ImGui.Button(\"Save\"); }").DrawnTexts();

        Assert.Equal(problems, PlaceProblems(places, "# a comment\n" + list + "\n", [.. first.Split('\n').Select(Mark)]).Count);
    }

    [Fact]
    public void A_New_Piece_Does_Not_Draw_The_Literal_Text_Of_An_Old_File()
    {
        const string Line = "Client.App/Ui/Old.cs | \"Save\"";
        var walk = new Walk(ConstantStrings.Models([
            ("Client.App/Ui/Old.cs", "static class Old { public const string Label = \"Save\"; static void F() { ImGui.Button(Label); } }"),
            ("Client.App/Window/New.cs", "static class New { static void F() { ImGui.Button(Old.Label); } }")]));

        Assert.Contains("Client.App/Window/New.cs", Assert.Single(PlaceProblems(walk.DrawnTexts().Places, Line, [Mark(Line)])));
    }

    [Theory]
    [InlineData("Get(\"a.b\")", "{\"a.b\":\"x\"}", "{\"a.b\":\"y\"}", null)]
    [InlineData("Get(texts.GetHashCode() > 0 ? \"a.b\" : \"a.c\")", "{\"a.b\":\"x\",\"a.c\":\"x\"}", "{\"a.b\":\"y\",\"a.c\":\"y\"}", null)]
    [InlineData("Get(texts.GetHashCode() switch { 0 => \"a.b\", _ => throw new Exception(\"No text\") })", "{\"a.b\":\"x\"}", "{\"a.b\":\"y\"}", null)]
    [InlineData("\"\"; void G(WindowTexts texts) { foreach (var key in new[] { \"a.b\", \"a.c\" }) texts.Get(key); } string H() => \"\"", "{\"a.b\":\"x\",\"a.c\":\"x\"}", "{\"a.b\":\"y\",\"a.c\":\"y\"}", null)]
    [InlineData("Get(\"a.b\")", "{\"a.b\":\"x\"}", "{}", "en.json has no text for a.b")]
    [InlineData("Get(\"a.b\")", "{\"a.b\":\"x\"}", "{\"a.b\":\" \"}", "en.json has no text for a.b")]
    [InlineData("Get(\"a.b\")", "{\"a.b\":\"x\",\"a.c\":\"x\"}", "{\"a.b\":\"x\",\"a.c\":\"x\"}", "no code uses a.c")]
    [InlineData("Get(\"a.b\") + Get(\"a.a\")", "{\"a.b\":\"x\",\"a.a\":\"x\"}", "{\"a.a\":\"x\",\"a.b\":\"x\"}", "fr.json: a.a is not in alphabetical order")]
    [InlineData("Get(\"a.b\")", "{\"a.b\":\"x\",\"a.b\":\"x\"}", "{\"a.b\":\"x\"}", "fr.json: a.b is not in alphabetical order")]
    [InlineData("Get(\"a.b\") + WindowTexts.Say(\"a.c\", 1)", "{\"a.b\":\"x\"}", "{\"a.b\":\"y\"}", "en.json has no text for a.c")]
    [InlineData("Get(\"ab\")", "{\"ab\":\"x\"}", "{\"ab\":\"x\"}", "ab is not a key")]
    [InlineData("Get(1.ToString())", "{}", "{}", "gives a key that the gate cannot read")]
    [InlineData("Get(texts.GetHashCode() > 0 ? \"a.b\" : 1.ToString())", "{\"a.b\":\"x\"}", "{\"a.b\":\"x\"}", "gives a key that the gate cannot read")]
    [InlineData("Get(((IPiece)new One()).Key); interface IPiece { string Key { get; } } class One : IPiece { public string Key => \"a.b\"; } string G() => \"\"", "{\"a.b\":\"x\"}", "{\"a.b\":\"y\"}", null)]
    public void The_Gate_Finds_A_Missing_Text(string call, string french, string english, string? expected)
    {
        var problems = KeyProblems(Planted("Client.App/Ui/Planted.cs", $"string F(WindowTexts texts) => {call.Replace("texts.Get(", "Get(").Replace("Get(", "texts.Get(")};").Keys(), [("fr.json", french), ("en.json", english)]);

        if (expected is null)
            Assert.Empty(problems);
        else
            Assert.Contains(problems, problem => problem.Contains(expected, StringComparison.Ordinal));
    }

    private static Walk Planted(string file, string body)
        => new(ConstantStrings.Models([(file, $"class Planted {{ {body} }}"), ("Client.App/Texts/WindowTexts.cs", "class WindowTexts { public string Get(string key) => key; public static string Say(string key, params object?[] values) => key; }")]));

    internal static IEnumerable<(string Path, string Text)> Sources(IEnumerable<string> projects)
        => projects.SelectMany(project => Directory.EnumerateFiles(RepositoryFiles.Path(project), "*.*", SearchOption.AllDirectories))
            .Where(UiLibraryGateTests.IsSource)
            .Select(file => (Path: RepositoryFiles.Relative(file), File: file))
            .Where(file => file.Path.Split('/')[1] is not ("bin" or "obj"))
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .Select(file => (file.Path, File.ReadAllText(file.File)));

    private static string Mark(string line) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(line)))[..8];

    private static List<string> PlaceProblems(IReadOnlyCollection<(Place Place, string Drawn, bool New)> places, string list, string[] first)
    {
        var found = places.Select(place => place.Place.ToString()).ToHashSet(StringComparer.Ordinal);
        var known = list.Replace("\r", string.Empty).Split('\n').Where(line => line.Trim().Length > 0 && !line.StartsWith('#')).ToHashSet(StringComparer.Ordinal);
        var marks = first.ToHashSet(StringComparer.Ordinal);
        return
        [
            .. places.Where(place => place.New).Select(place => $"{place.Drawn}: a piece of {NewWindow} draws the literal text \"{place.Place.Text}\" of {place.Place.File}"),
            .. places.Where(place => !place.New && !known.Contains(place.Place.ToString())).Select(place => $"{place.Drawn} draws a literal text: {place.Place}").Distinct(),
            .. known.Where(line => !marks.Contains(Mark(line))).Select(line => $"{ListPath}: a new line, and the list can only become shorter: {line}"),
            .. known.Where(line => marks.Contains(Mark(line)) && !found.Contains(line)).Select(line => $"{ListPath}: this place is gone, remove its line: {line}"),
        ];
    }

    private static List<string> KeyProblems(IReadOnlyCollection<(string Place, string? Key)> used, IReadOnlyCollection<(string Path, string Text)> files)
    {
        var problems = used.Where(use => use.Key is null).Select(use => $"{use.Place} gives a key that the gate cannot read").ToList();
        var keys = used.Where(use => use.Key is not null).Select(use => use.Key!).ToHashSet(StringComparer.Ordinal);
        problems.AddRange(keys.Where(key => !KeyForm.IsMatch(key)).Select(key => $"{key} is not a key of the form <area>.<name>"));
        foreach (var (path, text) in files)
        {
            using var document = JsonDocument.Parse(text);
            var texts = document.RootElement.EnumerateObject().Select(one => (Key: one.Name, Text: one.Value.GetString())).ToList();
            problems.AddRange(texts.Zip(texts.Skip(1)).Where(pair => string.CompareOrdinal(pair.First.Key, pair.Second.Key) >= 0).Select(pair => $"{path}: {pair.Second.Key} is not in alphabetical order, or it is there two times"));
            var present = texts.Where(one => !string.IsNullOrWhiteSpace(one.Text)).Select(one => one.Key).ToHashSet(StringComparer.Ordinal);
            problems.AddRange(keys.Where(key => !present.Contains(key)).Select(key => $"{path} has no text for {key}"));
            problems.AddRange(texts.Where(one => !keys.Contains(one.Key)).Select(one => $"{path}: no code uses {one.Key}"));
        }

        return problems;
    }

    // The walk of the texts, back from a use to the sources of its value. CodeFlow does the same for the diagnostic codes, and it
    // refuses each value that the program builds. This walk goes through such a value and collects its literal parts.
    private sealed class Walk
    {
        // The values that go to a symbol. Part is the field of the tuple that goes there, or null for the whole value.
        private readonly Dictionary<string, List<(IOperation Value, int? Part)>> _flows = new(StringComparer.Ordinal);

        // The members that give the value of a member: the parameter of a record, an override and an implementation.
        private readonly Dictionary<string, HashSet<string>> _links = new(StringComparer.Ordinal);
        private readonly List<(IOperation Value, string Place, bool New, bool Whole)> _drawn = [];
        private readonly List<(IOperation Value, string Place)> _keys = [];
        private readonly List<string> _aliases = [];

        public Walk(IReadOnlyList<SemanticModel> models)
        {
            foreach (var model in models)
                foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
                    Read(model, node);
        }

        // Each literal text that a drawing call shows, with the place of the call, and the count of the drawn values.
        public (IReadOnlyCollection<(Place Place, string Drawn, bool New)> Places, int Drawn) DrawnTexts()
        {
            var places = new Dictionary<(Place, bool), string>();
            foreach (var alias in _aliases)
                places[(new Place(alias.Split(':')[0], "another name of the library"), false)] = alias;
            foreach (var (value, place, isNew, whole) in _drawn)
            {
                foreach (var (text, file) in Literals(value, whole).Found)
                {
                    var visible = whole ? text : text.Split("##")[0];
                    if (Word.IsMatch(visible))
                        places.TryAdd((new Place(file, visible), isNew || file.StartsWith(NewWindow, StringComparison.Ordinal)), place);
                }
            }

            return ([.. places.OrderBy(one => one.Key.Item1.ToString(), StringComparer.Ordinal).Select(one => (one.Key.Item1, one.Value, one.Key.Item2))], _drawn.Count);
        }

        // Each key that the code gives to WindowTexts.Get, or null for a call whose key is not a text of the source.
        public IReadOnlyCollection<(string Place, string? Key)> Keys()
        {
            var keys = new List<(string Place, string? Key)>();
            foreach (var (value, place) in _keys)
            {
                var (found, complete) = Literals(value, true);
                keys.AddRange(found.Select(literal => (place, (string?)literal.Text)));
                if (!complete || found.Count == 0)
                    keys.Add((place, null));
            }

            return keys;
        }

        private void Read(SemanticModel model, SyntaxNode node)
        {
            if (node is UsingDirectiveSyntax alias && (alias.Alias is not null || alias.StaticKeyword.ValueText.Length > 0) && alias.ToString().Contains("ImGui", StringComparison.Ordinal))
                _aliases.Add(PlaceOf(node));

            if (node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } call && Draws(member))
            {
                var isNew = node.SyntaxTree.FilePath.StartsWith(NewWindow, StringComparison.Ordinal);
                foreach (var argument in call.ArgumentList.Arguments)
                {
                    if (model.GetOperation(argument.Expression) is { } value)
                        _drawn.Add((value, PlaceOf(node), isNew, DrawnWhole.Contains(member.Name.Identifier.ValueText)));
                }
            }

            // A method of the library that the code keeps and does not call.
            if (node is MemberAccessExpressionSyntax { Parent: not InvocationExpressionSyntax } kept && kept.Expression.ToString() is "ImGui")
                _aliases.Add(PlaceOf(node));

            ReadMember(model, node);
            ReadUnbound(model, node);

            // The value after "=>" has no return in the syntax.
            var arrow = node switch
            {
                ArrowExpressionClauseSyntax clause => clause.Expression,
                LambdaExpressionSyntax lambda => lambda.ExpressionBody,
                _ => null,
            };
            if (arrow is not null && model.GetOperation(arrow) is { } body)
                Return(model, node, body);

            if (model.GetDeclaredSymbol(node) is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor } parameter
                && constructor.ContainingType.IsRecord
                && constructor.ContainingType.GetMembers(parameter.Name).OfType<IPropertySymbol>().FirstOrDefault() is { } positional)
                Link(CodeFlow.Key(positional), CodeFlow.Key(parameter));

            switch (model.GetOperation(node))
            {
                case IArgumentOperation { Parameter: { } target, ArgumentKind: not ArgumentKind.DefaultValue } argument:
                    Add(target, argument.Value);
                    break;
                case ISimpleAssignmentOperation assignment:
                    Assign(assignment.Target, assignment.Value, null);
                    break;
                case ICompoundAssignmentOperation compound:
                    Assign(compound.Target, compound.Value, null);
                    break;
                case ICoalesceAssignmentOperation coalesce:
                    Assign(coalesce.Target, coalesce.Value, null);
                    break;
                case IDeconstructionAssignmentOperation deconstruction:
                    Assign(deconstruction.Target, deconstruction.Value, null);
                    break;
                case IForEachLoopOperation loop:
                    if (loop.LoopControlVariable is IVariableDeclaratorOperation variable)
                        Add(variable.Symbol, loop.Collection);
                    else
                        Assign(loop.LoopControlVariable, loop.Collection, null);
                    break;
                case IVariableDeclaratorOperation { Initializer: { } initializer } declarator:
                    Add(declarator.Symbol, initializer.Value);
                    break;
                case IDeclarationPatternOperation { DeclaredSymbol: { } declared } pattern when Matched(pattern) is { } matched:
                    Add(declared, matched);
                    break;
                case IRecursivePatternOperation { DeclaredSymbol: { } declared } pattern when Matched(pattern) is { } matched:
                    Add(declared, matched);
                    break;
                case IPropertyInitializerOperation initializer:
                    foreach (var property in initializer.InitializedProperties)
                        Add(property, initializer.Value);
                    break;
                case IFieldInitializerOperation initializer:
                    foreach (var field in initializer.InitializedFields)
                        Add(field, initializer.Value);
                    break;
                case IReturnOperation { ReturnedValue: { } returned }:
                    Return(model, node, returned);
                    break;
                case IInvocationOperation invocation:
                    ReadInvocation(invocation);
                    break;
            }
        }

        // A default value, and the links from a member to its overrides and its implementations.
        private void ReadMember(SemanticModel model, SyntaxNode node)
        {
            if (node is ParameterSyntax { Default.Value: { } value } && model.GetDeclaredSymbol(node) is { } optional && model.GetOperation(value) is { } given)
                Add(optional, given);
            switch (model.GetDeclaredSymbol(node))
            {
                case IMethodSymbol { OverriddenMethod: { } overridden } method:
                    LinkMembers(overridden, method);
                    break;
                case IPropertySymbol { OverriddenProperty: { } overridden } property:
                    LinkMembers(overridden, property);
                    break;
                case INamedTypeSymbol { TypeKind: not TypeKind.Interface } type:
                    foreach (var member in type.AllInterfaces.SelectMany(one => one.GetMembers()).Where(InSource))
                    {
                        if (type.FindImplementationForInterfaceMember(member) is { } implementation)
                            LinkMembers(member, implementation);
                    }

                    break;
            }
        }

        private void LinkMembers(ISymbol general, ISymbol special)
        {
            Link(CodeFlow.Key(general), CodeFlow.Key(special));
            Link(CodeFlow.Key(general) + "#return", CodeFlow.Key(special) + "#return");
            if (general is IMethodSymbol from && special is IMethodSymbol to)
            {
                foreach (var (one, other) in from.Parameters.Zip(to.Parameters))
                    Link(CodeFlow.Key(other), CodeFlow.Key(one));
            }
        }

        private void Link(string key, string source)
        {
            if (!_links.TryGetValue(key, out var sources))
                _links[key] = sources = new HashSet<string>(StringComparer.Ordinal);
            sources.Add(source);
        }

        // The compilation has no drawing library, so a call with a value of the library does not bind. Its candidates have the parameters.
        private void ReadUnbound(SemanticModel model, SyntaxNode node)
        {
            var arguments = node switch
            {
                InvocationExpressionSyntax call => call.ArgumentList,
                BaseObjectCreationExpressionSyntax creation => creation.ArgumentList,
                _ => null,
            };
            if (arguments is null)
                return;
            foreach (var method in Candidates(model, node))
            {
                for (var i = 0; i < arguments.Arguments.Count; i++)
                {
                    var argument = arguments.Arguments[i];
                    var parameter = argument.NameColon is { } name
                        ? method.Parameters.FirstOrDefault(one => one.Name == name.Name.Identifier.ValueText)
                        : method.Parameters.ElementAtOrDefault(Math.Min(i, method.Parameters.Length - 1));
                    if (parameter is not null && model.GetOperation(argument.Expression) is { } value)
                        Add(parameter, value);
                }
            }
        }

        private static List<IMethodSymbol> Candidates(SemanticModel model, SyntaxNode node)
            => model.GetSymbolInfo(node) is { Symbol: null } info ? [.. info.CandidateSymbols.OfType<IMethodSymbol>().Where(InSource)] : [];

        private void ReadInvocation(IInvocationOperation invocation)
        {
            var method = invocation.TargetMethod;
            if (IsText(method))
            {
                _keys.Add((invocation.Arguments[0].Value, PlaceOf(invocation.Syntax)));
                return;
            }

            if (InSource(method))
            {
                // The list of "params" has no syntax of its own.
                foreach (var argument in invocation.Arguments.Where(argument => argument.ArgumentKind is ArgumentKind.ParamArray or ArgumentKind.ParamCollection))
                    Add(argument.Parameter!, argument.Value);
                return;
            }

            // A method of the framework: what it adds goes into its list, and what it reads goes to the parameters of its lambda.
            if (invocation.Instance is { } list && method.Name is "Add" or "AddRange" or "Insert" or "InsertRange" or "Append" or "AppendLine" or "TryAdd" or "Enqueue" or "Push")
            {
                foreach (var argument in invocation.Arguments)
                    Assign(invocation.Instance!, argument.Value, null);
            }

            foreach (var function in invocation.Arguments.Select(argument => Function(argument.Value)).OfType<IMethodSymbol>())
            {
                var given = invocation.Arguments.Select(argument => argument.Value).Where(value => Function(value) is null).Append(invocation.Instance).OfType<IOperation>().ToList();
                foreach (var parameter in function.Parameters)
                    given.ForEach(value => Add(parameter, value));
            }
        }

        // The literal parts of a value, each with the file that holds it. Complete is false when a part of the value is not a constant.
        // Whole is true for a text whose part after "##" counts too.
        private (HashSet<(string Text, string File)> Found, bool Complete) Literals(IOperation start, bool whole)
        {
            var complete = true;
            var found = new HashSet<(string, string)>();
            var seen = new HashSet<(string, int?)>();
            var queue = new Queue<(string Key, int? Part)>();
            Collect(start, null);
            while (queue.TryDequeue(out var next))
            {
                foreach (var source in _links.GetValueOrDefault(next.Key, []))
                    Follow(source, next.Part);
                foreach (var (value, part) in _flows.GetValueOrDefault(next.Key, []))
                    Collect(value, part ?? next.Part);
            }

            return (found, complete);

            bool Ends(string text) => !whole && text.Contains("##", StringComparison.Ordinal);

            void Follow(string key, int? part)
            {
                if (!seen.Add((key, part)))
                    return;
                queue.Enqueue((key, part));
                if (!_flows.ContainsKey(key) && !_links.ContainsKey(key))
                    complete = false;
            }

            // Returns true when the value holds "##": the rest of the text is an identifier.
            bool Collect(IOperation? value, int? part)
            {
                while (value is IConversionOperation or IParenthesizedOperation && !IsNumber(value.Type))
                    value = value is IConversionOperation conversion ? conversion.Operand : ((IParenthesizedOperation)value).Operand;
                if (value is null)
                    return false;
                // The result of a command holds a text of the design side. The values of the command are not in it (TASK-1204).
                if (value.Syntax is ObjectCreationExpressionSyntax { Type: { } made } && made.ToString().EndsWith("Command", StringComparison.Ordinal))
                    return false;
                if (value.Type is { TypeKind: TypeKind.Enum } kind)
                {
                    found.Add((kind.Name, value.Syntax.SyntaxTree.FilePath));
                    return false;
                }

                if (IsNumber(value.Type))
                {
                    complete = false;
                    return false;
                }

                switch (value)
                {
                    case IFieldReferenceOperation { Field: { ContainingType.IsTupleType: true } field } reference:
                        Collect(reference.Instance, reference.Field.ContainingType.TupleElements.IndexOf(field) is >= 0 and var index ? index : Item(field));
                        return false;
                    case IFieldReferenceOperation reference when InSource(reference.Field):
                        Follow(CodeFlow.Key(reference.Field), part);
                        return reference.ConstantValue is { HasValue: true, Value: string constant } && Ends(constant);
                    case ILocalReferenceOperation reference:
                        Follow(CodeFlow.Key(reference.Local), part);
                        return false;
                    case IParameterReferenceOperation reference:
                        Follow(CodeFlow.Key(reference.Parameter), part);
                        return false;
                    case IPropertyReferenceOperation reference when InSource(reference.Property):
                        Follow(CodeFlow.Key(reference.Property), part);
                        return false;
                    case IPropertyReferenceOperation reference:
                        complete = false;
                        Collect(reference.Instance, part);
                        return false;
                }

                if (value.ConstantValue is { HasValue: true } known)
                {
                    if (known.Value is string text)
                        found.Add((text, value.Syntax.SyntaxTree.FilePath));
                    return known.Value is string literal && Ends(literal);
                }

                switch (value)
                {
                    case IInvocationOperation invocation when IsText(invocation.TargetMethod):
                        // The values that WindowTexts.Say puts in the sentence (TASK-1204).
                        foreach (var argument in invocation.Arguments.Skip(1))
                            Collect(argument.Value, null);
                        return false;
                    // The name of a file comes from the person, so the parts of its path are no text of the window (TASK-0665).
                    case IInvocationOperation { TargetMethod: { Name: "FileName", ContainingType.Name: "StlOpening" } }:
                        return false;
                    case IInvocationOperation invocation when InSource(invocation.TargetMethod):
                        Follow(CodeFlow.Key(invocation.TargetMethod) + "#return", part);
                        return false;
                    case IInvocationOperation invocation:
                        complete = false;
                        Collect(invocation.Instance, part);
                        if (invocation.TargetMethod.Name != "ToString")
                        {
                            // The key of a dictionary finds a value, and nobody draws the key (TASK-1202).
                            foreach (var argument in invocation.Arguments.Where(argument => (invocation.TargetMethod.Name != "GetValueOrDefault" || argument.Parameter?.Name != "key") && (!IsEnum(argument.Value) || Joins.Contains(invocation.TargetMethod.Name))))
                                Collect(argument.Value, part);
                        }

                        return false;
                    // The same call, when the scan does not know the type of a value: only the values are followed (TASK-0672).
                    case IInvalidOperation { Syntax: InvocationExpressionSyntax said } text when Candidates(text.SemanticModel!, said) is { Count: > 0 } sayings && sayings.All(IsText):
                        foreach (var argument in said.ArgumentList.Arguments.Skip(1))
                            Collect(text.SemanticModel!.GetOperation(argument.Expression), null);
                        return false;
                    case IInvalidOperation invalid when Candidates(invalid.SemanticModel!, invalid.Syntax) is { Count: > 0 } candidates:
                        foreach (var candidate in candidates)
                            Follow(CodeFlow.Key(candidate) + "#return", part);
                        return false;
                    case IMethodReferenceOperation reference when InSource(reference.Method):
                        Follow(CodeFlow.Key(reference.Method) + "#return", part);
                        return false;
                    case IAnonymousFunctionOperation lambda:
                        foreach (var returned in lambda.Body.Descendants().OfType<IReturnOperation>())
                            Collect(returned.ReturnedValue, part);
                        return false;
                    case IUtf8StringOperation bytes:
                        found.Add((bytes.Value, bytes.Syntax.SyntaxTree.FilePath));
                        return Ends(bytes.Value);
                    case IObjectCreationOperation creation when InSource(creation.Constructor):
                        return false; // the walk follows its properties from their own uses
                    case IConditionalOperation conditional:
                        Collect(conditional.WhenTrue, part);
                        Collect(conditional.WhenFalse, part);
                        return false;
                    case ISwitchExpressionOperation choice:
                        foreach (var arm in choice.Arms)
                            Collect(arm.Value, part);
                        return false;
                    case IConditionalAccessOperation access:
                        Collect(access.WhenNotNull, part);
                        return false;
                    case IConditionalAccessInstanceOperation instance:
                        Collect(instance.Syntax.Ancestors().Select(node => instance.SemanticModel!.GetOperation(node)).OfType<IConditionalAccessOperation>().FirstOrDefault()?.Operation, part);
                        return false;
                    case IArrayElementReferenceOperation element:
                        Collect(element.ArrayReference, part);
                        return false;
                    case IThrowOperation:
                        return false; // it gives no text
                    case IArrayCreationOperation array:
                        Collect(array.Initializer, part);
                        return false;
                    case ITupleOperation tuple when part is { } wanted && wanted < tuple.Elements.Length:
                        Collect(tuple.Elements[wanted], null);
                        return false;
                    case IInterpolatedStringOperation interpolation:
                        complete = false;
                        return interpolation.Parts.Any(one => Collect(one is IInterpolationOperation hole ? hole.Expression : ((IInterpolatedStringTextOperation)one).Text, null));
                    case IBinaryOperation join:
                        complete = false;
                        return Collect(join.LeftOperand, null) || Collect(join.RightOperand, null);
                    default:
                        complete &= value is IArrayInitializerOperation or ICollectionExpressionOperation or ICoalesceOperation or IDelegateCreationOperation;
                        foreach (var child in value.ChildOperations)
                            Collect(child, part);
                        return false;
                }
            }
        }

        private void Assign(IOperation target, IOperation value, int? part)
        {
            switch (target)
            {
                case IDeclarationExpressionOperation declaration:
                    Assign(declaration.Expression, value, part);
                    break;
                case ITupleOperation tuple:
                    for (var i = 0; i < tuple.Elements.Length; i++)
                        Assign(tuple.Elements[i], value, part ?? i);
                    break;
                case IFieldReferenceOperation field:
                    Add(field.Field, value, part);
                    break;
                case IPropertyReferenceOperation property when InSource(property.Property):
                    Add(property.Property, value, part);
                    break;
                case IPropertyReferenceOperation { Instance: { } instance }:
                    Assign(instance, value, part);
                    break;
                case IArrayElementReferenceOperation element:
                    Assign(element.ArrayReference, value, part);
                    break;
                case IInvocationOperation { Instance: { } instance } chain when !InSource(chain.TargetMethod):
                    Assign(instance, value, part);
                    break;
                case ILocalReferenceOperation local:
                    Add(local.Local, value, part);
                    break;
                case IParameterReferenceOperation parameter:
                    Add(parameter.Parameter, value, part);
                    break;
            }
        }

        // The value goes to the method, the lambda or the property that returns it.
        private void Return(SemanticModel model, SyntaxNode node, IOperation value)
        {
            var owner = node.AncestorsAndSelf().Select(ancestor => model.GetDeclaredSymbol(ancestor) ?? model.GetSymbolInfo(ancestor).Symbol)
                .FirstOrDefault(symbol => symbol is IMethodSymbol or IPropertySymbol);
            if (((owner as IMethodSymbol)?.AssociatedSymbol ?? owner) is { } returning)
                AddKey(CodeFlow.Key(returning) + (returning is IPropertySymbol ? string.Empty : "#return"), value, null);
        }

        private void Add(ISymbol target, IOperation value, int? part = null) => AddKey(CodeFlow.Key(target), value, part);

        private void AddKey(string key, IOperation value, int? part)
        {
            if (!_flows.TryGetValue(key, out var values))
                _flows[key] = values = [];
            values.Add((value, part));
        }

        // The value that an "is" or a switch compares with the pattern, or null for a pattern inside another one.
        private static IOperation? Matched(IOperation pattern) => pattern.Parent switch
        {
            IIsPatternOperation compared => compared.Value,
            ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation choice } => choice.Value,
            _ => null,
        };

        private static IMethodSymbol? Function(IOperation value) => value switch
        {
            IAnonymousFunctionOperation lambda => lambda.Symbol,
            IMethodReferenceOperation reference => reference.Method,
            IDelegateCreationOperation creation => Function(creation.Target),
            IConversionOperation conversion => Function(conversion.Operand),
            _ => null,
        };

        private static bool Draws(MemberAccessExpressionSyntax call)
            => call.Name.Identifier.ValueText == "AddText"
                || (call.Expression.ToString().Split('.')[^1] is "ImGui" or "ImGuiNative" && !NotDrawn.Contains(call.Name.Identifier.ValueText));

        private static bool IsNumber(ITypeSymbol? type)
            => type is { SpecialType: SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_UInt32 };

        private static bool IsEnum(IOperation value)
        {
            while (value is IConversionOperation { IsImplicit: true } conversion)
                value = conversion.Operand;
            return value.Type is { TypeKind: TypeKind.Enum };
        }

        private static bool IsText(IMethodSymbol method) => method is { Name: "Get" or "Say", ContainingType.Name: "WindowTexts" };

        private static bool InSource(ISymbol? symbol) => symbol is { Locations: [{ IsInSource: true }, ..] };

        // The field Item1 of a tuple is its part 0.
        private static int? Item(IFieldSymbol field) => int.TryParse(field.Name.Replace("Item", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture, out var number) ? number - 1 : null;

        private static string PlaceOf(SyntaxNode node) => $"{node.SyntaxTree.FilePath}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";
    }
}
