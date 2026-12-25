using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using Design.Kernel;
using Design.Tests.Governance;

namespace Design.Tests.Repeat;

// Row B6.1 (TASK-1208): the row of repeated shapes against the answers that were written before the code (Design.Tests/Repeat/Cases/repeat.json).
public class RepeatLayoutTests
{
    private const int Most = 1000;

    private static readonly Rational Near = new(1, 1_000_000);

    private static readonly JsonNode Cases = JsonNode.Parse(RepositoryFiles.Read("Design.Tests", "Repeat", "Cases", "repeat.json"))!["cases"]!;

    private static JsonNode Case(string id) => Cases.AsArray().Single(item => (string)item!["id"]! == id)!;

    // Each answer that gives a row or a refusal: with the exact numbers of the case, then with each number as a double, as a record holds it.
    [Theory]
    [InlineData("REP-1", 1)]
    [InlineData("REP-2", 1)]
    [InlineData("REP-4", 3)]
    [InlineData("REP-5", 6)]
    [InlineData("REP-7", 11)]
    [InlineData("REP-8", 3)]
    [InlineData("REP-22", 3)]
    public void The_Row_Is_The_One_Of_The_Case(string id, int count)
    {
        var item = Case(id);
        JsonNode?[] answers = item["answer"] is JsonArray list ? [.. list] : [item["answer"]];
        Assert.Equal(count, answers.Length);
        foreach (var answer in answers)
        {
            AssertRow(item["given"]!, answer!, Exact, Rational.Zero);
            AssertRow(item["given"]!, answer!, text => Rational.FromDouble(Exact(text).ToDouble()), Near);
        }
    }

    // The pieces of each copy between the openings of the face.
    [Theory]
    [InlineData("REP-6", 1)]
    [InlineData("REP-24", 1)]
    [InlineData("REP-25", 1)]
    [InlineData("REP-26", 2)]
    [InlineData("REP-27", 1)]
    public void The_Pieces_Are_The_Ones_Of_The_Case(string id, int count)
    {
        var item = Case(id);
        JsonNode?[] answers = item["answer"] is JsonArray list ? [.. list] : [item["answer"]];
        Assert.Equal(count, answers.Length);
        foreach (var answer in answers)
        {
            AssertPieces(item["given"]!, answer!, Exact, Rational.Zero);
            AssertPieces(item["given"]!, answer!, text => Rational.FromDouble(Exact(text).ToDouble()), Near);
        }
    }

    // A hollow in the outline is an opening, also when it is open at the edge of the face. The numbers are those of the front of REP-16.
    [Fact]
    public void A_Hollow_In_The_Outline_Is_An_Opening()
    {
        var row = RepeatLayout.Spacing(Exact("66.4"), Exact("3.2"), Exact("1.2"), Exact("4.8"), Most, out _)!;
        var copies = row.Pieces([Points("0,0 66.4,0 66.4,37.32 65,37.32 65,32.4 1.4,32.4 1.4,37.32 0,37.32")], Exact("1.2"), 0, 0);

        Assert.Equal(13, copies.Count);
        Assert.All(copies, copy => Assert.Equal((Rational.Zero, Exact("31.2")), Assert.Single(copy.Pieces)));
        Assert.All(copies, copy => Assert.True(copy.IsCut));
    }

    // A sloped edge of the face is no opening. The square end of a copy stays on the face at its two sides, and only the margin is free there.
    [Theory]
    [InlineData("0,0 20,0 20,20", 1, 7)]
    [InlineData("0,0 20,0 0,20", 1, 7)]
    [InlineData("0,0 20,20 0,20", 12, 18)]
    [InlineData("20,0 20,20 0,20", 12, 18)]
    public void A_Copy_Stays_Inside_A_Sloped_Edge(string outline, int from, int to)
    {
        var row = RepeatLayout.Count(20, 9, 2, 1, Most, out _)!;
        var copy = Assert.Single(row.Pieces([Points(outline)], clearance: 1, marginLow: 1, marginHigh: 2));

        Assert.Equal((from, to), Assert.Single(copy.Pieces));
        Assert.False(copy.IsCut);
    }

    // An opening with a free place in it, in the form of the letter C, on a face whose loops start at another place than 0.
    [Fact]
    public void A_Copy_Has_A_Piece_Inside_A_Bent_Opening()
    {
        var row = RepeatLayout.Count(20, 9, 2, 1, Most, out _)!;
        var opening = Points("105,5 115,5 115,30 105,30 105,25 113,25 113,10 105,10");
        var copy = Assert.Single(row.Pieces([opening, Points("100,0 120,0 120,40 100,40")], clearance: 1, marginLow: 0, marginHigh: 0));

        Assert.Equal(109, copy.Start);
        Assert.Equal([(0, 4), (11, 24), (31, 40)], copy.Pieces);
        Assert.True(copy.IsCut);
    }

