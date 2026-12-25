using Design.Contracts;
using Design.Contracts.Data;

namespace Design.Core.Queries;

// ADR-0604 item 3 (row B2.1, TASK-1205): the data sheets of the project.
public sealed record GetDataSheetsQuery : Query
{
    public override string Name => "GetDataSheets";
    public override int SchemaVersion => 1;
}

// One sheet: its record, and its values in effect. A value that is not in the list is not known.
public sealed record DataSheetEntry(DataSheetRecord Sheet, IReadOnlyList<DataValue> Values);

// Each sheet in the order of the log of its AddDataSheet.
public sealed record DataSheetsInfo(IReadOnlyList<DataSheetEntry> Sheets);
