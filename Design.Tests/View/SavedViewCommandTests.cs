using Design.Contracts;
using Design.Contracts.View;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Governance;
using Design.Tests.Lids;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.View;

// ADR-0317 items 1 to 3 (row B7.13, TASK-0695): the three commands of a saved view, and the list of the views.
public sealed class SavedViewCommandTests
{
    private static readonly SavedViewRecord Lens = new(Guid.Empty, "Lid", new(300, -400, 200), new(10, 0, 0), new(0, 0, 1), 50, null, new(1, -1, 2), 0.8, 0.5);

    [Fact]
    public async Task A_View_Is_Kept_Changed_And_Removed_And_A_Wrong_View_Is_Refused()
    {
        using var objects = new PlantedObjects();
        var add = new AddSavedViewCommand { View = Lens };
        var id = await objects.Made(add, "savedViewId");
        async Task<IReadOnlyList<SavedViewRecord>> Views() => (await objects.Asked<SavedViewsInfo>(new GetSavedViewsQuery())).Views;
        Assert.Equal([Lens with { Id = id }], await Views());

        // From exactly above, with no perspective: the top of the picture is a level direction.
        var above = Lens with { Id = id, Name = "Top", Eye = new(10, 0, 500), Up = new(0, 1, 0), Lens = null, Height = 80 };
        var set = new SetSavedViewCommand { View = above };
        await CheckCatchTests.Sent(objects, set);
        Assert.Equal([above], await Views());

        async Task Refused(Command command, string code) => Assert.Equal(code, (await objects.Session.Apply(command with { CommandId = Guid.NewGuid() })).Error?.Code);
        await Refused(set, DiagnosticCodes.SavedViewInvalid);
        await Refused(new SetSavedViewCommand { View = Lens with { Id = Guid.NewGuid() } }, DiagnosticCodes.SavedViewNotFound);
        await Refused(new RemoveSavedViewCommand { SavedViewId = Guid.NewGuid() }, DiagnosticCodes.SavedViewNotFound);
        foreach (var wrong in new[]
        {
            Lens with { Name = " " }, Lens with { Eye = Lens.Target }, Lens with { Eye = new(double.NaN, 0, 0) }, Lens with { Target = new(2e6, 0, 0) },
            Lens with { Up = new(0, 0, 0) }, Lens with { Up = new(0, 0, -1) }, Lens with { Up = new(1, 0, 1) }, above with { Up = new(0, 0, 1) },
            Lens with { Lens = null }, Lens with { Height = 80 }, Lens with { Lens = 9 }, Lens with { Lens = 501 }, above with { Height = 0 },
            Lens with { LightDirection = new(0, 0, 0) }, Lens with { LightDirection = new(0, 0, 1e-50) }, Lens with { Up = new(0, 0, 1e-50) }, Lens with { LightDirection = new(1, 0, 0) }, Lens with { LightForce = 1.1 }, Lens with { Shadow = -0.1 }, Lens with { Shadow = double.NaN },
        })
        {
            await Refused(new AddSavedViewCommand { View = wrong }, DiagnosticCodes.SavedViewInvalid);
        }
        Assert.Equal(DiagnosticCodes.SavedViewIdInUse, await objects.Session.Read((document, _) => SavedViewResults.Add(add with { CommandId = id }, SectionView.Live(document)).Error?.Code));

        await CheckCatchTests.Sent(objects, new RemoveSavedViewCommand { SavedViewId = id });
        Assert.Empty(await Views());
        await CheckCatchTests.Sent(objects, new UndoCommand());
        Assert.Equal([above], await Views());
    }

    [Fact]
    public void No_Check_And_No_Calculation_Reads_A_View()
    {
        var readers = Directory.GetDirectories(RepositoryFiles.Root, "Design.*").Where(folder => !folder.EndsWith("Tests", StringComparison.Ordinal))
            .SelectMany(folder => Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file) is var text && (text.Contains("SavedViewRe", StringComparison.Ordinal) || text.Contains("SavedViewsInfo", StringComparison.Ordinal)))
            .Select(file => Path.GetFileNameWithoutExtension(file)).Order(StringComparer.Ordinal);
        Assert.Equal(
            ["AddSavedViewCommand", "AddSavedViewCommandHandler", "GetSavedViewsQuery", "GetSavedViewsQueryHandler", "RemoveSavedViewCommandHandler", "SavedViewKind",
             "SavedViewRecord", "SavedViewResults", "SetSavedViewCommand", "SetSavedViewCommandHandler"], readers);
    }
}
