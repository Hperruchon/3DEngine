using Design.Contracts;
using Design.Contracts.Data;

namespace Design.Core.Queries;

// ADR-0604 item 9 (row B5.4, TASK-1207): the data sheets that come with the app. It reads nothing of the project.
public sealed record GetLibraryQuery : Query
{
    public override string Name => "GetLibrary";
    public override int SchemaVersion => 1;
}

// One sheet of the app. AddDataSheet takes its Text, and Hash is the hash of the copy in the project.
public sealed record LibrarySheet(string Family, string Key, int Version, string Name, string Hash, string Text, IReadOnlyList<DataValue> Values);

// Each sheet, in the order of the families and then of the keys.
public sealed record LibraryInfo(IReadOnlyList<LibrarySheet> Sheets);
