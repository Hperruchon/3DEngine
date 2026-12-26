using Client.App.Ui;

namespace Client.App.Tests;

// TASK-1689: a line of the window never breaks inside a number, or between a number and its unit. A character is one wide here.
public sealed class LineBreakTests
{
    [Theory]
    [InlineData("Calculé 59,3 A. Permis 3 A au plus.", 12, "Calculé|59,3_A.|Permis 3_A|au plus.")]
    [InlineData("Long. 12.5 mm de fil", 9, "Long.|12.5_mm|de fil")]
    [InlineData("Un texte, sans nombre", 5, "Un texte, sans nombre")]
    [InlineData("1,5 à 2 fois", 6, "1,5 à|2 fois")]
    public void A_Number_Stays_In_One_Line(string text, float room, string lines)
        => Assert.Equal(lines.Replace('|', '\n').Replace('_', '\u00a0'), Theme.Lines(text, room, part => part.Length));
}
