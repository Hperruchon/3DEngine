using Design.Mechanics.Solid;

namespace Client.App.Tests;

// Row S8.2 (TASK-0814): each reason of the calculation of a whole part has its own sentence in each language.
public sealed class SolidTextsTests
{
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void Each_Reason_Has_Its_Own_Sentence(string language) => TestLanguage.In(language, () =>
    {
        var sentences = Enum.GetValues<SolidFault>().Select(SolidTexts.Of).ToArray();
        Assert.All(sentences, sentence => Assert.EndsWith(".", sentence, StringComparison.Ordinal));
        Assert.Equal(sentences.Length, sentences.Distinct().Count());
    });

    // The case SOL-34 gives this text.
    [Fact]
    public void A_Part_With_No_Support_Is_Held_Nowhere()
        => TestLanguage.In("fr", () => Assert.StartsWith("Cette pièce n’est tenue nulle part", SolidTexts.Of(SolidFault.NotHeld), StringComparison.Ordinal));
}
