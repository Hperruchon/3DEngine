using System.Text.Json.Nodes;

namespace Client.App.Tests;

// Row S3.8 (TASK-1687, screens.md 6.4): the words of the orders, their course, and the place of the parts.
public sealed class OrderWordsTests
{
    private static readonly OrderJoint Carriage = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Chariot", false, 0, 0, 200);
    private static readonly OrderJoint Left = new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Roue 1", true, 0, null, null);
    private static readonly OrderJoint Right = new(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Roue 2", true, 350, 300, 380);
    private static readonly OrderJoint[] Joints = [Carriage, Left, Right];

    private const string All = """
        Départ : Chariot à 40 mm
        Chariot va à 140 mm en 0,5 s
        Attends 1 s
        En même temps :
          Chariot avance de -10,5 mm à 20 mm/s
          L’un après l’autre :
            Roue 1 tourne à 60 tr/min en 0,2 s
            Attends 2 s
            Arrête Roue 1, relâche
        Répète 3 fois :
          Roue 2 tourne de 15° à 90 °/s
          Roue 2 va à -10°
        """;

    // The text of a list reads back to the same orders, in the two languages.
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void The_List_And_Its_Text_Are_The_Same_Orders(string language) => TestLanguage.In(language, () =>
    {
        var read = OrderWords.Read(All, Joints);
        Assert.Empty(read.Faults);
        var text = OrderWords.Text(OrderWords.Rows(read.Orders, Joints));
        Assert.Equal(language == "fr", text.Contains("Chariot va à 140", StringComparison.Ordinal));
        var again = OrderWords.Read(text, Joints);
        Assert.Empty(again.Faults);
        Assert.True(JsonNode.DeepEquals(read.Orders, again.Orders), again.Orders.ToJsonString());
        Assert.Equal(["start", "moveTo", "wait", "together", "repeat"], read.Orders.Select(order => (string)order!["do"]!));
    });

    // A doubt is a question, and a wrong unit is no number of another unit. No such line gives an order.
    [Theory]
    [InlineData("Chariot va à 90 °", "Chariot avance en mm.")]
    [InlineData("Roue 1 va à 90 mm", "Roue 1 tourne en degrés.")]
    [InlineData("Roue va à 90°", "Laquelle ?", "Roue 1", "Roue 2")]
    [InlineData("Moteur va à 90°", "Aucune pièce qui bouge ne s’appelle « Moteur ».")]
    [InlineData("Chariot tourne à 60 tr/min", "Chariot ne tourne pas.")]
    [InlineData("Roue 1 tourne à 60", "En °/s ou en tr/min ?", "60 tr/min", "60 °/s")]
    [InlineData("Chariot va à 1,234.5 mm", "« 1,234.5 » n’est pas un nombre que je sais lire.")]
    [InlineData("Chariot va à 10 mm en 0 s", "Le temps et la vitesse sont plus grands que zéro.")]
    [InlineData("Chariot va à 10 mm en 1 s à 20 mm/s", "Donne une durée ou une vitesse, pas les deux.")]
    [InlineData("Pose une clé", "Je ne comprends pas cette ligne.")]
    public void A_Line_In_Doubt_Asks_And_Never_Guesses(string line, string reason, params string[] choices) => TestLanguage.In("fr", () =>
    {
        var read = OrderWords.Read(line, Joints);
        Assert.Empty(read.Orders);
        var fault = Assert.Single(read.Faults);
        Assert.Equal((reason, 0), (fault.Text.Replace('\u00a0', ' ').Replace('\u202f', ' '), fault.Line));
        Assert.Equal(choices, fault.Choices.Select(choice => choice.Name.Replace('\u00a0', ' ').Replace('\u202f', ' ')));
        Assert.All(fault.Choices, choice => Assert.Empty(OrderWords.Read(choice.Line, Joints).Faults));
    });

    // Two orders that overlap and an order past a limit stay in the list, and each one says why. The motion then does not play.
    [Theory]
    [InlineData("En même temps :\n  Chariot va à 10 mm\n  Chariot va à 20 mm", "Refusé. Ces deux ordres se chevauchent.", 1, 2)]
    [InlineData("Chariot va à 100 mm\nChariot avance de 150 mm", "Refusé. Chariot peut aller de 0 mm à 200 mm.", 1)]
    [InlineData("Roue 2 va à 290°", "Refusé. Roue 2 peut aller de 300° à 380°.", 0)]
    [InlineData("Roue 2 tourne à 60 °/s", "Refusé. Roue 2 peut aller de 300° à 380°.", 0)]
    [InlineData("Répète 10000 fois :\n  Attends 1 s", "Refusé. Il y a plus de 1000 ordres, avec ceux des répétitions.", 1)]
    [InlineData("Chariot va à 200 mm\nRoue 2 va à 380°", null)]
    public void A_Refused_Order_Stays_And_Says_Why(string text, string? reason, params int[] rows) => TestLanguage.In("fr", () =>
    {
        var course = Course(text, out var list);
        Assert.Equal(text.Split('\n').Length, list.Count);
        Assert.Equal(rows, course.Refused.Keys.Order());
        Assert.All(course.Refused.Values, said => Assert.Equal(reason, said.Replace('\u00a0', ' ').Replace('\u202f', ' ')));
    });

    // Calculated by hand: a third to speed up, a third at speed, a third to brake, and a mean speed of 2/3 of the top speed.
    [Theory]
    [InlineData("Chariot va à 90 mm en 3 s", 3, false, 1, 22.5)]
    [InlineData("Chariot va à 90 mm en 3 s", 3, false, 1.5, 45)]
    [InlineData("Chariot va à 80 mm à 20 mm/s", 6, false, 6, 80)]
    [InlineData("Chariot va à 80 mm", 3, true, 3, 80)]
    [InlineData("Attends 2 s\nChariot avance de 30 mm en 1 s\nChariot avance de 30 mm en 1 s", 4, false, 3, 30)]
    [InlineData("Répète 2 fois :\n  Chariot avance de 30 mm en 1 s", 2, false, 2, 60)]
    public void The_Course_Gives_The_Place_At_A_Time(string text, double end, bool watching, double time, double place)
    {
        var course = Course(text, out _);
        Assert.Equal((end, watching, place), (Math.Round(course.End, 9), course.Watching, Math.Round(course.At(Carriage.Id, time)!.Value, 9)));
    }

    // Row S6.11, by hand. Roue 2 is at 350 degrees and can go from 300 to 380. When a sensor ends a turn, the place after it is not known, so the window refuses no move until « va à ».
    // A turn can change the speed of a joint that turns: 350 + 9 at 0.2 s, + 90 x 0.2 / 2 = 9 at the rest, - 9 at 0.6 s, then - 90 x 0.1 / 2 = 4.5 to stop.
    [Theory]
    [InlineData("Roue 2 tourne à 60 °/s en 0,2 s\nAttends Butée, au plus 2 s\nArrête Roue 2 en 0,2 s\nRoue 2 tourne de 10° en 1 s")]
    [InlineData("Roue 2 tourne à 60 °/s en 0,2 s\nAttends Butée, au plus 2 s\nArrête Roue 2 en 0,2 s\nRoue 2 va à 390° en 1 s", 3)]
    [InlineData("En même temps :\n  L’un après l’autre :\n    Attends 1 s\n    Roue 2 tourne à 60 °/s en 0,2 s\n  Attends Butée, au plus 5 s\nArrête Roue 2 en 0,2 s")]
    [InlineData("Roue 2 tourne à 90 °/s en 0,2 s\nRoue 2 tourne à -90 °/s en 0,4 s\nArrête Roue 2 en 0,1 s")]
    [InlineData("Roue 2 tourne à 90 °/s en 0,2 s\nRoue 2 tourne à -90 °/s en 2 s\nArrête Roue 2 en 0,1 s", 1)]
    public void Only_A_Known_Place_Past_A_Limit_Is_Refused(string text, params int[] rows) => TestLanguage.In("fr", () =>
    {
        var read = OrderWords.Read(text, Joints, [new(Guid.NewGuid(), "Butée")]);
        Assert.Empty(read.Faults);
        var course = MotionCourse.Of(read.Orders, OrderWords.Rows(read.Orders, Joints), Joints);
        Assert.Equal(rows, course.Refused.Keys.Order());
        if (text.Contains("-90 °/s en 0,4 s", StringComparison.Ordinal))
            Assert.Equal([359, 368, 359, 354.5], new[] { 0.2, 0.4, 0.6, 0.7 }.Select(time => Math.Round(course.At(Right.Id, time)!.Value, 9)));
    });

    // Row S6.11: the sensor can end the wait before the limit, so only the calculation refuses this turn. The bar shows the longest wait, and no place past the limit of 380 degrees.
    [Theory]
    [InlineData("Attends Butée, au plus 2 s", true)]
    [InlineData("Attends 2 s", false)]
    public void A_Turn_That_A_Sensor_Stops_Can_Play(string wait, bool plays) => TestLanguage.In("fr", () =>
    {
        var read = OrderWords.Read($"Roue 2 tourne à 60 °/s en 0,2 s\n{wait}\nArrête Roue 2 en 0,2 s", Joints, [new(Guid.NewGuid(), "Butée")]);
        Assert.Empty(read.Faults);
        var course = MotionCourse.Of(read.Orders, OrderWords.Rows(read.Orders, Joints), Joints);
        Assert.Equal((plays, 2.4), (course.Refused.Count == 0, Math.Round(course.End, 9)));
        Assert.Equal([356, 380, 380], new[] { 0.2, 2, 2.4 }.Select(time => Math.Round(course.At(Right.Id, time)!.Value, 9)));
    });

    // The place of a pull: one decimal, inside the limits, and the way nearest to the last place.
    [Theory]
    [InlineData(0, 12.34, 0, 12.3)]
    [InlineData(0, 230, 0, 200)]
    [InlineData(1, 350, 10, -10)]
    [InlineData(1, 5, 725, 725)]
    [InlineData(2, 10, 350, 370)]
    [InlineData(2, 310, 720, 310)]
    public void A_Pull_Gives_The_Nearest_Place(int joint, double place, double last, double asked) => Assert.Equal(asked, Joints[joint].Pulled(place, last), 9);

    private static MotionCourse Course(string text, out IReadOnlyList<OrderRow> rows)
    {
        var read = OrderWords.Read(text, Joints);
        Assert.Empty(read.Faults);
        rows = OrderWords.Rows(read.Orders, Joints);
        return MotionCourse.Of(read.Orders, rows, Joints);
    }
}
