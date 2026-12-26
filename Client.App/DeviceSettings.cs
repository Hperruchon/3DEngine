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

    // Row B7.7 (TASK-0687): the list of the files that this device made is beside the settings.
    public string MadeFile => Path.Combine(Path.GetDirectoryName(file) ?? string.Empty, MadeList.FileName);

    private const string Card = "answerCard";
    private const string Lists = "openLists";
    private const string Choices = "choices";
    private const string Wiring = "wiringDone";

    // The file stays small: the oldest pages leave.
    private const int MostWiring = 2000;

    // The place of the answer card, and true for a folded card.
    public (AnswerPlace Place, bool Folded) AnswerCard
    {
        get
        {
            try
            {
                return Read()?[Card] is JsonObject card && Enum.TryParse<AnswerPlace>((string?)card["place"], out var place) && Enum.IsDefined(place)
                    ? (place, (bool?)card["folded"] ?? false)
                    : default;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException or ArgumentException)
            {
                return default;
            }
        }

        set
        {
            Write(Card, new JsonObject { ["place"] = value.Place.ToString(), ["folded"] = value.Folded });
        }
    }

    // Row B2.7 (TASK-0672, screens.md 2.1): the lists that the person left open. A device with no setting opens the parts of
    // « Fabriquer » and the checks of « Vérifier », and no list elsewhere.
    public OpenLists OpenLists
    {
        get
        {
            try
            {
                return Read()?[Lists] is JsonObject lists
                    ? new((bool?)lists["parts"] ?? false, (bool?)lists["make"] ?? true, (bool?)lists["checks"] ?? true)
                    : new(false, true, true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                return new(false, true, true);
            }
        }

        set => Write(Lists, new JsonObject { ["parts"] = value.Parts, ["make"] = value.Make, ["checks"] = value.Checks });
    }

    // Row B2.8 (TASK-0673): a device with no setting has the bar and the ring, and a pull goes through a contact.
    public WindowChoices WindowChoices
    {
        get
        {
            try
            {
                return Read()?[Choices] is JsonObject choices
                    ? new((bool?)choices["ringOnly"] ?? false, (bool?)choices["stopAtContact"] ?? false, (bool?)choices["faster"] ?? false)
                    : default;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                return default;
            }
        }

        set => Write(Choices, new JsonObject { ["ringOnly"] = value.RingOnly, ["stopAtContact"] = value.StopAtContact, ["faster"] = value.Faster });
    }

    // Row S5.16 (TASK-0832): the pages of « Notice de câblage » that are « Fait », the oldest first.
    public IReadOnlyList<string> WiringDone
    {
        get
        {
            try
            {
                return Read()?[Wiring] is JsonArray pages ? [.. pages.Select(page => page?.GetValue<string>()).OfType<string>()] : [];
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                return [];
            }
        }

        set => Write(Wiring, new JsonArray([.. value.TakeLast(MostWiring).Select(page => (JsonNode)page)]));
    }

    private void Write(string name, JsonNode value)
    {
        // A file that does not open now keeps its settings.
        if (Read() is not { } all)
            return;
        all[name] = value;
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

    // The settings, none for a file that is absent or that is not correct JSON, or null for a file that does not open.
    private JsonObject? Read()
    {
        try
        {
            // The count reads the names, and a name that comes two times fails here.
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject { Count: > 0 } all ? all : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            return [];
        }
    }
}
