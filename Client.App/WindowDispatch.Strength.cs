using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Picking;

namespace Client.App;

// Row S8.11 (TASK-1691): the actions of the card and of the band of a whole part.
internal sealed partial class WindowDispatch
{
    private string? TapBending(SelectIntent tap)
        => Bending.Whole.Drawing is null ? Bending.Tap(Pick(tap.X, tap.Y), _actions.FaceAt)
            : Bending.Whole.Tap(Picker.RayThrough(Camera, tap.X, tap.Y, _port.Extent.width, _port.Extent.height));

    // One question in the document for the same faces and the same force: a second press adds nothing.
    private void AskStrength(Guid body)
    {
        var (command, refused) = Bending.WholeQuestion(_actions.FaceAt);
        var check = refused is null ? BendingChecks.WholeOf(_host.Session, body, command) : null;
        if (command is not null && check is null)
        {
            refused = SendUnit([command], command.GroupId!.Value, WindowTexts.Say("step.add-strength-check"));
            check = refused is null ? BendingChecks.WholeOf(_host.Session, body) : null;
        }

        _line.Text = refused;
        if (check is not null)
            Bending.Whole.Ask(check.Id);
    }
}
