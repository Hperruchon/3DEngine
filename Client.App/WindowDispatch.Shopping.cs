using Client.App.Ui;
using Design.Core.Queries;

namespace Client.App;

// ADR-0889: the list to buy is read away from the frame, and only while its page is open.
internal sealed partial class WindowDispatch
{
    private (object Session, long Version)? _shoppingKey;
    private Task<IReadOnlyList<ShoppingLine>>? _shopping;

    public void ShowShopping(long version)
    {
        if (_ui.Pieces.ShoppingTool is not { Open: true } tool)
            return;
        var session = _host.Session;
        if (_shoppingKey != (session, version) && _shopping is not { IsCompleted: false })
            (_shoppingKey, _shopping) = ((session, version), Task.Run(async () =>
                (await session.Query<ShoppingListInfo>(new GetShoppingListQuery()).ConfigureAwait(false)).Result?.Lines ?? throw new InvalidOperationException("The list to buy has no result.")));
        // A list of an older state of the project is not shown, so nobody writes it in a file.
        var ready = _shoppingKey == (session, version) && _shopping is { IsCompleted: true } ? _shopping : null;
        tool.Show(ready is { IsCompletedSuccessfully: true } ? ready.Result : null, ready is { IsCompletedSuccessfully: false });
    }
}
