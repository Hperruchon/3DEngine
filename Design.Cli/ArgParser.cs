using System.Text;

namespace Design.Cli;

// The --param k=v parser splits each pair and reads the text from the command line or a file.
//
// TASK-0002 said that a wire-format task would replace this with JSON input.
// TASK-0025 refused that plan and the project keeps this parser. Three
// reasons. The convention --param k=v is normal for a command line. ADR-0016
// gave type coercion and validation to ParameterBinder, therefore this file
// reads text and makes no decision about a value. JSON input on the command
// line would copy the HTTP surface and give nothing that the HTTP surface does
// not already give. See the accepted compromise R-0008 in docs/register.md.
internal static class ArgParser
{
    private const int MaxFileTextBytes = 64 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static Dictionary<string, string> ParseParams(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg != "--param")
                throw new ArgParseException($"Unexpected argument: '{arg}'. Expected '--param'.");

            if (i + 1 >= args.Length)
                throw new ArgParseException("'--param' requires a key=value argument.");

            var kv = args[++i];
            var eq = kv.IndexOf('=');
            if (eq < 0)
                throw new ArgParseException($"Invalid --param value: '{kv}'. Expected key=value.");
            if (eq == 0)
                throw new ArgParseException($"Invalid --param value: '{kv}'. Empty key.");

            var key = kv[..eq];
            var value = kv[(eq + 1)..];
            if (result.ContainsKey(key))
                throw new ArgParseException($"Duplicate --param key: '{key}'.");
            result.Add(key, ReadValue(value));
        }
        return result;
    }

    private static string ReadValue(string value)
    {
        if (!value.StartsWith('@'))
            return value;
        var path = value[1..];
        if (path.StartsWith('@'))
            return path;
        if (path.Length == 0)
            throw new ArgParseException("Expected a file path after '@' in --param. Use '@@' for a literal '@'.");

        try
        {
            using var file = File.OpenRead(path);
            // Allow a UTF-8 byte order mark and read one extra byte to detect overflow.
            var buffer = new byte[MaxFileTextBytes + Encoding.UTF8.Preamble.Length + 1];
            var count = file.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            var text = buffer.AsSpan(0, count);
            if (text.StartsWith(Encoding.UTF8.Preamble))
                text = text[Encoding.UTF8.Preamble.Length..];
            if (text.Length > MaxFileTextBytes)
                throw new ArgParseException($"The --param file '{path}' exceeds the limit of {MaxFileTextBytes} bytes.");
            return StrictUtf8.GetString(text);
        }
        catch (DecoderFallbackException)
        {
            throw new ArgParseException($"The --param file '{path}' must contain valid UTF-8 text.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new ArgParseException($"Cannot read --param file '{path}'. {error.Message}");
        }
    }
}

internal sealed class ArgParseException : Exception
{
    public ArgParseException(string message) : base(message) { }
}
