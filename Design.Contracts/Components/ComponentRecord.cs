namespace Design.Contracts.Components;

// ADR-0812 item 1 (row S5.5, TASK-1634): one electric part of the project, such as a battery, a card or a servo. SheetId is a data sheet of the family
// "component" in the project, and it holds each number of the part. BodyId is the origin of the body of the part (BodyRecord.Origin), or null for a part with no
// drawing. The record stays when the body leaves. Settings holds what a person sets on this one part, in the order of the keys.
public sealed record ComponentRecord(Guid Id, string Name, Guid SheetId, Guid? BodyId, IReadOnlyList<ComponentSetting> Settings) : IDesignRecord;

// ADR-0812 item 2: one setting. The key is "address", "rowVolts" or "jumper", and the value is a text.
public sealed record ComponentSetting(string Key, string Value);
