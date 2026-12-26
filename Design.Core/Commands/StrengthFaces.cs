using System.Text;
using System.Text.Json;
using Design.Core.Data;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Solid;
using Design.Values;

namespace Design.Core.Commands;

internal sealed record HeldFace(FaceTag Face, SupportKind Kind);

// ForceN is along the axes of the project. JointId is the joint whose force acts on the face, and ForceN is then 0.
internal sealed record ForceOnFace(FaceTag Face, Vector3D ForceN, Guid? JointId);

// ADR-0837 item 1 (row S8.10, TASK-1674): the reader of the held faces and of the forces of a question about a whole part. Each list is one JSON text. The reader refuses each member
// that it does not know, so no force is lost in silence.
//
//   held faces   {"face":{"featureId":"<id>","element":"cap"},"kind":"fixed"}      or "slides" (it can only push) or "pin" (a round face around a pin). A face can have "itemId"
//   forces       {"face":{...},"x":"0","y":"0","z":"-10"}                          in N, along the axes of the project, spread over the face
//                {"face":{...},"joint":"<id>"}                                     with a motion: the face where the force of the joint acts
internal sealed record StrengthFaces(IReadOnlyList<HeldFace> Held, IReadOnlyList<ForceOnFace> Forces, string? HeldText, string? ForcesText)
{
    private const int MaxBytes = 64 * 1024;
    private const double MostN = 1e6;

    private static readonly Dictionary<string, SupportKind> Kinds = new(StringComparer.Ordinal) { ["fixed"] = SupportKind.Fixed, ["slides"] = SupportKind.Laid, ["pin"] = SupportKind.Axis };

    private sealed class FaultException(string message) : Exception(message);

    // The two lists, or the reason of the refusal. An empty list is no list.
    public static (StrengthFaces? Faces, string? Fault) Read(string? held, string? forces, bool hasMotion)
    {
        try
        {
            var (heldFaces, heldText) = List(held, "The held faces", at => new HeldFace(Face(at, "kind"), Kind(at)));
            var (onFaces, forcesText) = List(forces, "The forces", at => Force(at, hasMotion));
            if (heldFaces.DistinctBy(one => one.Face).Count() < heldFaces.Count)
                throw new FaultException("The held faces: one face is there two times");
            if (onFaces.DistinctBy(one => one.JointId is { } joint ? (object)joint : one.Face).Count() < onFaces.Count)
                throw new FaultException("The forces: one face or one joint is there two times. Give the sum of the forces of a face");
            return (new(heldFaces, onFaces, heldText, forcesText), null);
        }
        catch (FaultException fault)
        {
            return (null, fault.Message);
        }
        // JsonElement gives the second exception for a text with one half of a surrogate pair.
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return (null, $"The held faces or the forces are not JSON, or one member is there two times. {error.Message}");
        }
    }

    private static (List<T> Items, string? Text) List<T>(string? text, string what, Func<JsonElement, T> one)
    {
        if (string.IsNullOrEmpty(text))
            return ([], null);
        if (Encoding.UTF8.GetByteCount(text) > MaxBytes || !EntryCodec.IsWellFormed(text))
            throw new FaultException($"{what}: the text has more than {MaxBytes} bytes, or it is not well-formed");
        using var parsed = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
        if (parsed.RootElement.ValueKind != JsonValueKind.Array || parsed.RootElement.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.Object))
            throw new FaultException($"{what}: this is not a JSON list of objects");
        var items = parsed.RootElement.EnumerateArray().Select(one).ToList();
        var canonical = new StringBuilder();
        DataSheetText.Canonical(parsed.RootElement, null, canonical);
        return (items, items.Count == 0 ? null : canonical.ToString());
    }

    private static ForceOnFace Force(JsonElement item, bool hasMotion)
    {
        if (!hasMotion)
            return item.TryGetProperty("joint", out _)
                ? throw new FaultException("A force of a joint needs a motion. Give 'motionId', or give x, y and z in N")
                : new(Face(item, "x", "y", "z"), new(Number(item, "x"), Number(item, "y"), Number(item, "z")), null);
        if (!item.TryGetProperty("joint", out _))
            throw new FaultException("A question with a motion takes its forces from the motion. Give 'joint' for a face, and no x, y or z");
        return new(Face(item, "joint"), default, Id(item, "joint"));
    }

    private static SupportKind Kind(JsonElement item) => Kinds.TryGetValue(Text(item, "kind"), out var kind) ? kind
        : throw new FaultException($"The kind '{Text(item, "kind")}' of a held face is not known. It is {string.Join(", ", Kinds.Keys)}");

    // The face of an item that has the other members and no more.
    private static FaceTag Face(JsonElement item, params string[] others)
    {
        Only(item, ["face", .. others]);
        if (!item.TryGetProperty("face", out var face) || face.ValueKind != JsonValueKind.Object)
            throw new FaultException("Each item needs its 'face', with 'featureId' and 'element'");
        Only(face, ["featureId", "element", "itemId"]);
        return new(Id(face, "featureId"), Text(face, "element"), face.TryGetProperty("itemId", out _) ? Id(face, "itemId") : null);
    }

    private static void Only(JsonElement item, string[] members)
    {
        if (item.EnumerateObject().Select(member => member.Name).FirstOrDefault(name => !members.Contains(name)) is { } other)
            throw new FaultException($"The member '{other}' is not known. The members here are {string.Join(", ", members)}");
    }

    private static string Text(JsonElement item, string name)
        => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
            : throw new FaultException($"The member '{name}' is absent, empty or not a text. A number is a text too, such as \"-12.5\"");

    // One form for each identifier, so two texts of one list are equal.
    private static Guid Id(JsonElement item, string name)
        => Text(item, name) is var text && Guid.TryParseExact(text, "D", out var id) && id.ToString() == text ? id
            : throw new FaultException($"The member '{name}' is '{text}', and it is not an identifier in small letters");

    private static double Number(JsonElement item, string name)
        => DecimalText.Read(Text(item, name)) is not null && MachineDrives.Number(Text(item, name), "1", "1") is var number && Math.Abs(number) <= MostN ? number
            : throw new FaultException($"The member '{name}' is '{Text(item, name)}', and it is not a number of N from -{MostN} to {MostN}");
}
