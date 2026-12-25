using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Design.Core.Analysis;

// ADR-0605 item 2 (row B2.2, TASK-1206): the key of a result, a SHA-256 of each number that the calculation reads, of the name of the
// query and of the number of its method. Another key says that the result is out of date ("périmé").
//
// A handler gives only what the calculation reads. The name of a body, a colour or an identifier is not such a thing, so a change of it
// keeps the key. Each value has a mark of its type before it, so two flat lists of values never give the same bytes.
// Two lists one after the other need their counts: a handler adds the count of each list before its values.
public sealed class CalculationInputs
{
    private readonly MemoryStream _bytes = new();

    public CalculationInputs(string query, int method)
    {
        ArgumentException.ThrowIfNullOrEmpty(query);
        (Query, Method) = (query, method);
        Add(query);
        Add(method);
    }

    public string Query { get; }

    // A new method gives other numbers for the same design, so its number is in the key.
    public int Method { get; }

    // A number, or null for a value that is not known. A missing value is not 0. The two zeros are one number.
    public void Add(double? value)
    {
        if (value is not { } number)
        {
            _bytes.WriteByte((byte)'-');
            return;
        }

        if (!double.IsFinite(number))
            throw new ArgumentException($"The input {number.ToString(CultureInfo.InvariantCulture)} is not a finite number.", nameof(value));
        Span<byte> eight = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleLittleEndian(eight, number + 0.0);
        _bytes.WriteByte((byte)'n');
        _bytes.Write(eight);
    }

    // A choice that changes the calculation, for example the kind of a joint. A name that a person gave is not a choice.
    public void Add(string choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var text = Encoding.UTF8.GetBytes(choice);
        _bytes.WriteByte((byte)'t');
        Span<byte> four = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(four, text.Length);
        _bytes.Write(four);
        _bytes.Write(text);
    }

    public string Key() => Convert.ToHexStringLower(SHA256.HashData(_bytes.ToArray()));
}
