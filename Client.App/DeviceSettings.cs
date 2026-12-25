using System.Text.Json;
using System.Text.Json.Nodes;
using Client.App.Ui;

namespace Client.App;

// ADR-0601 item 4 (row B2.3, TASK-1202): the settings of this device, one JSON file of its local application data, and never a part of a
// project (ADR-0007). A field that this version does not know stays in the file. A read or a write that fails stops nothing: the window
// then has its first settings.
internal sealed class DeviceSettings(string file)
{
    public const string FileName = "settings.json";

    private const string Card = "answerCard";

    // The place of the answer card, and true for a folded card.
    public (AnswerPlace Place, bool Folded) AnswerCard
    {
        get
        {
            try
            {
                return Read()[Card] is JsonObject card && Enum.TryParse<AnswerPlace>((string?)card["place"], out var place) && Enum.IsDefined(place)
                    ? (place, (bool?)card["folded"] ?? false)
                    : default;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                return default;
            }
        }

        set
        {
            var all = Read();
            all[Card] = new JsonObject { ["place"] = value.Place.ToString(), ["folded"] = value.Folded };
            try
            {
                if (Path.GetDirectoryName(file) is { Length: > 0 } folder)
                    Directory.CreateDirectory(folder);
                File.WriteAllText(file + ".new", all.ToJsonString());
                File.Move(file + ".new", file, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The file keeps its old settings.
            }
        }
    }

    private JsonObject Read()
    {
        try
        {
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject all ? all : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }
}
