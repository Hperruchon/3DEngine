using System.Text;
using Design.Core.Hosting;

namespace Design.Cli;

// Per ADR-0016: the command list and each example come from the handler
// declarations, not from a list that a person keeps by hand. A new command
// therefore changes no file in Design.Cli.
internal static class Usage
{
    private const string Header =
"""
Usage:
  design apply <command-name> [--file <document.3de>] [--kind part|assembly] [--folder <path>] [--param k=v ...]
                                                  Apply a command, print CommandResult JSON.
  design query <query-name> [--file <document.3de>] [--kind part|assembly] [--folder <path>] [--param k=v ...]
                                                  Run a query, print QueryResult JSON.
  design asset put <file> [--folder <path>]       Put a file into the store of the assets, print its name.
  design asset get <name> <file> [--folder <path>]  Write an asset of the store to a file.
  design export stl <document.3de> <file.stl> [--folder <path>]
                                                  Write the live bodies of a document file as one STL file.
  design export step <document.3de> <file.step> [--folder <path>]
                                                  Write the live bodies of a document file as one STEP file.
  design export svg <document.3de> <file.svg> --sheet <id> [--folder <path>]
                                                  Write one sheet of a document file as one SVG file.
  design export dxf <document.3de> <file.dxf> --sheet <id> [--folder <path>]
                                                  Write one sheet of a document file as one DXF file.
  design export pdf <document.3de> <file.pdf> --sheet <id> [--folder <path>]
                                                  Write one sheet of a document file as one PDF file.
  design export print <document.3de> <folder> [--folder <path>]
                                                  Write each body to print of a document file as one STL file.
  design export make <document.3de> <folder> [--folder <path>] [--language fr|en]
                                                  Write the files to make the parts: the STL of each part as it is printed, its STEP and the sheet.
  design export urdf <document.3de> <folder> [--folder <path>]
                                                  Write the joints of a document file as robot.urdf and meshes/*.stl.
  design help                                     Print this usage.

Use --param k=@path to read the value from a UTF-8 file. The text can have up to 65536 bytes.
The reader skips an optional UTF-8 byte order mark and keeps all spaces and line endings.
For a literal value that starts with @, add one @. For example, --param k=@@name gives @name.

With --file, apply opens the document file, applies the command and writes it to the file, so the next
apply builds on it and a query finds its bodies. A file that does not exist becomes a new document, a part
or an assembly with --kind assembly; when the command does not apply, the new file is deleted. With
--file, query reads the file and does not change it. A warning of the file goes to the error output.
With no --file, each invocation builds a fresh in-memory engine, with no persistence between
invocations. Its document is a part, or an assembly with --kind assembly. The store of the assets is outside the engine, in
<local application data>/3DEngine/assets unless --folder names another. Each command reads the
store that its --folder names, also for the import of an STL file.

Exit codes:
  0  Applied
  1  Rejected or Cancelled (commands), query rejected, asset refused, or export failed
  2  Invalid usage
  3  The native geometry backend did not load (E-GEOM-BACKEND-INIT)

""";

    public static string Text => Build();

    private static string Build()
    {
        var commands = HandlerCatalog.CommandHandlers();
        var queries = HandlerCatalog.QueryHandlers();

        var sb = new StringBuilder(Header);

        sb.Append("Registered commands: ")
          .AppendJoin(", ", commands.Select(h => h.CommandName))
          .AppendLine();
        sb.Append("Registered queries:  ")
          .AppendJoin(", ", queries.Select(h => h.QueryName))
          .AppendLine();

        sb.AppendLine().AppendLine("Examples:");
        foreach (var handler in commands)
            sb.Append("  design apply ").AppendLine(Example(handler.CommandName, handler.Parameters));
        foreach (var handler in queries)
            sb.Append("  design query ").AppendLine(Example(handler.QueryName, handler.Parameters));

        sb.AppendLine();
        return sb.ToString();
    }

    private static string Example(
        string name,
        IReadOnlyDictionary<string, Contracts.Schema.FieldSchema> parameters)
    {
        var sb = new StringBuilder(name);
        foreach (var (field, schema) in parameters)
            sb.Append(" --param ").Append(field).Append('=').Append(Placeholder(schema.Type));
        return sb.ToString();
    }

    private static string Placeholder(string type) => type switch
    {
        "number" => "<number>",
        "integer" => "<integer>",
        "boolean" => "<true|false>",
        "guid" => "<guid>",
        "datetime" => "<iso-8601>",
        _ => "<value>",
    };
}
