using System.Numerics;

namespace Client.App.Ui;

internal sealed unsafe partial class WindowUi
{
    // Row B2.15 (TASK-0683): the fold of the selected part. A pad, a sketch, the images, and on a small display a card take its place.
    private void Fold(Vector2 displaySize, LiveBody? body, IReadOnlyList<EdgeValues.Value> values)
    {
        if (body is null || _sketchActive || Pieces.NumberPad.Pad is not null || Pieces.ImageControls.Shown
            || (Theme.Small(displaySize) && (Pieces.AnswerCard.Body is not null || Pieces.FunctionTool.Body is not null || Pieces.ProposalPanel.Open)))
        {
            Pieces.PartFold.Hide();
            return;
        }

        (string Item, string? Text)[] lines = [(FaceLabel, _face?.Text), (EdgeLabel, _face?.EdgeText), (SizeLabel, _dimensions ? _size : null)];
        var room = new Vector4(16f + _inset.X, PanelTop, displaySize.X - 16f - _inset.Z, displaySize.Y - 16f - _inset.W);
        var answer = Pieces.PartFold.Draw(new(room, TargetSize, body, SketchStep, [.. values.Where(value => value.Body == body.Id && !value.Reference && !value.Free).Select(value => (value, Pieces.SizeLabels.RowName(value)))],
            [.. lines.Where(line => line.Text is not null).Select(line => (line.Item, line.Text!))], _dimensions ? _hiddenToo : null), _items, _actions);
        if (answer.Value is { } pressed)
            Pieces.SizeLabels.Use(pressed, null, _sketchActive, _unit, _actions);
        _hiddenToo ^= answer.HiddenToo;
        _dropFocus |= answer.DropKeys;
    }
}
