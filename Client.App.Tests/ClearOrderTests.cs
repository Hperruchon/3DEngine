using System.Globalization;

namespace Client.App.Tests;

// Row B2.9 (TASK-0676, screens.md 2.4): what a clear order says, with no assistant.
public sealed class ClearOrderTests
{
    // A reading is: the part, the size, and the value that 100 becomes. An other reading has a longer name of the part, which holds the words of the
    // size: no part has it.
    [Theory]
    [InlineData("socle plus large", "socle|Width|120")]
    [InlineData("Rends le socle un peu plus large.", "le socle|Width|110")]
    [InlineData("socle beaucoup moins haut", "socle|Height|50")]
    [InlineData("plus large", "|Width|120")]
    [InlineData("plus large de 5 mm", "|Width|105")]
    [InlineData("socle 1 cm plus large", "socle|Width|110")]
    [InlineData("socle plus large de 10 %", "socle|Width|110")]
    [InlineData("plaque plus mince", "plaque|Thickness|80")]
    [InlineData("couvercle à 63,2", "couvercle|Any|63.2")]
    [InlineData("largeur 63,2", "|Width|63.2")]
    [InlineData("largeur du socle : 140 mm", "du socle|Width|140")]
    [InlineData("socle largeur + 5", "socle|Width|105")]
    [InlineData("de 100 à 140 mm", "|Any|140 from 100")]
    [InlineData("de 10 à 14 cm", "|Any|140 from 100")]
    [InlineData("socle largeur de 100 à 140", "socle|Width|140 from 100")]
    [InlineData("make the base wider by 5 mm", "the base|Width|105")]
    [InlineData("100 × 60 × 30", "|100 60 30")]
    [InlineData("10x6x3 cm", "|100 60 30")]
    [InlineData("rayon 5", "|Radius|5")]
    [InlineData("largeur 1 200", "|Width|1200;1|Width|200")]
    public void A_Clear_Order_Gives_Its_Part_Its_Size_And_Its_Change(string text, string readings)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);
        var read = ClearOrder.Readings(text).Select(one => one.Box is { } box ? $"{one.Part}|{Invariant(box.X)} {Invariant(box.Y)} {Invariant(box.Z)}"
            : $"{one.Part}|{one.Size}|{Invariant(one.Next(100))}{(one.From is { } from ? $" from {Invariant(from)}" : string.Empty)}");
        var wanted = readings.Split(';');
        Assert.Empty(wanted.Except(read));
        Assert.All(read.Except(wanted), other => Assert.True(other.IndexOf('|', StringComparison.Ordinal) > wanted[0].IndexOf('|', StringComparison.Ordinal) + 4, other));
    }

    [Theory]
    [InlineData("")]
    [InlineData("63,2")]
    [InlineData("socle")]
    [InlineData("une boîte avec un couvercle qui coulisse")]
    [InlineData("socle un peu plus large de 5")]
    [InlineData("+ 5")]
    [InlineData("100 x 60")]
    [InlineData("largeur du socle / 2")]
    [InlineData("largeur du socle ÷ 2")]
    [InlineData("largeur du socle ^ 2")]
    [InlineData("largeur du socle < 50")]
    [InlineData("largeur du socle ~ 50")]
    [InlineData("largeur du socle ? 50")]
    [InlineData("largeur 5'")]
    [InlineData("width of socle 5''")]
    public void An_Other_Text_Is_No_Order(string text) => Assert.False(ClearOrder.Reads(text));

    // A comma before three digits is a thousand in English: the order then says two things, and the window asks.
    [Fact]
    public void An_English_Comma_Before_Three_Digits_Has_Two_Readings()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        Assert.Equal([1.2, 1200], ClearOrder.Readings("width 1,200").Select(one => one.To!.Value).Order());
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        Assert.Equal([1.2], ClearOrder.Readings("largeur 1,200").Select(one => one.To!.Value));
    }
}
