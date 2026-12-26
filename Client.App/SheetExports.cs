using Design.Contracts;
using Design.Core;
using Design.Core.Export;
using Design.Core.Queries;

namespace Client.App;

// ADR-0170 item 1 (phase R30d, TASK-0412): the three files of a sheet, PDF first.
internal enum SheetFormat
{
    Pdf,
    Svg,
    Dxf,

    // Row S5.16 (TASK-0832): the table of the wires. A sheet has no such file.
    Csv,
}

// ADR-0170 (phase R30d, TASK-0412): the export of a sheet from the window. The window asks the save dialog of the system for a
// path, reads the file of the sheet from the Document with the code of the HTTP route and of the command line of the engine,
// and writes it through SDL off the frame thread. The file of the project does not change.
internal static class SheetExports
{
    // ADR-0170 item 1: the formats in the order of the page: PDF, SVG and DXF.
    public static readonly IReadOnlyList<SheetFormat> Formats = [SheetFormat.Pdf, SheetFormat.Svg, SheetFormat.Dxf];

    // Row S5.16: the files of « Notice de câblage ».
    public static readonly IReadOnlyList<SheetFormat> NoticeFormats = [SheetFormat.Pdf, SheetFormat.Svg, SheetFormat.Csv];

    // The word of a format on a button: "PDF", "SVG" or "DXF".
    public static string Label(SheetFormat format) => format.ToString().ToUpperInvariant();

    // The filter of the save dialog of a format.
    public static (string Name, string Pattern) Filter(SheetFormat format) => format switch
    {
        SheetFormat.Pdf => (WindowTexts.Say("sheet.filter-pdf"), "pdf"),
        SheetFormat.Svg => (WindowTexts.Say("sheet.filter-svg"), "svg"),
        SheetFormat.Dxf => (WindowTexts.Say("sheet.filter-dxf"), "dxf"),
        SheetFormat.Csv => (WindowTexts.Say("wiring.notice.filter-csv"), PictureExport.TableExtension),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "A format is PDF, SVG, DXF or CSV."),
    };

    // ADR-0170 item 2: the purpose of the save dialog of each format, so a late result of another dialog never writes a sheet.
    public static DialogPurpose Purpose(SheetFormat format) => format switch
    {
        SheetFormat.Pdf => DialogPurpose.ExportPdf,
        SheetFormat.Svg => DialogPurpose.ExportSvg,
        SheetFormat.Dxf => DialogPurpose.ExportDxf,
        SheetFormat.Csv => DialogPurpose.ExportCsv,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "A format is PDF, SVG, DXF or CSV."),
    };

    public static SheetFormat? FormatOf(DialogPurpose purpose) => purpose switch
    {
        DialogPurpose.ExportPdf => SheetFormat.Pdf,
        DialogPurpose.ExportSvg => SheetFormat.Svg,
        DialogPurpose.ExportDxf => SheetFormat.Dxf,
        DialogPurpose.ExportCsv => SheetFormat.Csv,
        _ => null,
    };

    // ADR-0170 item 2: the save dialog starts at "<project> <sheet>.<format>" beside the file of the project, or where the system
    // chooses for a document with no file. A character that a file name does not permit becomes "_".
    public static string? Location(string? project, string sheet, SheetFormat format)
    {
        if (project is null || Path.GetDirectoryName(project) is not { } folder)
            return null;
        var name = $"{Path.GetFileNameWithoutExtension(project)} {sheet}";
        var invalid = Path.GetInvalidFileNameChars().Concat(['/', '\\', ':', '*', '?', '"', '<', '>', '|']).ToHashSet();
        name = new string([.. name.Select(ch => invalid.Contains(ch) || char.IsControl(ch) ? '_' : ch)]);
        return Path.Combine(folder, $"{name}.{Filter(format).Pattern}");
    }

    // ADR-0170 item 3: the file of the sheet at the path, with the extension of the format when the dialog left it out; a content
    // URI of Android keeps its name. Save writes the bytes and gives null, or the reason of a failure. The text says what
    // happened, with each body that gives no lines.
    public static string Write(DocumentSession session, Guid sheet, SheetFormat format, string path, Func<string, byte[], string?> save)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(save);
        var (content, skipped, error, name, bodies) = session.Read((document, _) =>
        {
            var file = format switch
            {
                SheetFormat.Pdf => PdfExport.Write(document, sheet),
                SheetFormat.Svg => SvgExport.Write(document, sheet),
                _ => DxfExport.Write(document, sheet),
            };
            return (file.Content, file.Skipped, file.Error, document.Sheets.FirstOrDefault(live => live.Id == sheet)?.Name, document.Bodies.ToDictionary(body => body.Handle.Id, body => body.Name));
        }).GetAwaiter().GetResult();
        if (error is not null)
            return ReasonTexts.Line(error);

        var target = Target(path, format);
        if (save(target, content!) is { } failure)
            return ReasonTexts.Line(DiagnosticCodes.ExportWriteFailed, failure);
        var text = FileName(target) is { } file
            ? WindowTexts.Say("sheet.exported", name, Label(format), file, content!.Length)
            : WindowTexts.Say("sheet.exported-unnamed", name, Label(format), content!.Length);
        return skipped.Count == 0 ? text : $"{text} {string.Join(" ", skipped.Select(body => WindowTexts.Say("lines.no-lines", bodies.GetValueOrDefault(body.Body) ?? WindowTexts.Say("body.unnamed-first"), body.Reason)))}";
    }

    // Row S5.16 (TASK-0832): « Notice de câblage » goes the same way as a sheet.
    public static string WriteNotice(DocumentSession session, SheetFormat format, string path, Func<string, byte[], string?> save)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(save);
        if (session.Query<WiringStepsInfo>(new GetWiringStepsQuery()).GetAwaiter().GetResult() is not { Result: { Steps.Count: > 0 } info })
            return WindowTexts.Say("wiring.notice.none");
        var target = Target(path, format);
        if (save(target, WiringNotice.File(info, format)) is { } failure)
            return ReasonTexts.Line(DiagnosticCodes.ExportWriteFailed, failure);
        return FileName(target) is { } file ? WindowTexts.Say("wiring.notice.exported", file) : WindowTexts.Say("wiring.notice.exported-unnamed");
    }

    private static string Target(string path, SheetFormat format)
        => path.StartsWith("content://", StringComparison.OrdinalIgnoreCase) ? path : ProjectFiles.WithExtension(path, "." + Filter(format).Pattern);

    // Finding V209 of the codebase review of 2026-11-18 (b) (TASK-0416): the name of the file for the text of an export. A content
    // URI of Android ends in an encoded document identifier, as "primary%3ADocuments%2Fplate.pdf"; its decoded last segment is
    // "primary:Documents/plate.pdf", and the name is the part after the last "/" or ":". Until TASK-0416 the text gave the
    // encoded segment.
    // Finding V216 of the codebase review of 2026-11-20 (TASK-0426): null when the decoded identifier has no "/" and its name has
    // no extension, as "msf:1000018" of the folder Downloads, which is a number and not the name of a file. Until TASK-0426 the
    // text named the file "1000018".
    public static string? FileName(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!target.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            return Path.GetFileName(target);
        var segment = target[(target.LastIndexOf('/') + 1)..];
        var decoded = Uri.UnescapeDataString(segment);
        var name = decoded[(decoded.LastIndexOfAny(['/', ':']) + 1)..];
        return decoded.Contains('/', StringComparison.Ordinal) || Path.HasExtension(name) ? name : null;
    }
}
