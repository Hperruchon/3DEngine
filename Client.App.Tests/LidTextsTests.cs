namespace Client.App.Tests;

// Row B5.5 (TASK-1229): a lid with no catch can fall, and the card says it. The text of a lid with a catch says only what the person sees: the card of the catch (B5.7) speaks about its force.
public sealed class LidTextsTests
{
    [Theory]
    [InlineData("fr", "tomber", "fentes")]
    [InlineData("en", "fall", "slits")]
    public void A_Lid_With_No_Catch_Can_Fall(string language, string falls, string cut) => TestLanguage.In(language, () =>
    {
        Assert.Contains(falls, LidTexts.Hold(null), StringComparison.Ordinal);
        Assert.Contains(cut, LidTexts.Hold("arms"), StringComparison.Ordinal);
    });
}
