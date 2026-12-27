using System.Buffers;
using Design.Contracts;
using Design.Contracts.Look;
using Design.Core.Data;

namespace Design.Core.Commands;

// ADR-0874 (row B18.1, TASK-1734): the look of a body.
internal static class LookResults
{
    public const string Own = "own", OfSource = "source", OfMaterial = "material", Usual = "usual";

    private static readonly SearchValues<char> Digits = SearchValues.Create("0123456789abcdefABCDEF");

    // The colour in small letters, or null for a text that is no colour.
    public static string? Colour(string text)
        => text.Length == 7 && text[0] == '#' && !text.AsSpan(1).ContainsAnyExcept(Digits) ? text.ToLowerInvariant() : null;

    // The record of a live body, or the record of its source for an instance that has none.
    public static (LookRecord? Look, string From) Of(Document document, BodyRecord body)
    {
        if (Find(document, body) is { } own)
            return (own, Own);
        return MakingResults.SourceOf(document, body) is { } giver && Find(document, giver) is { } shared ? (shared, OfSource) : (null, Usual);
    }

    // What the picture shows. The colour of the material is only for a body with no look: a look with a texture alone has the usual colour.
    public static (string? Colour, string? Texture, string From) Shown(Document document, BodyRecord body)
    {
        var (look, from) = Of(document, body);
        if (look is null && MakingResults.Of(document, body).Making?.MaterialId is { } material
            && DataSheetResults.Find(document, material) is { } sheet && DataValues.InEffect(sheet).FirstOrDefault(value => value.Key == "colour")?.Text is { } text && Colour(text) is { } colour)
            return (colour, null, OfMaterial);
        return (look?.Colour, look?.Texture, from);
    }

    public static LookRecord? Find(Document document, BodyRecord body) => (LookRecord?)document.FindRecord(typeof(LookRecord), MakingResults.OriginOf(body));
}
