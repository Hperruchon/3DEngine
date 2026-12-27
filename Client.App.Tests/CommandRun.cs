using Client.App.Ui;

namespace Client.App.Tests;

/// <summary>Runs a tool of the window by its name in the command line, for a test of what the tool does (ADR-0309 item 1).</summary>
internal static class CommandRun
{
    internal static void Run(this AppWindow ui, IReadOnlyList<LiveBody> bodies, Guid? selection, string name)
        => ui.Commands.Of(bodies, selection).Single(command => command.Name == name).Run();
}
