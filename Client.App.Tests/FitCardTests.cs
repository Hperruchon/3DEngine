using System.Globalization;
using Client.App.Ui;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core.Queries;

namespace Client.App.Tests;

// Annex 4, "Window" (row B1.6, TASK-0669): the words of the check of the gaps, for each verdict, each reason and each function.
public sealed class FitCardTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();
    private static readonly IReadOnlyList<LiveBody> Bodies = [new(A, "Extrude", "Arbre", true), new(B, "Extrude", "Bague", true)];
    private readonly WindowTexts _texts;

    public FitCardTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        _texts = WindowTexts.Of(CultureInfo.CurrentUICulture);
    }

    private static FitLine Line(string verdict, string? reason, string? function = FitRecord.SlideWide)
        => new(verdict, reason) { FitId = function is null ? null : Guid.NewGuid(), Function = function, BodyIdA = A, BodyIdB = B };

    public static TheoryData<string> Reasons => [.. typeof(FitReason).GetFields().Select(part => (string)part.GetRawConstantValue()!), "a reason of a later version"];

    // Only a good line starts with "Bon", and a line that is not verified says why. Only a reason that the window does not know says that the app
    // cannot say why.
    [Theory]
    [MemberData(nameof(Reasons))]
    public void Each_Reason_Has_Its_Words(string reason)
    {
        var sentence = FitCard.Sentence(Line("unknown", reason), _texts);
        Assert.StartsWith("Pas vérifié. ", sentence, StringComparison.Ordinal);
        var known = reason is not (FitReason.TooTight or FitReason.TooWide or FitReason.Overlap or "a reason of a later version");
        Assert.Equal(known, !sentence.EndsWith("L’app ne sait pas encore dire pourquoi.", StringComparison.Ordinal));
        Assert.StartsWith("Refusé. ", FitCard.Sentence(Line("refused", reason), _texts), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_Function_Has_Its_Good_Words()
    {
        var words = FitRecord.Functions.Select(function => FitCard.Sentence(Line("good", null, function), _texts)).ToList();
        Assert.All(words, word => Assert.StartsWith("Bon. ", word, StringComparison.Ordinal));
        Assert.Equal(words.Count, words.Distinct().Count());
        // A word that the window does not know is never good.
        Assert.StartsWith("Pas vérifié. ", FitCard.Sentence(Line("excellent", null), _texts), StringComparison.Ordinal);
    }

    // A refused gap never rounds to its limit, and the missing length is never smaller than it is.
    [Theory]
    [InlineData(FitReason.TooTight, 0.13996, 0.00004, "Trop serré de 0,001 mm.", "Jeu 0,139 mm.")]
    [InlineData(FitReason.TooWide, 0.52004, 0.00004, "Trop large de 0,001 mm.", "Jeu 0,521 mm.")]
    [InlineData(FitReason.TooTight, 0.1, 0.04, "Trop serré de 0,04 mm.", "Jeu 0,10 mm.")]
    public void A_Refused_Gap_Never_Rounds_To_Its_Limit(string reason, double gap, double by, string sentence, string shown)
    {
        var line = Line("refused", reason) with { TotalGap = gap, Minimum = 0.14, Maximum = 0.52, TooTightBy = reason == FitReason.TooTight ? by : null, TooWideBy = reason == FitReason.TooWide ? by : null };
        var row = FitCard.Row(line, Bodies, _texts);
        Assert.Equal($"Glisser large, Arbre et Bague. Refusé. {sentence} {shown} Il faut 0,14 à 0,52 mm.", row);
        Assert.True(Assert.Single(FitCard.Of(line, Bodies, _texts).Rows).Fails);
    }

    // A limit of an agent can have more digits than the card shows: the limit goes away from the gap that it refuses.
    [Theory]
    [InlineData(FitReason.TooTight, 0.1402, "Jeu 0,14 mm. Il faut 0,141 à 0,501 mm.")]
    [InlineData(FitReason.TooWide, 0.5008, "Jeu 0,501 mm. Il faut 0,14 à 0,50 mm.")]
    public void A_Limit_Never_Rounds_To_The_Gap_That_It_Refuses(string reason, double gap, string shown)
        => Assert.Equal(shown, FitCard.Of(Line("refused", reason) with { TotalGap = gap, Minimum = 0.1404, Maximum = 0.5006, TooTightBy = 0.0002, TooWideBy = 0.0001 }, Bodies, _texts).Rows[0].Text);

    // "Never touch" has its minimum on each side: the card shows the smaller side, and the half of the total for a shaft in its hole.
    [Theory]
    [InlineData(0.165, 0.165)]
    [InlineData(0.13, 0.2)]
    [InlineData(null, 0.165)]
    public void Never_Touch_Shows_The_Side_That_Decides(double? one, double other)
    {
        var least = one ?? other;
        var line = Line("refused", FitReason.TooTight, FitRecord.NeverTouch) with { TotalGap = least + other, SideGaps = one is { } side ? [side, other] : null, Minimum = 0.2, TooTightBy = 0.2 - least };
        Assert.Equal($"L’endroit le plus proche est à {FitCard.Length(least)} mm. Il faut 0,20 mm ou plus.", FitCard.Of(line, Bodies, _texts).Rows[0].Text);
    }

    // The total can be inside the limits while one side is in the other part, so the two sides show.
    [Fact]
    public void A_Part_In_One_Side_Shows_The_Two_Sides()
        => Assert.Equal("D’un côté -0,05 mm, de l’autre 0,38 mm.", FitCard.Of(Line("refused", FitReason.Overlap) with { TotalGap = 0.33, SideGaps = [-0.05, 0.38], Overlap = 0.05, Minimum = 0.14, Maximum = 0.52 }, Bodies, _texts).Rows[1].Text);

    [Fact]
    public void An_Overlap_Says_How_Much()
    {
        var place = new Aabb(0, 0, 0, 1, 1, 1);
        Assert.Equal("Refusé. Les deux pièces sont au même endroit : 12,50 millimètres cubes en commun.", FitCard.Sentence(Line("refused", FitReason.Overlap, null) with { OverlapPlace = place, OverlapVolume = 12.5 }, _texts));
        Assert.Equal("Refusé. Les deux pièces entrent l’une dans l’autre à un autre endroit : 0,001 millimètres cubes en commun.", FitCard.Sentence(Line("refused", FitReason.Overlap) with { OverlapPlace = place, OverlapVolume = 0.0000004 + 0.0001 }, _texts));
        Assert.Equal("Refusé. Il ne reste aucun jeu. Les faces entrent l’une dans l’autre de 0,20 mm.", FitCard.Sentence(Line("refused", FitReason.Overlap) with { Overlap = 0.2 }, _texts));
    }

    // What the check did not count shows on the card and on the line, and a word that the window does not know shows as it is.
    [Theory]
    [InlineData("the travel", "Pas compté : la course.")]
    [InlineData("the turn", "Pas compté : la rotation.")]
    [InlineData("the way in", "Pas compté : le chemin d’entrée.")]
    [InlineData("the movement", "Pas compté : le mouvement.")]
    [InlineData("the corners", "Pas compté : les coins de la poche.")]
    [InlineData("the heat", "Pas compté : the heat.")]
    public void The_Card_Says_What_Was_Not_Counted(string not, string words)
    {
        var line = Line("good", null) with { TotalGap = 0.33, SideGaps = [0.1, 0.23], NotCounted = not };
        Assert.EndsWith(words, FitCard.Row(line, Bodies, _texts), StringComparison.Ordinal);
        Assert.Equal(["Jeu 0,33 mm.", "D’un côté 0,10 mm, de l’autre 0,23 mm.", words], FitCard.Of(line, Bodies, _texts).Rows.Select(row => row.Text));
    }
}
