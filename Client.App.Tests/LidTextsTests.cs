namespace Client.App.Tests;

// Row B5.5 (TASK-1229): a lid with no catch can fall, and the card says it. The text of a lid with a catch makes no promise about its force.
public sealed class LidTextsTests
{
    [Theory]
    [InlineData("fr", "tomber", "pas encore vérifiée")]
    [InlineData("en", "fall", "not verified")]
    public void A_Lid_With_No_Catch_Can_Fall(string language, string falls, string open) => TestLanguage.In(language, () =>
    {
        Assert.Contains(falls, LidTexts.Hold(null), StringComparison.Ordinal);
        Assert.Contains(open, LidTexts.Hold("arms"), StringComparison.Ordinal);
    });
}