    // The margin at the end of a copy stays free also when an opening ends in it.
    [Fact]
    public void A_Margin_Stays_Free_Beside_An_Opening()
    {
        var row = RepeatLayout.Count(20, 9, 2, 1, Most, out _)!;
        var copy = Assert.Single(row.Pieces([Points("0,0 20,0 20,40 0,40"), Points("5,6 15,6 15,8 5,8")], clearance: 1, marginLow: 12, marginHigh: 0));

        Assert.Equal((12, 40), Assert.Single(copy.Pieces));
        Assert.False(copy.IsCut);
    }

    // A piece of two widths stays, also when the rounding makes it a little shorter. A piece that is really shorter is dropped.
    [Theory]
    [InlineData("0.000001", 2)]
    [InlineData("0.000002", 1)]
    public void A_Piece_Of_Two_Widths_Stays(string shorter, int count)
    {
        var row = RepeatLayout.Count(20, 9, 2, 1, Most, out _)!;
        var y = 5 - Exact(shorter);
        var copy = Assert.Single(row.Pieces([Points("0,0 20,0 20,40 0,40"), [(5, y), (15, y), (15, 10), (5, 10)]], clearance: 1, marginLow: 0, marginHigh: 0));

        Assert.Equal(count, copy.Pieces.Count);
    }

    // A turned body has corners that are rounded: a side is not exactly upright, a corner in the middle of an edge is a little inside, and an
    // opening beside the clearance is a little too near. None of them is an opening. With 0.00001 in place of the rounding, each of them counts.
    [Theory]
    [InlineData("0.0000000001", false)]
    [InlineData("0.00001", true)]
    public void The_Rounding_Of_A_Corner_Is_No_Opening(string error, bool cut)
    {
        var e = Exact(error);
        var row = RepeatLayout.Count(20, 0, 2, 2, Most, out _)!;
        (Rational, Rational)[] outline = [(e, 0), (10, e), (20 - e, 0), (20, 40), (10, 40 - e), (0, 40)];
        (Rational, Rational)[] opening = [(3 - e, 10), (5, 10), (5, 30), (3 - e, 30)];
        var copies = row.Pieces([outline, opening], clearance: 1, marginLow: 0, marginHigh: 0);

        Assert.Equal(2, copies.Count);
        Assert.Equal(cut, copies[0].IsCut);
        if (!cut)
            Assert.All(copies, copy => AssertNear(40, Assert.Single(copy.Pieces).To - copy.Pieces[0].From, Near));
    }

    // REP-30: 1000 copies are the most, and a wish that is equal to the width is refused. The other sizes that have no meaning are refused too.
    [Fact]
    public void A_Limit_Refuses_The_Row()
    {
        var (margin, width, wish) = (Exact("3.2"), Exact("1.2"), Exact("4.8"));
        Assert.Equal(1000, RepeatLayout.Spacing(Exact("4802.8"), margin, width, wish, Most, out _)!.Copies);
        Assert.Null(RepeatLayout.Spacing(Exact("4807.6"), margin, width, wish, Most, out var spacing));
        Assert.Equal(RepeatRefusalReason.TooMany, spacing!.Reason);
        Assert.Null(RepeatLayout.Count(Exact("9999"), margin, width, 1001, Most, out var count));
        Assert.Equal(RepeatRefusalReason.TooMany, count!.Reason);
        Assert.Null(RepeatLayout.Fixed(Exact("9999"), margin, width, wish, 1001, Most, out var two));
        Assert.Equal(RepeatRefusalReason.TooMany, two!.Reason);

        foreach (var (m, w, p) in new[] { (margin, width, width), (margin, width, Rational.Zero), (margin, Rational.Zero, wish), (-margin, width, wish) })
        {
            Assert.Null(RepeatLayout.Spacing(Exact("106.4"), m, w, p, Most, out var refusal));
            Assert.Equal(RepeatRefusalReason.ValueInvalid, refusal!.Reason);
        }

        Assert.Null(RepeatLayout.Count(Exact("106.4"), margin, width, 0, Most, out var none));
        Assert.Equal(RepeatRefusalReason.ValueInvalid, none!.Reason);
    }

    // The message of section 6.7 names the count that has room: 4 on 12.4, where 5 copies would touch.
    [Fact]
    public void The_Refusal_Of_Too_Many_Copies_Gives_The_Count_That_Has_Room()
    {
        var (face, margin, width) = (Exact("12.4"), Exact("3.2"), Exact("1.2"));
        Assert.Null(RepeatLayout.Count(face, margin, width, 5, Most, out var refusal));
        Assert.Equal(4, refusal!.Fits);
        Assert.NotNull(RepeatLayout.Count(face, margin, width, 4, Most, out _));
    }

