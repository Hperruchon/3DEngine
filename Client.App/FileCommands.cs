namespace Client.App;

// Rows B2.7 and B2.9: the commands of the file of a design, with the icon and the text of each one.
internal static class FileCommands
{
    public static readonly (string Command, string Icon)[] Lines = [("open-project", "open"), ("save", "save"), ("save-as", "save")];

    // The key of the text of a command, or null for another command.
    public static string? TextOf(string command) => command switch { "open-project" => "bar.open", "save" => "bar.save", "save-as" => "bar.save-as", _ => null };
}
