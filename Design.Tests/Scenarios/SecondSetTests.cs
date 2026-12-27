using System.Text.Json;
using Design.Tests.Objects;

namespace Design.Tests.Scenarios;

// Row B5.9 (TASK-1702, TASK-1710): the later sets of the stop of the boxes. A run of a set takes minutes, so eng/scenario-run gives the answers of the program
// ("box-1-set-3", "hinge-box-set-3"). These tests hold the judge and the form of the sets.
public sealed class SecondSetTests
{
    // The answer of the sheet is always "refused, box and lid, 0.06 to 0.01 mm".
    [Theory]
    [InlineData("refused", 0.06, "box, lid", true)]
    [InlineData("refused", 0.0699, "box, lid", true)]
    [InlineData("refused", 0.071, "box, lid", false)]
    [InlineData("refused", double.NaN, "box, lid", false)]
    [InlineData("refused", 0.06, "box, pin", false)]
    [InlineData("refused", 0.06, null, false)]
    [InlineData("not-verified", 0.06, "box, lid", false)]
    [InlineData("good", 0.06, "box, lid", false)]
    [InlineData(null, 0.06, "box, lid", false)]
    public void The_Judge_Passes_Only_The_Right_Word_Number_And_Parts(string? said, double found, string? named, bool passes)
        => Assert.Equal(passes, new SecondSet.Judged("sides", "refused", said, [0.06], [found], 0.01, "box, lid", named).Passed);

    [Fact]
    public void Each_Later_Set_Has_Six_Faults_That_No_Earlier_Set_Has()
    {
        foreach (var name in SecondSet.Files)
        {
            var (family, set) = (name[..^"-set-2".Length], name[^1] - '0');
            var faults = Faults(name);
            Assert.Equal(6, faults.Count);
            foreach (var earlier in Enumerable.Range(1, set - 1).Select(number => Faults(number == 1 ? family : $"{family}-set-{number}")))
                Assert.Empty(faults.Values.Intersect(earlier.Values));
        }
    }

    private static Dictionary<string, string> Faults(string name)
        => ObjectFile.Read(name).GetProperty("faults").EnumerateArray().ToDictionary(fault => fault.GetProperty("fault").GetString()!, fault => JsonSerializer.Serialize(fault));
}
