using Design.Contracts.Data;

namespace Design.Core.Data;

// ADR-0610 item 4 (row B7.1, TASK-1216): how much a made size can be wrong. The key of Error is the feature. Its low side is the half width of the
// best parts, and its high side is the one of the worst parts. The line is for a size above SizeFrom, up to and with SizeTo, in mm. An absent end
// has no limit.
public sealed record SizeError(string? SizeFrom, string? SizeTo, DataValue Error);
