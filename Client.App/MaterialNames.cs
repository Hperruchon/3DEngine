
namespace Client.App;

// The sheets of the library are copied into the projects, so their names do not change: the window has its own name of each.
internal static class MaterialNames
{
    // A sheet that a person made keeps his name, also with the key of a sheet of the library.
    public static string Of(string key, string name, string? libraryName)
        => name == libraryName && Text(key) is { } text ? WindowTexts.Say(text) : name;

    internal static string? Text(string key) => key switch
    {
        "304" => "material.name.m-304",
        "316l" => "material.name.m-316l",
        "42crmo4-qt" => "material.name.m-42crmo4-qt",
        "5754-h22" => "material.name.m-5754-h22",
        "6060-t66" => "material.name.m-6060-t66",
        "6082-t6" => "material.name.m-6082-t6",
        "7075-t6" => "material.name.m-7075-t6",
        "abs-polylite" => "material.name.m-abs-polylite",
        "asa-polymaker" => "material.name.m-asa-polymaker",
        "birch-plywood-18" => "material.name.m-birch-plywood-18",
        "c24" => "material.name.m-c24",
        "c45-n" => "material.name.m-c45-n",
        "cu-etp-r240" => "material.name.m-cu-etp-r240",
        "cuzn39pb3-r430" => "material.name.m-cuzn39pb3-r430",
        "mdf-18" => "material.name.m-mdf-18",
        "other" => "material.name.m-other",
        "pa6-cf-fiberon" => "material.name.m-pa6-cf-fiberon",
        "pa6-tecamid" => "material.name.m-pa6-tecamid",
        "pc-polymax" => "material.name.m-pc-polymax",
        "pc-tecanat" => "material.name.m-pc-tecanat",
        "pe-hd-simona" => "material.name.m-pe-hd-simona",
        "petg-basic" => "material.name.m-petg-basic",
        "petg-cf-fiberon" => "material.name.m-petg-cf-fiberon",
        "petg-hf" => "material.name.m-petg-hf",
        "pla-basic" => "material.name.m-pla-basic",
        "pla-pro-polylite" => "material.name.m-pla-pro-polylite",
        "pmma-plexiglas-gs" => "material.name.m-pmma-plexiglas-gs",
        "pom-c-tecaform" => "material.name.m-pom-c-tecaform",
        "s235jr" => "material.name.m-s235jr",
        "s355jr" => "material.name.m-s355jr",
        "ti-6al-4v" => "material.name.m-ti-6al-4v",
        "tpu-95a-polyflex" => "material.name.m-tpu-95a-polyflex",
        _ => null,
    };
}
