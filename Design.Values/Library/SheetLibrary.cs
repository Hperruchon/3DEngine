namespace Design.Values.Library;

// The data sheets that come with the app (ADR-0604 item 9, row B5.4). Each one is a file <family>/<key>.json of this folder, embedded in the
// assembly. This class gives the text only: Design.Core reads it with the reader of the sheets of a project, and a project keeps its own copy.
public static class SheetLibrary
{
    // The families in alphabetical order, then the keys. SheetLibraryTests compares this list with the files.
    private static readonly string[] Names = ["material/other", "material/pla-basic", "surface-pair/pla+pla"];

    // A file has other line ends on another system, and the text goes into the log, so the text has one form here.
    public static IReadOnlyList<string> Texts() => [.. Names.Select(name =>
    {
        using var stream = typeof(SheetLibrary).Assembly.GetManifestResourceStream(name + ".json")
            ?? throw new InvalidOperationException($"The library has no sheet '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    })];
}