    private static void AssertRow(JsonNode given, JsonNode answer, Func<string, Rational> read, Rational limit)
    {
        var row = Row(given, answer, read, out var refusal);
        if (answer["refused"] is { } refused)
        {
            Assert.Null(row);
            Assert.Equal(("E-REPEAT-NO-ROOM", RepeatRefusalReason.NoRoom), ((string)refused!, refusal!.Reason));
            AssertField(answer, "needs", refusal.Needs, limit);
            AssertField(answer, "has", refusal.Has, limit);
            AssertField(answer, "pitch", refusal.Pitch, limit);
            return;
        }

        Assert.NotNull(row);
        Assert.Equal((int)answer["copies"]!, row.Copies);
        AssertField(answer, "pitch", row.Pitch, limit);
        AssertField(answer, "space", row.Space, limit);
        AssertField(answer, "first", row.First, limit);
        AssertField(answer, "lastEnd", row.LastEnd, limit);
        if (answer["freeEnds"] is JsonArray ends)
        {
            AssertNear(Exact((string)ends[0]!), row.First, limit);
            AssertNear(Exact((string)ends[1]!), read((string)given["face"]!) - row.LastEnd, limit);
        }

        if (answer["differencePercent"] is { } percent)
        {
            var wish = Exact((string)given["wish"]!);
            var difference = 100 * (row.Pitch!.Value - wish) / wish;
            AssertNear(Exact((string)percent!), difference.Sign < 0 ? -difference : difference, 100 * limit);
        }
    }

    // A field of the case that is absent proves nothing, and one that is there needs a value.
    private static void AssertField(JsonNode answer, string name, Rational? value, Rational limit)
    {
        if (answer[name] is { } expected)
            AssertNear(Exact((string)expected!), Assert.NotNull(value), limit);
    }

    private static void AssertNear(Rational expected, Rational value, Rational limit)
        => Assert.True(value - expected <= limit && expected - value <= limit, $"{value.ToDouble()} is not {expected.ToDouble()}.");

    private static RepeatLayout? Row(JsonNode given, JsonNode answer, Func<string, Rational> read, out RepeatRefusal? refusal)
    {
        Rational Number(string name) => read((string)(answer[name] ?? given[name])!);
        var (face, margin, width) = (Number("face"), Number("margin"), Number("width"));
        return (string?)answer["mode"] switch
        {
            "count" => RepeatLayout.Count(face, margin, width, (int)answer["count"]!, Most, out refusal),
            "fixed" => RepeatLayout.Fixed(face, margin, width, Number("wish"), (int)answer["count"]!, Most, out refusal),
            _ => RepeatLayout.Spacing(face, margin, width, Number("wish"), Most, out refusal),
        };
    }

    private static void AssertPieces(JsonNode given, JsonNode answer, Func<string, Rational> read, Rational limit)
    {
        Rational Number(string name) => given[name] is { } text ? read((string)text!) : Rational.Zero;
        var (face, length) = (Number("face"), Number("length"));
        (Rational, Rational)[] outline = [(0, 0), (face, 0), (face, length), (0, length)];
        (Rational, Rational)[] opening = [.. (answer["opening"] ?? given["opening"])!.AsArray().Select(point => (read((string)point![0]!), read((string)point[1]!)))];
        var copies = Row(given, answer, read, out _)!.Pieces([outline, opening], Number("clearance"), Number("marginLow"), Number("marginHigh"));

        Assert.Equal((int)answer["copies"]!, copies.Count);
        Assert.Equal(Enumerable.Range(0, copies.Count), copies.Select(copy => copy.Number));
        Assert.Equal(Numbers("leftOutCopies"), copies.Where(copy => copy.Pieces.Count == 0).Select(copy => copy.Number));
        Assert.Equal(Numbers("cutCopies"), copies.Where(copy => copy.IsCut && copy.Pieces.Count > 0).Select(copy => copy.Number));
        Assert.Equal((int)answer["pieces"]!, copies.Sum(copy => copy.Pieces.Count));
        AssertNear(Exact((string)answer["totalLength"]!), copies.SelectMany(copy => copy.Pieces).Aggregate(Rational.Zero, (sum, piece) => sum + piece.To - piece.From), 100 * limit);
        foreach (var place in answer["places"]!.AsArray())
        {
            var pieces = copies[(int)place!["copy"]!].Pieces;
            var expected = place["fromTo"]!.AsArray();
            Assert.Equal(expected.Count, pieces.Count);
            for (var i = 0; i < pieces.Count; i++)
            {
                AssertNear(Exact((string)expected[i]![0]!), pieces[i].From, limit);
                AssertNear(Exact((string)expected[i]![1]!), pieces[i].To, limit);
            }
        }

        int[] Numbers(string name) => [.. answer[name]!.AsArray().Select(number => (int)number!)];
    }

    private static (Rational X, Rational Y)[] Points(string text)
        => [.. text.Split(' ').Select(point => point.Split(',')).Select(point => (Exact(point[0]), Exact(point[1])))];

    // A decimal or a fraction, exact.
    private static Rational Exact(string text)
    {
        if (text.Split('/') is [var numerator, var denominator])
            return Exact(numerator) / Exact(denominator);
        var point = text.IndexOf('.');
        var digits = BigInteger.Parse(text.Replace(".", ""), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return new Rational(digits, BigInteger.Pow(10, point < 0 ? 0 : text.Length - point - 1));
    }
}
