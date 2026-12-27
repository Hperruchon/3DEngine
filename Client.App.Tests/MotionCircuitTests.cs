using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

/// <summary>The circuit on the card of a motion, with the machines A and B of the cases ELE-50 and ELE-43 (S6.6).</summary>
[Collection(DearImGui.Collection)]
public sealed class MotionCircuitTests
{
    private const string Id = "5f0c1d2e-0000-4000-8000-000000000001";

    // Each line of the circuit says its two numbers, rounded to the side that looks worse. It is always on the card, and an instant or a part gives « Voir ».
    [Theory]
    [InlineData("supply of the motor|Good|", "4.689 3.012 0.271", "Bon. Les moteurs suivent les ordres.", "Courant du moteur de Roue\u00a0: bon. Au pire 4,68 V, il en faut 3,02. 0,28 A au plus")]
    [InlineData("supply of the motor|Depends|the circuit gives less than the need", "4.661 5.351 0.34", "Ça dépend. Le courant qui arrive au moteur de Roue n’est pas sûr.", "Courant du moteur de Roue\u00a0: ça dépend. Au pire 4,66 V, il en faut 5,36. 0,34 A au plus")]
    [InlineData("fuse|Depends|a peak or the mean current of the motion can open the fuse", "4.201 5", "Ça dépend. Roue peut sauter pendant le mouvement.", "Courant dans Roue\u00a0: ça dépend. 4,21 A au plus, calibre 5 A")]
    [InlineData("heat of the wire|Refused|the wire can become too hot when the motion starts again", "54.2 54", "Refusé. Il peut trop chauffer si le mouvement se répète sans pause\u00a0: Roue.", "Chaleur de Roue\u00a0: refusé. 55 °C au plus, 54 °C permis")]
    [InlineData("time of the battery|Refused|a new and full battery is empty", "29.9 30", "Refusé. Roue se vide avant la durée voulue.", "Durée de Roue\u00a0: refusé. 29 min au moins, 30 min voulues")]
    [InlineData("fuse|NotVerified|the sheet does not give the current of the fuse", "", "Pas vérifié. La fiche de Roue ne donne pas son courant dans cet air.", "")]
    [InlineData("fuse|NotVerified|a value of the circuit is missing", "", "Pas vérifié. Une valeur du circuit manque pour Roue.", "")]
    [InlineData("fuse|Depends|a peak or the mean current of the motion can open the fuse|en", "4.201 5", "It depends. Roue can open during the motion.", "Current in Roue: it depends. 4.21 A at most, rating 5 A")]
    public void The_Card_Says_The_Numbers_Of_The_Circuit(string line, string numbers, string sentence, string row) => TestLanguage.In(line.EndsWith("|en", StringComparison.Ordinal) ? "en" : "fr", () =>
    {
        var cells = line.Split('|');
        string[] names = cells[0] switch
        {
            "fuse" => ["highest current of the fuse", "rating of the fuse"],
            "heat of the wire" => ["highest temperature of the wire", "highest temperature that is permitted"],
            "time of the battery" => ["time of the battery, at least", "time that the project wants"],
            _ => ["lowest voltage of the motor against its need", "voltage that the motion needs at this instant", "highest current of the motor"],
        };
        var part = Guid.NewGuid();
        var answer = new CalculationAnswer([.. Enumerable.Range(0, 6).Select(other => new ResultLine($"joint {other}", Verdict.Good, null, [])),
            new($"{cells[0]} {Id}", Enum.Parse<Verdict>(cells[1]), cells[2] is "" ? null : cells[2], [.. numbers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((value, at) => new ResultNumber(names[at], double.Parse(value, CultureInfo.InvariantCulture), "1"))])]);
        var card = MotionCard.Of("Mouvement", answer.Verdict, answer, _ => "Roue", WindowTexts.Of(CultureInfo.GetCultureInfo(cells.Length > 3 ? "en" : "fr")));
        Assert.Equal(sentence, card.Sentence);
        Assert.True(card.Rows.Count <= AnswerCard.MostRows);
        if (row.Length > 0)
            Assert.Equal(row, card.Rows[0].Text);
    });
}
