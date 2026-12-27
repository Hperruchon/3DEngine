using System.Text;
using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Contracts.Sizes;
using Design.Core.Persistence;
using Design.Core.Sketch;
using Design.Values;

namespace Design.Core.Sizes;

// ADR-0878 (row B17.4, TASK-1739): the named sizes of a Document and the links of the steps, with the value of each formula. A value is
// calculated at each read and never stored. While an entry of a log applies, nothing here refuses: the entry was accepted one time.
internal sealed partial class SizeTable
{
    public const int MaximumSizes = 200;
    public const int MaximumLinks = 1000;
    private const int MaximumName = 32;
    private static readonly string[] Reserved = ["min", "max", "pi", "sqrt"];

    private readonly Dictionary<Guid, NamedSizeRecord> _byId;
    private readonly Dictionary<string, NamedSizeRecord> _byName = new(StringComparer.OrdinalIgnoreCase);

    private SizeTable(IEnumerable<NamedSizeRecord> sizes, IReadOnlyList<SizeLinkRecord> links)
    {
        _byId = sizes.ToDictionary(size => size.Id);
        foreach (var size in Sizes)
            _byName.TryAdd(size.Name.Normalize(NormalizationForm.FormC), size);
        Links = links;
    }

    // In a fixed order, so a message names the users in the same order each time.
    public IReadOnlyList<NamedSizeRecord> Sizes => [.. _byId.Values.OrderBy(size => size.Name, StringComparer.Ordinal).ThenBy(size => size.Id)];

    public IReadOnlyList<SizeLinkRecord> Links { get; }

    // True while an entry of a log applies.
    public static bool Replays => SketchResults.ApplyingEntry.Value;

    public static SizeTable Of(Document document) => new(
        ((IDocumentView)document).Records<NamedSizeRecord>(),
        [.. ((IDocumentView)document).Records<SizeLinkRecord>().OrderBy(link => link.TargetId).ThenBy(link => link.Field, StringComparer.Ordinal)]);

    public NamedSizeRecord? Size(Guid id) => _byId.GetValueOrDefault(id);

    public SizeTable With(NamedSizeRecord size) => new(_byId.Values.Where(one => one.Id != size.Id).Append(size), Links);

    public SizeTable Without(Guid id) => new(_byId.Values.Where(one => one.Id != id), Links);

    public SizeResult Read(string formula, SizeKind kind) => SizeFormula.Read(formula, kind, decimalComma: false, Find);

    public SizeResult Read(NamedSizeRecord size) => Read(size.Formula, KindOf(size.Kind)!.Value);

    public static SizeKind? KindOf(string kind) => kind switch { "length" => SizeKind.Length, "number" => SizeKind.Number, _ => null };

    // The formula with the names of the sizes in place of their ids.
    public string Shown(string formula) => IdToken().Replace(formula, token => Find(token.Value)?.Name ?? token.Value);

    // The name of a user in a message: a size by its name, a link by its field and its step.
    public static string Label(SizeLinkRecord link) => $"{link.Field} of {link.TargetId}";

    public static bool Uses(string formula, Guid id) => formula.Contains(Token(id), StringComparison.OrdinalIgnoreCase);

    public static string Token(Guid id) => $"{{{id}}}";

    public ErrorDetail? NameFault(string name, Guid self)
    {
        if (!NameForm().IsMatch(name) || name.Normalize(NormalizationForm.FormC) is not { Length: <= MaximumName } form)
            return new(DiagnosticCodes.NamedSizeName,
                $"The name '{name}' is refused. A name starts with a letter, then has letters, digits and '_', and at most {MaximumName} characters.");
        if (Reserved.Contains(form, StringComparer.OrdinalIgnoreCase))
            return new(DiagnosticCodes.NamedSizeName, $"The name '{name}' is a word of the formulas. Use another name.");
        return _byName.TryGetValue(form, out var other) && other.Id != self
            ? new(DiagnosticCodes.NamedSizeName, $"The size '{other.Name}' has this name already. Capitals make no difference.")
            : null;
    }

    public static ErrorDetail NotFound(Guid id) => new(DiagnosticCodes.NamedSizeNotFound, $"The Document has no named size {id}.");

    public static ErrorDetail Error(SizeFault fault, string? user = null)
        => new(fault.Code, user is null ? fault.Message : $"{user}: {fault.Message}");

    // E-NAMEDSIZE-LINKED (SIZE-9): a command that sets a field with a formula must send the value of the formula.
    public static ErrorDetail? Linked(Command command, ICommandEncoder encoder, Document document)
    {
        // A project with no formula does not pay for the reading of the fields.
        if (Replays || !((IDocumentView)document).Records<SizeLinkRecord>().Any())
            return null;
        var fields = encoder.Encode(command);
        if (SizeFields.TargetOf(command.Name, fields) is not { } target)
            return null;
        var table = Of(document);
        var links = table.Links.Where(link => link.TargetId == target).ToList();
        if (links.Count == 0)
            return null;

        var now = SizeFields.Of(document, target);
        foreach (var link in links)
        {
            // A field that the step does not use now has no kind here: its link waits and refuses nothing.
            if (now?.TryGetValue(link.Field, out var field) != true)
                continue;
            var wanted = table.Read(link.Formula, field.Kind).Value;
            if (wanted is null || !Same(SizeFields.Number(fields.GetValueOrDefault(link.Field)), wanted.Value))
                return new(DiagnosticCodes.NamedSizeLinked,
                    $"The field '{link.Field}' has the formula '{table.Shown(link.Formula)}', and its value is {(wanted is null ? "unknown" : Text(wanted.Value))}. "
                    + "Send this value, change the named size, or remove the formula first with SetSizeFormula.");
        }

        return null;
    }

    public static bool Same(double? sent, double wanted)
        => sent is { } number && BitConverter.DoubleToInt64Bits(number) == BitConverter.DoubleToInt64Bits(wanted);

    public static string Text(double value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    private NamedSize? Find(string word)
    {
        var size = word.StartsWith('{')
            ? Guid.TryParse(word.AsSpan(1, word.Length - 2), out var id) ? Size(id) : null
            : _byName.GetValueOrDefault(word.Normalize(NormalizationForm.FormC));
        return size is null ? null : new NamedSize(size.Id.ToString(), size.Name, size.Formula, KindOf(size.Kind)!.Value);
    }

    [GeneratedRegex(@"\{[^{}]*\}")]
    private static partial Regex IdToken();

    [GeneratedRegex(@"^\p{L}[\p{L}\p{M}\p{Nd}_]*\z")]
    private static partial Regex NameForm();
}
