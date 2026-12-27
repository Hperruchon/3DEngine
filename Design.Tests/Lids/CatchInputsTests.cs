using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Contracts.Making;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Mechanics;
using Design.Tests.Queries.PlantedFaults;
using Design.Values;

namespace Design.Tests.Lids;

// ADR-0814 item 8 (row B5.6, TASK-1639): a kept word of a catch is out of date when a value that the check reads has changed, and only then.
public sealed class CatchInputsTests
{
    [Fact]
    public void Each_Value_That_The_Check_Reads_Is_In_The_Key()
    {
        var reading = Full();
        var first = reading.Key().Key();
        Assert.Equal(first, Full().Key().Key());
        var changes = MotionInputsTests.Changes(reading, typeof(CatchReading), "").ToList();
        Assert.All(changes, change => Assert.True(first != ((CatchReading)change.Value!).Key().Key(), $"{change.Path} is not in the key of a catch."));
        Assert.Superset(new HashSet<string> { ".Check.ContentsMass absent", ".Lid.Process.Changes[0].High", ".Box.Placement.Dx", ".WayOut.Z", ".Matter.StretchLimit.Low", ".Fits[0].FaceA.ItemId", ".Fits[0].Maximum", ".Friction.High" }, changes.Select(change => change.Path).ToHashSet());

        Assert.Equal(first, (reading with { Check = reading.Check with { Name = "Other" } }).Key().Key());
    }

    // A reading with a value in each member and one item in each list.
    private static CatchReading Full()
    {
        static LowHigh Range(double low) => new(low, low + 1, low + 2, ValueState.Sheet);
        static Guid Id(int number) => new(number, 0, 0, new byte[8]);
        static CatchBody Body(int number) => new(Id(number), Id(number + 1), new(1, 0, 0, 0, 4, 5, 6), true, BodyRecord.Context, new BodyDirection(0, 0, -1),
            new(Id(number + 2), "process", "print", 1, "Print", "hash", "{}", [new("error", "0.1", "0", "0.2", "text", "mm", "a condition", "sheet", "a source", "2026-01-01")]));
        return new(
            new(Id(1), "Lid", StrengthCheckRecord.Catch, Id(2), Id(3), "20"), Body(10), Body(20), new(1, 0, 0), false,
            new("a word", "full", "full", Range(18), Range(1200), Range(2000), Range(0.3), Range(0.02)), Range(0.2), true,
            [new(Id(30), FitRecord.SlideFine, new(Id(31), "+x", Id(32)), new(Id(33), "+x", Id(34)), new(Id(35), "+x", Id(36)), new(Id(37), "+x", Id(38)), 0.1, 0.4, "a source")], ["a body"], false)
        {
            Clip = new(new(5, 2, 34, 10, 2.4, 5, 0.8), 0.3, 80, new(0, 0, 1), new(0, 1, 0), "a word"),
        BoxFilling = "a word",
        };
    }

