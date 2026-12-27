using System.Text.Json.Nodes;

namespace Design.Tests.Scenarios;

// Row S3.12 (TASK-1713): the two sets of the stop of the machines. A run of a set takes minutes, so eng/scenario-run gives the answers of the program
// ("machines-set-1", "machines-set-2"). These tests hold the judge and the form of the sets.
public sealed class MachineSetTests
{
    // The answer of the sheet is always "refused, the motor of the slider, from 0.37 to 0.4 s".
    [Theory]
    [InlineData("refused", "motor slider does not follow", 0.38, true, false)]
    [InlineData("refused", "motor slider does not follow", 0.41, false, false)]
    [InlineData("refused", "motor slider does not follow", null, false, false)]
    [InlineData("refused", "motor pivot does not follow", 0.38, false, false)]
    [InlineData("not-verified", "motor slider does not follow", 0.38, false, false)]
    [InlineData("good", "motor slider does not follow", 0.38, false, true)]
    public void The_Judge_Passes_Only_The_Right_Word_Number_And_Part(string said, string lines, double? found, bool passes, bool falseGood)
    {
        var sheet = JsonNode.Parse("""{"name":"late","word":"refused","part":"slider","said":"does not follow","number":{"what":"first","low":0.37,"high":0.4,"unit":"s"}}""")!.AsObject();
        var judged = new MachineSet.Judged(sheet, said, lines, found);
        Assert.Equal((passes, falseGood), (judged.Passed, judged.FalseGood));
    }

    [Fact]
    public void Each_Machine_Of_The_Second_Set_Has_Six_Faults_And_A_Good_Machine_With_Other_Numbers()
    {
        var (first, second) = (MachineSet.Read(MachineSet.Files[0])["machines"]!, MachineSet.Read(MachineSet.Files[1])["machines"]!);
        var cases = MachineSet.Cases(MachineSet.Files[1]).ToList();
        foreach (var machine in new[] { "carriage", "arm" })
        {
            var own = cases.Where(item => (string)item["machine"]! == machine).ToLookup(item => (string)item["word"]! == "good");
            Assert.True(own[false].Count() >= 6);
            Assert.Contains(own[true], item => !JsonNode.DeepEquals(first[machine], second[machine]) || item["change"]!.AsObject().Count > 0);
        }
    }
}
