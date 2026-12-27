namespace Design.Tests.Scenarios;

// Row S6.7 (TASK-1712): each faulty machine is found with its word and its place, and each good one is accepted.
public sealed class FaultyMachinesTests
{
    public static TheoryData<string> Machines => [.. FaultyMachines.Names];

    [Theory, MemberData(nameof(Machines))]
    public async Task Each_Machine_Has_Its_Word_And_Its_Place(string machine) => Assert.Empty((await FaultyMachines.Judge(machine)).Wrong);
}