    // The proof of the row: each change is made in a project, and an undo gives the same key again. The changes are in four parts, so each part is quick.
    [NativeManifoldTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task A_Changed_Input_Makes_The_Kept_Word_Out_Of_Date_And_A_Name_Does_Not(int part)
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await CheckCatchTests.Made(objects);
        await CheckCatchTests.Printed(objects, lid);
        await CheckCatchTests.Printed(objects, box);
        var check = await CheckCatchTests.Asked(objects, lid, box, "20");
        var material = (await objects.Asked<DataSheetsInfo>(new GetDataSheetsQuery())).Sheets[0].Sheet.Id;
        var far = await objects.Block(500, 510, 0, 10, 0, 10);
        var slider = await objects.Session.Read((document, _) => document.Records<JointRecord>().Single().Id);
        var print = await objects.Made(new AddDataSheetCommand { Sheet = (await objects.Asked<LibraryInfo>(new GetLibraryQuery())).Sheets.Single(sheet => sheet.Key == "desktop-print").Text }, "sheetId");
        var pair = new AddDataSheetCommand { Sheet = (await objects.Asked<LibraryInfo>(new GetLibraryQuery())).Sheets.Single(sheet => sheet.Key == "pla+pla").Text };
        var question = new CheckCatchQuery { StrengthCheckId = check };
        var session = objects.Session;
        var state = await Keep(session, question);
        var kept = (await session.Runs.Kept(session, question))!;
        Assert.Equal((RunState.Done, Verdict.Good, false), (state, kept.Verdict, kept.Stale));

        SetStrengthCheckCommand Asked(string name, string? mass) => new() { StrengthCheckId = check, CheckName = name, Kind = StrengthCheckRecord.Catch, BodyId = lid, OtherBodyId = box, ContentsMass = mass };
        async Task<string> Face(Guid body)
        {
            var face = (await objects.Asked<FacesInfo>(new GetFacesQuery { BodyId = body })).Faces[0].Reference;
            return $"face:{face.FeatureId}:{face.Element}" + (face.ItemId is { } item ? $":{item}" : "");
        }

        (string What, Command Change, bool IsStale)[] changes =
        [
            ("the name of the question", Asked("Other", "20"), false),
            ("the name of the lid", new RenameBodyCommand { BodyId = lid, NewName = "Cover" }, false),
            ("a body far away", new RemoveBodyCommand { BodyId = far }, false),
            ("the things on the lid", Asked("Lid", "21"), true),
            ("the filling of the lid", new SetBodyMaterialCommand { BodyId = lid, MaterialId = material, Filling = "15" }, true),
            ("the filling of the box", new SetBodyMaterialCommand { BodyId = box, MaterialId = material, Filling = "5" }, true),
            ("the material of the box", new SetBodyMaterialCommand { BodyId = box }, true),
            ("a weighed lid", new SetBodyMassCommand { BodyId = lid, Mass = "18", MassLow = "18", MassHigh = "18", State = "measured", Source = "Written for the test." }, true),
            ("the process of the box", new SetBodyProcessCommand { BodyId = box, ProcessId = print, DownX = 0, DownY = 0, DownZ = -1 }, true),
            ("the friction", pair, true),
            ("a function of a gap", new AddFitCommand { Function = FitRecord.Rest, Faces = $"{await Face(lid)},{await Face(box)}" }, true),
            ("the role of the lid", new SetBodyRoleCommand { BodyId = lid, Role = BodyRecord.Excluded }, true),
            ("another joint", new AddJointCommand { Kind = JointRecord.Planar, ParentBodyId = box, ParentFeatureId = box, ParentElement = "groove-x", ChildBodyId = lid, AsPlaced = true }, true),
            ("the place of the lid", new SetJointValueCommand { JointId = slider, Distance = 1 }, true),
            ("a box that is gone", new RemoveBodyCommand { BodyId = box }, true),
        ];
        foreach (var (what, change, isStale) in changes.Where((_, i) => i % 4 == part))
        {
            await CheckCatchTests.Sent(objects, change);
            kept = (await session.Runs.Kept(session, question))!;
            Assert.True((kept.Stale, kept.Verdict) == (isStale, isStale ? Verdict.NotVerified : Verdict.Good), $"A change of {what} gives {kept.Verdict}, stale {kept.Stale}.");
            await CheckCatchTests.Sent(objects, new UndoCommand());
        }

        // Each change was taken back, so the project is the one of the word again.
        Assert.False((await session.Runs.Kept(session, question))!.Stale);
    }

    // A joint declares the contact of its two bodies, so a declared contact is for a lid with no joint.
    [NativeManifoldFact]
    public async Task A_Declared_Contact_Makes_The_Kept_Word_Out_Of_Date()
    {
        using var objects = new PlantedObjects();
        var (box, lid) = await CheckCatchTests.Made(objects);
        var question = new CheckCatchQuery { StrengthCheckId = await CheckCatchTests.Asked(objects, lid, box) };
        var slider = await objects.Session.Read((document, _) => document.Records<JointRecord>().Single().Id);
        await CheckCatchTests.Sent(objects, new RemoveJointCommand { JointId = slider });
        await Keep(objects.Session, question);
        Assert.False((await objects.Session.Runs.Kept(objects.Session, question))!.Stale);
        await CheckCatchTests.Sent(objects, new AddIntendedContactCommand { BodyIdA = box, BodyIdB = lid });
        Assert.True((await objects.Session.Runs.Kept(objects.Session, question))!.Stale);
    }

    private static async Task<RunState> Keep(DocumentSession session, CheckCatchQuery question)
    {
        var (run, refusal) = await session.Runs.Start(session, question);
        Assert.Null(refusal);
        while ((run = await session.Runs.Get(run!.Id))!.State is RunState.Waiting or RunState.Running)
            await Task.Delay(1);
        return run.State;
    }
}
