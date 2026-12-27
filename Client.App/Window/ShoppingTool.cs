using System.Numerics;
using Design.Core.Queries;

namespace Client.App.Ui;

// ADR-0889: the page « Liste à acheter ». It never says that the list is complete.
internal sealed class ShoppingTool(WindowTexts texts)
{
    private bool _failed;

    public ToolLines Column { get; } = new(texts, "Shopping");

    public bool Open { get; private set; }

    // Null while the project is read.
    public IReadOnlyList<ShoppingLine>? Lines { get; private set; }

    public ToolLines.Sheet? Shown { get; private set; }

    public void Toggle()
    {
        if (Open)
            Close();
        else
            Open = true;
    }

    public void Close()
    {
        Open = false;
        Column.Close();
    }

    public void Show(IReadOnlyList<ShoppingLine>? lines, bool failed) => (Lines, _failed) = (lines, failed);

    public void Draw(BarsState bars, float head, float under, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        IReadOnlyList<ToolLines.Row> rows = Lines switch
        {
            null => [new(null, texts.Get(_failed ? "shopping.failed" : "making.running"), Whole: true)],
            [] => [new(null, texts.Get("shopping.empty"), Whole: true)],
            var lines => [.. lines.Select(line => new ToolLines.Row(null, Text(line), Under(line), line.Count.ToString(System.Globalization.CultureInfo.InvariantCulture))),
                new(null, texts.Get("shopping.limit"), Whole: true)],
        };
        Shown = new("shopping", texts.Get("tool.shopping"), null, rows,
            Lines is { Count: > 0 } ready ? (texts.Get("shopping.write"), () => actions.Add(new ExportShoppingAction(Table(ready)))) : null);
        if (Column.Draw(Shown, bars, head, under, items))
            Close();
    }

    private string Text(ShoppingLine line)
        => line.State == ShoppingLine.Missing
            ? WindowTexts.Say(line.Count == 1 ? "shopping.missing.one" : "shopping.missing.many", line.Count, line.Size)
            : string.Join(' ', new[] { Kind(line), line.Size, line.Length is { } length ? $"x {CsvTable.Number(length)}" : null }.OfType<string>());

    private string? Under(ShoppingLine line)
        => string.Join(" · ", new[] { line.Name ?? line.Key, line.State == ShoppingLine.Unknown ? texts.Get("shopping.state.unknown") : null }.OfType<string>()) is { Length: > 0 } text ? text : null;

    private string Kind(ShoppingLine line) => texts.Get(line.Kind switch
    {
        "screw" => "shopping.kind.screw",
        "nut" => "shopping.kind.nut",
        "washer" => "shopping.kind.washer",
        "insert" => "shopping.kind.insert",
        "pin" => "shopping.kind.pin",
        "bearing" => "shopping.kind.bearing",
        _ => "shopping.kind.part",
    });

    private byte[] Table(IReadOnlyList<ShoppingLine> lines) => CsvTable.Bytes(
    [
        [texts.Get("shopping.column.kind"), texts.Get("shopping.column.name"), texts.Get("shopping.column.size"), texts.Get("shopping.column.length"), texts.Get("shopping.column.count"), texts.Get("shopping.column.state")],
        .. lines.Select(line => new[]
        {
            Kind(line), line.Name ?? line.Key, line.Size, line.Length is { } length ? CsvTable.Number(length) : null, CsvTable.Number(line.Count),
            texts.Get(line.State switch { ShoppingLine.Listed => "shopping.state.listed", ShoppingLine.Missing => "shopping.state.missing", _ => "shopping.state.unknown" }),
        }),
    ]);
}
