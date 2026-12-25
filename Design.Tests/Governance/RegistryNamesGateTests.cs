using System.Text.RegularExpressions;
using Xunit;

namespace Design.Tests.Governance;

// The gate of the names of the register (docs/design/registry.md, section 18; row P0.280, ADR-0295 item 6).
//
// The plan has four lanes that write commands, queries and diagnostic codes at the same time. The register gives each new name one
// time. A name that a lane invents beside the register gives two names for one thing. So a command, a query or a code of the
// program must be in the register, in backticks. A row that needs another name adds it to the register in the same commit.
//
// The names that existed at the commit d617d28f, before the plan, are in the two lists below. The lists never change: a new name
// goes in the register.
//
// The gate reads names as text and uses no type of the engine.
public class RegistryNamesGateTests
{
    private const string FirstHandlers = """
        AddGroup AddInstance AddIntendedContact AddJoint AddPartReference AddPattern AddRequirement AddScrew AddSheetSection
        AddSheetView AddSketchArc AddSketchCircle AddSketchConstraint AddSketchLine AddSketchPoint AddSketchReference
        CalibrateImage CheckAssemblyOrder CheckEnvelope CheckInterference CheckPoses CheckPrintMeasures CheckScrews
        CheckToolAccess CheckTravel CreateBox CreateCone CreateCylinder CreateDatum CreateSheet CreateSketch CreateSphere
        CreateTorus DeleteSketchItem Extrude GetAngle GetBodies GetBodyDependants GetBodyInfo GetBoundingBox GetConnectors
        GetDatum GetDistance GetFaceAt GetFaces GetFeatures GetFreeMotions GetGroups GetIntendedContacts GetJoints
        GetMassProperties GetPartReferences GetRequirements GetScrews GetSheet GetSheets GetSketch GetTessellation
        GetViewLines Hole ImportStl Intersect MakeIndependent MoveSheetView MoveSheetViews MoveSketchPoint NoOp PlaceBody
        PlaceByConnectors PlaceImage PlaceSheetDimension ProposeSheetDimensions Redo RemoveBody RemoveGroup
        RemoveIntendedContact RemoveJoint RemoveRequirement RemoveScrew RemoveSheet RemoveSheetDimension RemoveSheetView
        RenameBody RenameSheet Rotate ScaleSheetView SetBodyRole SetBodyVisibility SetBoxSize SetCylinderSize
        SetExtrudeDistance SetJointLimits SetJointState SetJointValue SetRequirementStatus SetSheetTitle SetSheetViewLines
        SetSketchConstraintValue Subtract Translate Undo Union
        """;

