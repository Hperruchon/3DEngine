namespace Design.Values.Library;

// The data sheets that come with the app (ADR-0604 item 9, row B5.4). Each one is a file <family>/<key>.json of this folder, embedded in the
// assembly. This class gives the text only: Design.Core reads it with the reader of the sheets of a project, and a project keeps its own copy.
public static class SheetLibrary
{
    // The families in alphabetical order, then the keys. SheetLibraryTests compares this list with the files.
    private static readonly string[] Names =
    [
        "component/as5600-adafruit", "component/atof-2a", "component/atof-3a", "component/atof-5a", "component/bus-servo-adapter-a", "component/d2f-01l",
        "component/fuse-holder-fhac0001", "component/nimh-5aa-pololu-2223", "component/pico-h", "component/regulator-5v-d24v50f5", "component/sts3215-12v",
        "component/sts3215-7v4", "component/sts3215-c046", "component/supply-12v-gst25e12", "component/supply-5v-gst25e05", "component/tb6612fng-pololu-713",
        "component/wire-silicone-awg20", "component/xl330-m288", "component/xt30u",
        "fastener/insert-albany-county", "fastener/insert-ruthex-rx", "fastener/iso-10642", "fastener/iso-273", "fastener/iso-4017", "fastener/iso-4032",
        "fastener/iso-4762", "fastener/iso-7089", "fastener/iso-7380-1", "fastener/thread-forming-tx",
        "material/6082-t6", "material/c24", "material/other", "material/petg-basic", "material/petg-hf", "material/pla-basic", "material/s235jr",
        "process/bought", "process/common-machining", "process/desktop-print", "process/measured-print", "process/other-process",
        "process/precise-machining", "spring/other-spring", "surface-pair/petg+petg", "surface-pair/petg+steel", "surface-pair/pla+pla", "surface-pair/pla+steel", "tool/iso-2936", "transmission/other-transmission",
    ];

    // A file has other line ends on another system, and the text goes into the log, so the text has one form here.
    public static IReadOnlyList<string> Texts() => [.. Names.Select(name =>
    {
        using var stream = typeof(SheetLibrary).Assembly.GetManifestResourceStream(name + ".json")
            ?? throw new InvalidOperationException($"The library has no sheet '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    })];
}
