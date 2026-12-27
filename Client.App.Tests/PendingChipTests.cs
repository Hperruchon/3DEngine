using System.Numerics;
using System.Text.Json;
using Design.Contracts;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.App;
using Client.Desktop;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0110 (phase R16t, TASK-0334): a proposal shows each value that it changes on the chip of that value, with no GPU.
// ADR-0110 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class PendingChipTests
{
    private static readonly Vector2 Display = new(1440, 900);

    private static readonly Guid Bracket = Guid.Parse("75000000-0000-0000-0000-000000000001");
    private static readonly Guid Plate = Guid.Parse("75000000-0000-0000-0000-0000000000a1");
    private static readonly Guid Width = Guid.Parse("75000000-0000-0000-0000-0000000000c1");
    private static readonly Guid Depth = Guid.Parse("75000000-0000-0000-0000-0000000000c2");
    private static readonly LiveBody BracketBody = new(Bracket, "Extrude", "Bracket", true);

    // The chips of the selected bracket: its distance of 10 and the width of 60 of its sketch, with no label.
    private static readonly IReadOnlyList<EdgeValues.Value> BodyChips =
    [
        new(EdgeValues.DistanceKey(Bracket), "10.000 mm", new Vector2(1100, 760), 10, Bracket, null, null, "Distance"),
        new(EdgeValues.ConstraintKey(Width), "60.000 mm", new Vector2(900, 760), 60, Bracket, Plate, Width, "Length"),
    ];

    private static (string Name, string Parameters) SetValue(Guid constraint, string value)
        => (ProposedValues.SetConstraintValue, $"{{\"sketchId\":\"{Plate}\",\"constraintId\":\"{constraint}\",\"value\":{value}}}");

    private static (string Name, string Parameters) SetDistance(Guid extrude, string distance)
        => (ProposedValues.SetExtrudeDistance, $"{{\"extrudeId\":\"{extrude}\",\"distance\":{distance}}}");

    private static (string Name, string Parameters) Box() => ("CreateBox", "{\"sizeX\":75,\"sizeY\":40,\"sizeZ\":10}");

    private static void Frame(AppWindow ui, IReadOnlyList<ProposalCard> cards, Vector2? display = null, IReadOnlyList<EdgeValues.Value>? values = null,
        SketchPanel? sketchPanel = null, IReadOnlyList<EdgeValues.Value>? sketchValues = null, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display ?? Display, Vector2.One, [BracketBody], Bracket, new DocumentLine("bracket", null), sketchPanel: sketchPanel,
            values: values ?? BodyChips, proposals: cards, sketchValues: sketchValues);
    }
    // Item 1: a proposal that an agent posts to the desktop reaches the window through HostedSession with the proposed value
    // of each command.
    [Fact]
    public async Task A_Posted_Proposal_Gives_Its_Values_To_The_Window()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-pending-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "documents"));
        try
        {
            string[] args =
            [
                "--port", "0",
                "--file", Path.Combine(folder, "documents", "plate.3de"),
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
            ];
            var (surface, code, message) = DesktopHost.Start(args, null);
            Assert.True(surface is not null, $"{code}: {message}");
            using var session = surface.Session;
            using (surface)
            {
                using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
                string Envelope((string Name, string Parameters) command) => $"{{\"name\":\"{command.Name}\",\"schemaVersion\":1,\"parameters\":{command.Parameters}}}";
                var commands = string.Join(",", new[] { SetValue(Width, "75"), Box(), SetDistance(Bracket, "30") }.Select(Envelope));
                using var body = new StringContent($"{{\"summary\":\"Widen the bracket\",\"commands\":[{commands}]}}", System.Text.Encoding.UTF8, "application/json");
                Assert.Equal(System.Net.HttpStatusCode.Created, (await client.PostAsync("/proposals", body)).StatusCode);

                var card = Assert.Single(new HostedSession(surface.Host).Waiting());
                Assert.Equal([new ProposedValue(Plate, Width, null, 75), null, new ProposedValue(null, null, Bracket, 30)], card.Values!);
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