    private const string FirstCodes = """
        E-API-BAD-REQUEST E-API-FORK-FAILED E-API-FORK-FULL E-API-FORK-IN-REVIEW E-API-FORK-NOT-FOUND E-API-HOST-STOPPED
        E-API-NOT-SUPPORTED E-API-OPEN-PENDING E-API-PERSON-ONLY E-API-PREVIEW-FAILED E-API-PROPOSAL-CLOSED
        E-API-PROPOSAL-COMMAND-KNOWN E-API-PROPOSAL-NOT-FOUND E-API-PROPOSAL-NOT-REVERSED E-API-PROPOSAL-QUEUE-FULL
        E-API-WS-INVALID-SUBSCRIBE E-ASSEMBLY-ID-IN-USE E-ASSEMBLY-REFERENCE-INVALID E-ASSET-BAD-NAME E-ASSET-CORRUPT
        E-ASSET-NOT-FOUND E-ASSET-READ-FAILED E-ASSET-TOO-LARGE E-ASSET-WRITE-FAILED E-CHECK-ENVELOPE-INVALID
        E-CHECK-GROUP-INVALID E-CHECK-LIMIT-INVALID E-CHECK-PAIR-INVALID E-CHECK-POSE-INVALID E-CHECK-TRAVEL-INVALID
        E-CHECK-WORK-LIMIT E-CMD-BUS-BUSY E-CMD-FIELD-MISSING E-CMD-GROUP-MOVE E-CMD-KIND-REFUSED E-CMD-NOTHING-TO-REDO
        E-CMD-NOTHING-TO-UNDO E-CMD-UNKNOWN E-CMD-VERSION-STALE E-CONTACT-ID-IN-USE E-CONTACT-INVALID E-CONTACT-NOT-FOUND
        E-DATUM-FACE-NOT-FOUND E-DATUM-ID-IN-USE E-DATUM-NAME-INVALID E-DATUM-NOT-FOUND E-DATUM-REFERENCE-INVALID
        E-EXPORT-BODY-FAILED E-EXPORT-KIND-REFUSED E-EXPORT-MESH-DEGENERATE E-EXPORT-MESH-OPEN E-EXPORT-NOT-PRINT
        E-EXPORT-RANGE E-EXPORT-TOO-LARGE E-EXPORT-URDF-INVALID E-EXPORT-WRITE-FAILED E-FEATURE-ID-IN-USE E-FEATURE-NOT-FOUND
        E-FEATURE-SIZE-ID-IN-USE E-FEATURE-SIZE-NOT-FOUND E-GEOM-BACKEND-INIT E-GEOM-BODY-FAULTED E-GEOM-BODY-NOT-FOUND
        E-GEOM-CAP-MISSING E-GEOM-FACES-FAILED E-GEOM-INVALID-PARAM E-GEOM-NATIVE-OP E-GEOM-QUATERNION-TOO-SMALL
        E-GROUP-ID-IN-USE E-GROUP-INVALID E-GROUP-MEMBER-HELD E-GROUP-NOT-FOUND E-HOLE-FACE-CURVED E-HOLE-FACE-NOT-FOUND
        E-HOLE-POINT-OFF-FACE E-IMAGE-ASSET-INVALID E-IMAGE-CALIBRATION-INVALID E-IMAGE-DATUM-NOT-FOUND E-IMAGE-ID-IN-USE
        E-IMAGE-NOT-FOUND E-IMAGE-SCALE-INVALID E-IMAGE-SIZE-INVALID E-INSTANCE-CONSUMED E-INSTANCE-EXPECTED
        E-IO-BACKEND-MISMATCH E-IO-LOAD-FAILED E-IO-NOT-ENCODABLE E-IO-SAVE-FAILED E-IO-WRITE-FAILED
        E-JOINT-CONNECTOR-INVALID E-JOINT-FOLLOW-CONFLICT E-JOINT-ID-IN-USE E-JOINT-INVALID E-JOINT-KIND-UNSUPPORTED
        E-JOINT-LATER-PARENT E-JOINT-LIMIT E-JOINT-LOOP E-JOINT-NOT-FOUND E-JOINT-PARENT-IN-USE E-JOINT-PARENTS-UNSUPPORTED
        E-JOINT-PLACED E-MEASURE-CURVED E-MEASURE-NAME-NOT-FOUND E-MESH-UNSUPPORTED E-QRY-RESULT-TYPE E-QRY-UNKNOWN
        E-REQUIREMENT-ID-IN-USE E-REQUIREMENT-INVALID E-REQUIREMENT-NOT-FOUND E-REQUIREMENT-REFERENCE-INVALID
        E-SCREW-ID-IN-USE E-SCREW-INVALID E-SCREW-NOT-FOUND E-SHEET-DIMENSION-INVALID E-SHEET-DIMENSION-NOT-FOUND
        E-SHEET-FRAME-INVALID E-SHEET-ID-IN-USE E-SHEET-INVALID E-SHEET-NOT-FOUND E-SHEET-SOURCE-NOT-FOUND
        E-SHEET-TITLE-INVALID E-SHEET-VIEW-INVALID E-SHEET-VIEW-NOT-FOUND E-SKETCH-CONSTRAINT-INVALID E-SKETCH-CURVE-INVALID
        E-SKETCH-DATUM-NOT-FOUND E-SKETCH-ID-IN-USE E-SKETCH-ITEM-NOT-FOUND E-SKETCH-LINE-INVALID E-SKETCH-NAME-INVALID
        E-SKETCH-NOT-FOUND E-SKETCH-PROFILE-INVALID E-SKETCH-REFERENCE-CYCLE E-SKETCH-REFERENCE-INVALID E-STL-ASSET
        E-STL-EMPTY E-STL-NOT-FINITE E-STL-SYNTAX E-STL-TOO-LARGE E-STL-TRUNCATED E-VAL-BODY-NAME-INVALID
        E-VAL-BODY-ROLE-INVALID W-API-PROPOSAL-RESULT-CHANGED W-API-SUBSCRIPTION-REMOVED W-API-WS-LAGGED
        W-DATUM-REFERENCE-FAILED W-FEATURE-REBUILD-FAILED W-FEATURE-SIZE-REBUILD-FAILED W-INSTANCE-SOURCE-GONE
        W-IO-BACKEND-VERSION W-IO-OLD-FILE-KEPT W-IO-TRUNCATED W-SKETCH-EXTRUDE-CONSUMED W-SKETCH-HOLD-DROPPED
        W-SKETCH-REBUILD-FAILED W-SKETCH-REFERENCE-FAILED
        """;

    private static readonly Regex Handler = new(@"\bnew\s+(?:\w+\.)*(?<name>\w+?)(?:Command|Query)Handler\([^()]*\)\s*(?:,|\z)", RegexOptions.Compiled);

    private static readonly Regex Code = new("=\\s*\"(?<name>[^\"]*)\"", RegexOptions.Compiled);

