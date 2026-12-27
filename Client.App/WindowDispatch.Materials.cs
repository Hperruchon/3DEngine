using System.Text.Json;
using Client.App.Ui;
using Design.Contracts.Data;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Queries;

namespace Client.App;

// P0.548 (TASK-1727): the materials of the library and of the project, read only while the page « Matières » is open.
internal sealed partial class WindowDispatch
{
    private (object Session, long Version)? _materialsKey;
    private Task<IReadOnlyList<MaterialsTool.Card>>? _materials;

    public void ShowMaterials(long version)
    {
        if (_ui.Pieces.MaterialsTool is not { Open: true } tool)
            return;
        var session = _host.Session;
        if (_materialsKey != (session, version) && _materials is not { IsCompleted: false })
            (_materialsKey, _materials) = ((session, version), Task.Run(() => ReadMaterials(session)));
        if (_materials is { IsCompletedSuccessfully: true } read)
            tool.Show(read.Result);
    }

    private static async Task<IReadOnlyList<MaterialsTool.Card>> ReadMaterials(DocumentSession session)
    {
        var library = (await session.Query<LibraryInfo>(new GetLibraryQuery()).ConfigureAwait(false)).Result?.Sheets ?? [];
        var own = (await session.Query<DataSheetsInfo>(new GetDataSheetsQuery()).ConfigureAwait(false)).Result?.Sheets.Where(entry => entry.Sheet.Family == DataSheetRecord.Material).ToList() ?? [];
        var pairs = library.Where(sheet => sheet.Family == DataSheetRecord.SurfacePair).ToDictionary(sheet => sheet.Key, sheet => sheet.Values);
        var materials = library.Where(sheet => sheet.Family == DataSheetRecord.Material).ToList();
        // The sheet of the project is the one that the calculations read, so it comes before the sheet of the library with the same key.
        return
        [
            .. own.Select(entry => Card(entry.Sheet.Key, entry.Sheet.Name, entry.Sheet.Id, entry.Sheet.Text, entry.Values, materials.All(sheet => sheet.Key != entry.Sheet.Key))),
            .. materials.Where(sheet => own.All(entry => entry.Sheet.Key != sheet.Key)).Select(sheet => Card(sheet.Key, sheet.Name, null, sheet.Text, sheet.Values, false)),
        ];

        MaterialsTool.Card Card(string key, string name, Guid? id, string text, IReadOnlyList<DataValue> values, bool isOwn)
        {
            using var json = JsonDocument.Parse(text);
            var kind = json.RootElement.TryGetProperty("kind", out var word) ? word.GetString() : null;
            return new(key, name, kind ?? string.Empty, id, text, [.. values, .. Friction(MaterialsTool.FrictionSelf, key, key), .. Friction(MaterialsTool.FrictionSteel, key, "s235jr")], isOwn);
        }

        IEnumerable<DataValue> Friction(string line, string a, string b)
            => MaterialSurfaces.Pair(a, b) is { } pair && pairs.TryGetValue(pair, out var values) ? values.Where(value => value.Key == "friction").Select(value => value with { Key = line }) : [];
    }

    // One sheet is one step of the person.
    private void AddMaterial(AddMaterialAction action)
    {
        EndArms();
        var command = new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = Guid.NewGuid(), Sheet = action.Text };
        _steps.ExpectGroup([command.CommandId], command.GroupId.Value, StepTexts.StepName(command.Name));
        _line.Text = _actions.SendGroup([command]);
    }
}
