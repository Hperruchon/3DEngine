using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;
using Design.Values.Library;
using Xunit;

namespace Design.Tests.Queries;

// Row B11.3 (TASK-1736, ADR-0875): the cases C14, C15 and C25 of docs/design/sheets/vis-montage.md, section 6.1, and the sizes that nobody confirmed.
public sealed class RealScrewSizesTests
{
    private const string Pass = CheckScrewsQueryHandler.Pass;
    private const string Fail = CheckScrewsQueryHandler.Fail;
    private const string Undecided = CheckScrewsQueryHandler.Undecided;
    private const string Wide = "wide";

    private static string Library(string key) => SheetLibrary.Texts().Single(text => DataSheetText.Read(text).Sheet!.Key == key);

    // A lid with a hole, on a block with a counterbore of 1.2 and a tapped hole that ends at the depth. The seat is the top of the lid, at t = 0.
    // A filling gives the material and that filling to the two pieces. A pilot is a thin hole that goes deeper, and a gap is between the lid and the block.
    // The materials "my-pla" and "my-6082-t6" are sheets of the owner with the values of pla-basic. The second one has the key of the metal.
    internal static async Task<ScrewCheck> Checked(PlantedObjects objects, string size, double lid, double hole, double tap, double depth, double length, bool plastic = false,
        string? filling = null, string material = "pla-basic", double half = 10, double pilot = 0, double gap = 0)
    {
        var plate = await objects.Made(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = lid });
        var holed = await objects.Made(new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = lid / 2, Diameter = hole });
        var face = (-lid / 2) - gap;
        var block = await objects.Cut(await objects.Block(-half, half, -half, half, face - 40, face), await objects.Bar(tap, 0, 0, face - depth, face + 1), await objects.Bar(tap * 1.4, 0, 0, face - 1.2, face + 1));
        if (pilot > 0)
            block = await objects.Cut(block, await objects.Bar(pilot, 0, 0, face - 41, face + 1));
        if (plastic)
        {
            var text = material is "my-pla" or "my-6082-t6" ? Library("pla-basic").Replace("\"pla-basic\"", material == "my-pla" ? "\"my-pla\"" : "\"6082-t6\"", StringComparison.Ordinal) : Library(material);
            var sheet = await objects.Made(new AddDataSheetCommand { Sheet = text }, "sheetId");
            await objects.Made(new SetBodyMaterialCommand { BodyId = block, MaterialId = sheet, Filling = filling });
            if (filling is not null)
                await objects.Made(new SetBodyMaterialCommand { BodyId = holed, MaterialId = sheet, Filling = filling });
        }

        await objects.Made(new AddScrewCommand
        {
            BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = size, Length = length, Head = ScrewRecord.SocketHead,
        }, "screwId");
        return Assert.Single((await objects.Asked<ScrewChecksInfo>(new CheckScrewsQuery())).Screws);
    }

    // C14: the walls around the head. The knurled head of M4 can be 7.22 wide, and the head of M6 10.22.
    [NativeManifoldTheory]
    [InlineData("M4", 4.5, 3.3, 7.10, Fail)]
    [InlineData("M4", 4.5, 3.3, 7.30, Pass)]
    [InlineData("M6", 6.6, 5.0, 10.10, Fail)]
    [InlineData("M6", 6.6, 5.0, 10.30, Pass)]
    public async Task C14_The_Seat_Has_Room_For_The_Largest_Head(string size, double hole, double tap, double seat, string word)
    {
        using var objects = new PlantedObjects();
        await objects.Cut(await objects.Block(-10, 10, -10, 10, 1.5, 4), await objects.Bar(seat, 0, 0, 1, 5));
        Assert.Equal(word, (await Checked(objects, size, 3, hole, tap, 30, 25)).Outcome);
    }

    // C15: a screw M3 through a lid of 3. The thread starts after the counterbore, and it needs 6 mm in a plastic. The hold is the one of the shortest
    // screw, and the end is the one of the longest screw. The hole ends at 15.4.
    [NativeManifoldTheory]
    [InlineData(8, Wide, true, Fail, 3.05, 8.75)]
    [InlineData(10, Wide, true, Undecided, 5.05, 10.75)]
    [InlineData(12, Wide, true, Pass, 6.90, 12.9)]
    [InlineData(16, Wide, true, Fail, 10.90, 15.4)]
    [InlineData(8, "", true, Fail, 3.51, 8.29)]
    [InlineData(8, "", false, Undecided, 3.51, 8.29)]
    [InlineData(10, "", true, Undecided, 5.51, 10.29)]
    [InlineData(12, "", true, Pass, 7.45, 12.35)]
    [InlineData(16, "", true, Fail, 11.2, 15.4)]
    public async Task C15_The_Limits_Of_The_Length_Decide(double length, string limits, bool plastic, string word, double hold, double end)
    {
        using var objects = new PlantedObjects();
        if (limits == Wide)
        {
            var sheet = await objects.Made(new AddDataSheetCommand { Sheet = Library("iso-4762") }, "sheetId");
            foreach (var (name, low, high) in new[] { ("8", "7.25", "8.75"), ("10", "9.25", "10.75"), ("12", "11.1", "12.9"), ("16", "15.1", "16.9") })
                await objects.Made(new SetDataValueCommand { SheetId = sheet, Key = "length", Low = low, High = high, Unit = "mm", Condition = name, State = "typed", Source = "The case C15." }, "sheetId");
        }

        var check = await Checked(objects, "M3", 3, 3.4, 2.5, 12.4, length, plastic);
        Assert.Equal((word, hold, end), (check.Outcome, Math.Round(check.Engagement, 9), Math.Round(check.Bodies[^1].To, 9)));
    }

    // C25: the screw M6 of a clamp. A hole of 5.0 in the first piece is a thread, so the screw bites there.
    [NativeManifoldTheory]
    [InlineData(5.0, Fail, "The screw bites")]
    [InlineData(6.3, Fail, "")]
    [InlineData(6.4, Pass, "")]
    public async Task C25_The_Clamp_Screw_Turns_Free_In_The_First_Piece(double hole, string word, string reason)
    {
        using var objects = new PlantedObjects();
        var check = await Checked(objects, "M6", 3, hole, 5, 30, 25);
        Assert.Equal((word, reason.Length > 0), (check.Outcome, check.Fault is not null));
        Assert.StartsWith(reason, check.Fault ?? "", StringComparison.Ordinal);
    }

    // The good screw of 12 of C15, with one size that is not confirmed, that is missing, or that a person typed against a rule.
    [NativeManifoldTheory]
    [InlineData("unconfirmed", "not confirmed")]
    [InlineData("missing", "does not give")]
    [InlineData("length", "must be between them")]
    [InlineData("head", "breaks a rule")]
    [InlineData("bearingFace", "its smallest head")]
    [InlineData("height", "smaller than the head of the standard")]
    [InlineData("unread", "cannot read")]
    public async Task A_Size_That_Nobody_Can_Trust_Never_Passes(string change, string reason)
    {
        using var objects = new PlantedObjects();
        var text = Library("iso-4762");
        var line = Regex.Match(text, """\{"key":"length"[^}]*"condition":"12"[^}]*\},\s*""").Value;
        text = change switch
        {
            "unconfirmed" => text.Replace(line, line.Replace("\"standard\"", "\"unconfirmed\"", StringComparison.Ordinal), StringComparison.Ordinal),
            "missing" => text.Replace(line, "", StringComparison.Ordinal),
            _ => text,
        };
        var sheet = await objects.Made(new AddDataSheetCommand { Sheet = text }, "sheetId");
        if (change is "length" or "head" or "height" or "bearingFace")
        {
            var (condition, low, high) = change switch { "length" => ("12", "12.9", "13"), "head" => ("M3", "2.9", "5.68"), "bearingFace" => ("M3", "5.5", null), _ => ("M3", null, "0.5") };
            await objects.Made(new SetDataValueCommand { SheetId = sheet, Key = change, Low = low, High = high, Unit = "mm", Condition = condition, State = "typed", Source = "A wrong value." }, "sheetId");
        }

        // A thread that is too short does not say "fail" when a body that nobody can read can hold the rest.
        if (change == "unread")
            await objects.MeshCube(-5, -5, -10, 10);
        var check = await Checked(objects, "M3", 3, 3.4, 2.5, 12.4, change == "unread" ? 8 : 12, plastic: true);
        var order = await objects.Asked<AssemblyOrderInfo>(new CheckAssemblyOrderQuery { BodyIds = string.Join(',', check.Bodies.Select(body => body.BodyId).Distinct()) });
        Assert.Contains(reason, order.Fault, StringComparison.Ordinal);
        Assert.Equal(Undecided, check.Outcome);
        Assert.Contains(reason, check.Fault, StringComparison.Ordinal);
    }
}
