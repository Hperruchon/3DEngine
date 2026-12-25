using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0091 (the redesign, slice i, TASK-0292): the atlas of the interface holds Instrument Sans, the font of the interface,
// and JetBrains Mono, the font of a value. JetBrains Mono gives each character one width; Instrument Sans does not. Until
// TASK-0292 the atlas held the default bitmap font of Dear ImGui only.
[Collection(DearImGui.Collection)]
public sealed class FontTests
{
    [Fact]
    public void The_Atlas_Holds_The_Font_Of_The_Interface_And_The_Font_Of_A_Value()
    {
        using var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);

        // ADR-0117 item 1 (TASK-0342): a third font, Instrument Sans at the size of the name of a body. ADR-0175 item 4
        // (TASK-0420): a fourth font, Instrument Sans at the size of the text of a list. ADR-0601 and row B2.7
        // (TASK-0672): a fifth and a sixth font, for the bars and for their small words.
        Assert.Equal(6, ui.FontCount);
        var (wide, narrow, one, eight) = (ui.TextWidths("WWWWWWWWWW"), ui.TextWidths("iiiiiiiiii"), ui.TextWidths("1111111111"), ui.TextWidths("8888888888"));
        Assert.Equal(wide.Mono, narrow.Mono);
        Assert.Equal(one.Mono, eight.Mono);
        Assert.NotEqual(wide.Sans, narrow.Sans);
    }

    // ADR-0800 item 6 (row P0.277, TASK-1603): each font of the atlas has each character of the language files, and the characters
    // of French that Latin-1 does not have. Until TASK-1603 the atlas held Latin-1 only.
    [Fact]
    public void Each_Character_Of_The_Language_Files_Is_In_The_Atlas()
    {
        using var ui = new WindowUi(string.Empty, Design.Contracts.Document.Millimetre);
        var assembly = typeof(WindowTexts).Assembly;
        var files = assembly.GetManifestResourceNames().Where(name => name.StartsWith("Client.App.Texts.", StringComparison.Ordinal)).ToList();
        Assert.Equal(["Client.App.Texts.en.json", "Client.App.Texts.fr.json"], files.Order(StringComparer.Ordinal));

        var characters = files.SelectMany(name => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(assembly.GetManifestResourceStream(name)!)!.Values)
            .SelectMany(text => text).Concat("àâäçéèêëîïôöùûüÿœŒÀÂÇÉÈÊËÎÏÔÙÛÜ«»’…·°\u00a0").Distinct();
        Assert.DoesNotContain(characters, character => !HasGlyph(character));
        Assert.False(HasGlyph('ж'));
    }

    internal static unsafe bool HasGlyph(char character)
    {
        var fonts = Theme.BarFont.ContainerAtlas.Fonts;
        return fonts.Size > 0 && Enumerable.Range(0, fonts.Size).All(font => fonts[font].FindGlyphNoFallback(character).NativePtr != null);
    }

    // ADR-0800 items 3 and 5: French for a system in a language with no file, and the key itself for a key with no text.
    [Theory]
    [InlineData("fr-FR", "Cette pièce n’a pas de fichier")]
    [InlineData("fr-CA", "Cette pièce n’a pas de fichier")]
    [InlineData("en-GB", "This part has no file")]
    [InlineData("de-DE", "Cette pièce n’a pas de fichier")]
    [InlineData("", "Cette pièce n’a pas de fichier")]
    public void The_Window_Has_The_Language_Of_The_System_Or_French(string culture, string title)
    {
        var texts = WindowTexts.Of(System.Globalization.CultureInfo.GetCultureInfo(culture));

        Assert.Equal(title, texts.Get("unsaved.title"));
        Assert.Equal("no.text", texts.Get("no.text"));
    }
}
