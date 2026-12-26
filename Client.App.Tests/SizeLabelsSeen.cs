using Client.App.Ui;

namespace Client.App.Tests;

// What a test reads of the sizes on the part.
internal static class SizeLabelsSeen
{
    // The key, the text and the pending style of each label of the last frame.
    internal static IReadOnlyList<(string Key, string Text, bool Pending)> Shown(this SizeLabels labels)
        => [.. labels.Values.Select(value => (value.Key, value.Text, labels.IsPending(value.Key)))];
}