    [Fact]
    public void Each_Command_Query_And_Code_Is_In_The_Register()
    {
        var register = RepositoryFiles.Read("docs", "design", "registry.md");
        var handlers = Handlers(RepositoryFiles.Read("Design.Core", "Hosting", "HandlerCatalog.cs"));
        var codes = Codes(RepositoryFiles.Read("Design.Core", "DiagnosticCodes.cs"));

        // An empty list passes and proves nothing.
        Assert.Contains("CreateBox", handlers);
        Assert.Contains("GetFaces", handlers);
        Assert.Contains("E-CMD-UNKNOWN", codes);
        var absent = Absent(handlers, FirstHandlers, register).Concat(Absent(codes, FirstCodes, register)).ToList();
        Assert.True(absent.Count == 0, "These names are not in docs/design/registry.md. Use the name that the register gives, or add the "
            + "name to the register in the same commit:\n  " + string.Join("\n  ", absent));
    }

    [Theory]
    [InlineData("new CreateBoxCommandHandler(),", "", false)] // It existed before the plan.
    [InlineData("new PlantedCommandHandler(),", "| `AddFit` | B1.1 |", true)]
    [InlineData("new Design.Core.Queries.PlantedQueryHandler(assets),", "", true)]
    [InlineData("new PlantedCommandHandler(),", "| `Planted` | B1.1 |", false)]
    [InlineData("new PlantedCommandHandler(),", "| `PlantedMore`, Planted | B1.1 |", true)]
    [InlineData("new PlantedCommandHandler(),", "## 17. Old name, new name\n| `Planted` | `AddFit` |", true)]
    [InlineData("new PlantedCommandHandler(),", "## 17. Old name, new name\n| a | b |\n## 18. Next\n`Planted`", false)]
    [InlineData("new UndoCommandHandler(), new PlantedCommandHandler(),", "", true)]
    [InlineData("new PlantedQueryHandler(),", "Dropped queries: `GetCatalogue`, `Planted`.", true)]
    public void A_Planted_Command_Or_Query_That_Is_Not_In_The_Register_Fails(string line, string register, bool fails)
        => Assert.Equal(fails, Absent(Handlers($"[\n    {line}\n];"), FirstHandlers, register).Count > 0);

    [Theory]
    [InlineData("E-CMD-UNKNOWN", "", false)] // It existed before the plan.
    [InlineData("E-PLANTED-CODE", "`E-PLANTED-CODE-MORE`", true)]
    [InlineData("E-PLANTED-CODE", "`E-PLANTED-CODE`", false)]
    public void A_Planted_Code_That_Is_Not_In_The_Register_Fails(string code, string register, bool fails)
        => Assert.Equal(fails, Absent(Codes($"public const string Planted =\n    \"{code}\";"), FirstCodes, register).Count > 0);

    // A line that makes a thing with another form of name is not read in silence.
    [Theory]
    [InlineData("new Planted(),")]
    [InlineData("PlantedCommandHandler.Create(),")]
    [InlineData("new UndoCommandHandler(), .. MorePlanted(),")]
    public void A_Handler_With_Another_Form_Stops_The_Gate(string line)
        => Assert.NotNull(Record.Exception(() => Handlers($"[\n    {line}\n];")));

    private static List<string> Absent(IEnumerable<string> names, string first, string register)
    {
        // Section 17 and each line that starts with "Dropped" hold the names that the plan dropped.
        var text = Regex.Replace(Regex.Replace(register, @"^(?:- )?Dropped\b.*$", string.Empty, RegexOptions.Multiline), @"^## 17\. .*?(?=^## |\z)", string.Empty, RegexOptions.Multiline | RegexOptions.Singleline);
        var known = first.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return names.Where(name => !known.Contains(name) && !text.Contains($"`{name}`", StringComparison.Ordinal)).ToList();
    }

    // The names in each list "=> [ ... ];". Each other text in a list stops the gate, so no form of a handler passes in silence.
    private static List<string> Handlers(string source)
    {
        var lists = Regex.Matches(string.Join('\n', Lines(source)), @"^\s*\[(?<items>.*?)^\s*\];", RegexOptions.Multiline | RegexOptions.Singleline);
        Assert.NotEmpty(lists);
        var names = new List<string>();
        foreach (var items in lists.Select(list => list.Groups["items"].Value))
        {
            names.AddRange(Handler.Matches(items).Select(match => match.Groups["name"].Value));
            var rest = Handler.Replace(items, string.Empty).Trim();
            Assert.True(rest.Length == 0, $"RegistryNamesGateTests cannot read the name of the handler: {rest}");
        }
        return names;
    }

    private static List<string> Codes(string source)
        => Code.Matches(string.Join('\n', Lines(source))).Select(match => match.Groups["name"].Value).ToList();

    private static IEnumerable<string> Lines(string source) => source.Replace("\r", string.Empty).Split('\n').Select(line => line.Split("//")[0]);
}
