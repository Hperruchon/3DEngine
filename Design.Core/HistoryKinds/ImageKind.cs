using Design.Contracts;
using Design.Contracts.Images;

namespace Design.Core.HistoryKinds;

// The images. ADR-0045 item 8: the record of an image is small, so its events carry it.
internal sealed class ImageKind : RecordKind<ImageRecord>
{
    public override string Name => "image";

    public override string Decisions => "ADR-0045 item 7";

    // Only an Undo removes a record of this kind.
    public override bool CommandRemoves => false;

    // ADR-0045 item 7: a change keeps the datum and the asset.
    protected override bool Keeps(ImageRecord before, ImageRecord after) => before.DatumId == after.DatumId && before.Asset == after.Asset;

    protected override Dictionary<string, object?> CreatedFields(ImageRecord image) => new()
    {
        ["imageId"] = image.Id,
        ["asset"] = image.Asset,
        ["datumId"] = image.DatumId,
        ["originU"] = image.OriginU,
        ["originV"] = image.OriginV,
        ["width"] = image.Width,
        ["height"] = image.Height,
        ["scale"] = image.Scale,
    };
}
