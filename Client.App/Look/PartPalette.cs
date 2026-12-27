using System.Numerics;

namespace Client.App.Look;

// Row B18.3, cases COL-7 and COL-8: the seven ready colours, and the view « Couleurs », which gives one of them to each part.
// The view is a state of the window: the project does not know it.
internal sealed class PartPalette
{
    // The names are keys of texts. Each two colours stay apart for a person who does not see red or green well.
    public static readonly (string Name, string Colour)[] Colours =
    [
        ("colour.blue", "#4f7fe8"), ("colour.yellow", "#f0d53c"), ("colour.olive", "#5f6f3a"), ("colour.pink", "#f0a8d0"),
        ("colour.white", "#eceff2"), ("colour.brown", "#b98a5e"), ("colour.plum", "#c65a9e"),
    ];

    private static readonly Vector4[] Fills = [.. Colours.Select(ready => ShownColour.Fill(ready.Colour))];

    private readonly Dictionary<string, int> _numbers = new(StringComparer.Ordinal);

    public bool Shown { get; set; }

    // Each frame, also while the view is off: a part keeps its number until it leaves the project, and a new part takes the lowest free one.
    public void Follow(IEnumerable<Guid> parts)
    {
        var live = parts.Select(part => part.ToString()).ToList();
        foreach (var gone in _numbers.Keys.Except(live).ToList())
            _numbers.Remove(gone);
        foreach (var part in live.Where(part => !_numbers.ContainsKey(part)))
            _numbers[part] = Enumerable.Range(0, _numbers.Count + 1).First(number => !_numbers.ContainsValue(number));
    }

    // The colour of the part of the mesh in the view.
    // shortcut: part 8 has the colour of part 1, until the textures of row B18.4.
    public Vector4? Fill(string meshId) => _numbers.TryGetValue(meshId, out var number) ? Fills[number % Fills.Length] : null;
}
