using Design.Contracts;
using Codes = Design.Core.DiagnosticCodes;

namespace Client.App;

// Row P0.278 (TASK-1204, ADR-0800): the sentence that a person reads for a code of the design side. The code is the same in each
// language. The English text is the message of the design side, which gives the values too; the French text comes from the code.
// ReasonTextsTests refuses a code with no sentence.
internal static class ReasonTexts
{
    // The code and its sentence, as "E-JOINT-LOOP: ...".
    public static string Line(ErrorDetail? error) => Line(error?.Code, error?.Message);

    public static string Line(string? code, string? message) => WindowTexts.Say("reason.line", code, Of(code, message));

    public static string Of(ErrorDetail? error) => Of(error?.Code, error?.Message);

    public static string Of(string? code, string? message) => WindowTexts.Say(Key(code) ?? "reason.other", message);

    // The key of the sentence of a code, or null for a code that has none.
    internal static string? Key(string? code) => code switch
    {
        Codes.CommandUnknown => "reason.command-unknown",
        Codes.CommandVersionStale => "reason.version-stale",
        Codes.CommandBusBusy => "reason.bus-busy",
        Codes.CommandNothingToUndo => "reason.nothing-to-undo",
        Codes.CommandNothingToRedo => "reason.nothing-to-redo",
        Codes.CommandGroupMove => "reason.group-move",
        Codes.CommandKindRefused or Codes.ExportKindRefused => "reason.kind-refused",
        Codes.CommandFieldMissing => "reason.field-missing",
        Codes.AssemblyIdInUse or Codes.ContactIdInUse or Codes.DatumIdInUse or Codes.FeatureIdInUse or Codes.FeatureSizeIdInUse or Codes.FitIdInUse
            or Codes.GroupIdInUse or Codes.ImageIdInUse or Codes.JointIdInUse or Codes.RequirementIdInUse or Codes.ScrewIdInUse
            or Codes.SheetIdInUse or Codes.SketchIdInUse => "reason.id-in-use",
        Codes.GeomCapMissing => "reason.cap-missing",
        Codes.GeomInvalidParam or Codes.GeomQuaternionTooSmall => "reason.value-invalid",
        Codes.GeomBodyNotFound => "reason.body-not-found",
        Codes.GeomNativeOp => "reason.shape-failed",
        Codes.GeomBackendInit => "reason.backend",
        Codes.GeomBodyFaulted => "reason.body-faulted",
        Codes.GeomFacesFailed => "reason.faces-failed",
        Codes.ValBodyNameInvalid or Codes.SketchNameInvalid or Codes.DatumNameInvalid or Codes.SheetTitleInvalid => "reason.name-invalid",
        Codes.ValBodyRoleInvalid => "reason.role-invalid",
        Codes.IoBackendMismatch => "reason.backend-mismatch",
        Codes.IoNotEncodable => "reason.not-encodable",
        Codes.IoWriteFailed => "reason.write-failed",
        Codes.IoLoadFailed => "reason.load-failed",
        Codes.IoSaveFailed => "reason.save-failed",
        Codes.IoTruncated => "reason.truncated",
        Codes.IoBackendVersion => "reason.backend-version",
        Codes.IoOldFileKept => "reason.old-file-kept",
        Codes.SketchNotFound => "reason.sketch-not-found",
        Codes.SketchDatumNotFound or Codes.DatumNotFound or Codes.ImageDatumNotFound => "reason.datum-not-found",
        Codes.SketchItemNotFound => "reason.sketch-item-not-found",
        Codes.SketchLineInvalid => "reason.sketch-line",
        Codes.SketchCurveInvalid => "reason.sketch-curve",
        Codes.SketchConstraintInvalid => "reason.sketch-constraint",
        Codes.SketchProfileInvalid => "reason.sketch-profile",
        Codes.SketchHoldDropped => "reason.sketch-hold",
        Codes.SketchRebuildFailed or Codes.FeatureRebuildFailed or Codes.FeatureSizeRebuildFailed => "reason.rebuild-failed",
        Codes.SketchExtrudeConsumed => "reason.extrude-consumed",
        Codes.SketchReferenceInvalid or Codes.DatumReferenceInvalid => "reason.reference-invalid",
        Codes.SketchReferenceFailed or Codes.DatumReferenceFailed => "reason.reference-failed",
        Codes.SketchReferenceCycle => "reason.reference-cycle",
        Codes.DatumFaceNotFound => "reason.no-flat-face",
        Codes.AssetTooLarge => "reason.asset-too-large",
        Codes.AssetNotFound or Codes.AssetBadName or Codes.ImageAssetInvalid or Codes.StlAsset => "reason.asset-not-found",
        Codes.AssetCorrupt => "reason.asset-corrupt",
        Codes.AssetWriteFailed => "reason.asset-write",
        Codes.AssetReadFailed => "reason.asset-read",
        Codes.ImageNotFound => "reason.image-not-found",
        Codes.ImageSizeInvalid => "reason.image-size",
        Codes.ImageScaleInvalid or Codes.ImageCalibrationInvalid => "reason.image-calibration",
        Codes.FeatureNotFound or Codes.FeatureSizeNotFound => "reason.feature-not-found",
        Codes.ExportRange => "reason.export-range",
        Codes.ExportNotPrint => "reason.export-not-print",
        Codes.ExportMeshOpen => "reason.export-open",
        Codes.ExportMeshDegenerate => "reason.export-degenerate",
        Codes.ExportTooLarge => "reason.export-too-large",
        Codes.ExportWriteFailed => "reason.export-write",
        Codes.ExportUrdfInvalid => "reason.export-urdf",
        Codes.ExportBodyFailed => "reason.export-body",
        Codes.StlTruncated or Codes.StlSyntax or Codes.StlNotFinite => "reason.stl-damaged",
        Codes.StlEmpty => "reason.stl-empty",
        Codes.StlTooLarge => "reason.stl-too-large",
        Codes.MeshUnsupported => "reason.mesh",
        Codes.AssemblyReferenceInvalid => "reason.part-reference",
        Codes.SheetNotFound => "reason.sheet-not-found",
        Codes.SheetInvalid => "reason.sheet-invalid",
        Codes.SheetViewNotFound => "reason.view-not-found",
        Codes.SheetViewInvalid or Codes.SheetFrameInvalid => "reason.view-invalid",
        Codes.SheetDimensionNotFound or Codes.SheetSourceNotFound => "reason.dimension-not-found",
        Codes.SheetDimensionInvalid => "reason.dimension-invalid",
        Codes.MeasureNameNotFound => "reason.face-not-found",
        Codes.MeasureCurved => "reason.measure-curved",
        Codes.CheckPairInvalid or Codes.CheckGroupInvalid => "reason.check-bodies",
        Codes.CheckWorkLimit => "reason.check-work",
        Codes.CheckLimitInvalid => "reason.check-limit",
        Codes.CheckTravelInvalid => "reason.check-travel",
        Codes.CheckPoseInvalid => "reason.check-pose",
        Codes.CheckEnvelopeInvalid => "reason.check-envelope",
        Codes.JointNotFound => "reason.joint-not-found",
        Codes.JointInvalid => "reason.joint-invalid",
        Codes.JointConnectorInvalid => "reason.joint-connector",
        Codes.JointParentInUse => "reason.joint-parent",
        Codes.JointLoop => "reason.joint-loop",
        Codes.JointLimit => "reason.joint-limit",
        Codes.JointPlaced => "reason.joint-placed",
        Codes.JointFollowConflict => "reason.joint-conflict",
        Codes.JointLaterParent => "reason.joint-later",
        Codes.JointParentsUnsupported => "reason.joint-parents",
        Codes.JointKindUnsupported => "reason.joint-kind",
        Codes.InstanceConsumed => "reason.copy-consumed",
        Codes.InstanceSourceGone => "reason.copy-source",
        Codes.InstanceExpected => "reason.copy-expected",
        Codes.RequirementNotFound => "reason.requirement-not-found",
        Codes.RequirementInvalid or Codes.RequirementReferenceInvalid => "reason.requirement-invalid",
        Codes.GroupNotFound => "reason.group-not-found",
        Codes.GroupInvalid => "reason.group-invalid",
        Codes.GroupMemberHeld => "reason.group-held",
        Codes.ContactNotFound => "reason.contact-not-found",
        Codes.ContactInvalid => "reason.contact-invalid",
        Codes.ScrewNotFound => "reason.screw-not-found",
        Codes.ScrewInvalid => "reason.screw-invalid",
        Codes.FitNotFound => "reason.fit-not-found",
        Codes.FitInvalid => "reason.fit-invalid",
        Codes.HoleFaceNotFound => "reason.hole-face",
        Codes.HoleFaceCurved => "reason.hole-curved",
        Codes.HolePointOffFace => "reason.hole-point",
        _ => null,
    };
}
