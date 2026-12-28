using Design.Api.Http.Json;
using Design.Api.Http.Schema;
using Design.Core;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// GET /schema/diagnostics
//
// Per ADR-0008 §9 and TASK-0009 §7. Hand-mirrors Design.Core/DiagnosticCodes.cs.
// The P2 gate (TASK-0003) keeps DiagnosticCodes in sync with docs/diagnostics.md;
// the gate test in Design.Tests/Http/SchemaEndpointGateTests adds a third
// consumer that fails if a constant is missing from this mirror.
internal static class SchemaDiagnosticsEndpoint
{
    public static readonly IReadOnlyList<DiagnosticCodeEntry> Codes = new DiagnosticCodeEntry[]
    {
        new(DiagnosticCodes.CommandUnknown,        "Error",   "CMD"),
        new(DiagnosticCodes.CommandVersionStale,   "Error",   "CMD"),
        new(DiagnosticCodes.CommandBusBusy,        "Error",   "CMD"),
        new(DiagnosticCodes.CommandNothingToUndo,  "Error",   "CMD"), // ADR-0031 item 8, TASK-0093
        new(DiagnosticCodes.CommandNothingToRedo,  "Error",   "CMD"), // ADR-0031 item 8, TASK-0093
        new(DiagnosticCodes.CommandGroupMove,      "Error",   "CMD"), // TASK-0463
        new(DiagnosticCodes.QueryUnknown,          "Error",   "QRY"),
        new(DiagnosticCodes.QueryResultType,       "Error",   "QRY"), // TASK-0485
        new(DiagnosticCodes.ApiBadRequest,         "Error",   "API"),
        new(DiagnosticCodes.ApiWsInvalidSubscribe, "Error",   "API"),
        new(DiagnosticCodes.ApiWsLagged,           "Warning", "API"),
        new(DiagnosticCodes.ApiSubscriptionRemoved, "Warning", "API"),
        new(DiagnosticCodes.GeomCapMissing,        "Error",   "GEOM"),
        new(DiagnosticCodes.GeomInvalidParam,      "Error",   "GEOM"),
        new(DiagnosticCodes.GeomBodyNotFound,      "Error",   "GEOM"),
        new(DiagnosticCodes.GeomNativeOp,          "Error",   "GEOM"),
        new(DiagnosticCodes.GeomBodyFaulted,       "Error",   "GEOM"), // ADR-0058 item 3, TASK-0184
        new(DiagnosticCodes.GeomOperandFaulted,    "Warning", "GEOM"), // ADR-0401 item 1, TASK-0807
        new(DiagnosticCodes.GeomFacesFailed,       "Error",   "GEOM"), // ADR-0058 item 3, TASK-0184
        new(DiagnosticCodes.GeomBackendInit,       "Error",   "GEOM"),
        new(DiagnosticCodes.GeomQuaternionTooSmall, "Error",  "GEOM"),
        new(DiagnosticCodes.ValBodyNameInvalid,    "Error",   "VAL"), // ADR-0028 item 3, TASK-0085
        new(DiagnosticCodes.ApiNotSupported,       "Error",   "API"), // ADR-0030 item 4, TASK-0092
        new(DiagnosticCodes.ApiOpenPending,        "Error",   "API"), // ADR-0030 item 4, TASK-0099
        new(DiagnosticCodes.ApiProposalQueueFull,  "Error",   "API"), // TASK-0326
        new(DiagnosticCodes.ApiProposalNotFound,   "Error",   "API"), // TASK-0326
        new(DiagnosticCodes.ApiProposalClosed,     "Error",   "API"), // TASK-0326
        new(DiagnosticCodes.ApiProposalCommandKnown, "Error", "API"), // TASK-0331
        new(DiagnosticCodes.ApiProposalNotReversed, "Error", "API"), // TASK-0473
        new(DiagnosticCodes.ApiPreviewFailed,      "Error",   "API"), // TASK-0456
        new(DiagnosticCodes.ApiProposalResultChanged, "Warning", "API"), // TASK-0463
        new(DiagnosticCodes.ApiHostStopped,        "Error",   "API"), // TASK-0461
        new(DiagnosticCodes.ApiPictureLate,        "Error",   "API"), // TASK-1763
        new(DiagnosticCodes.ApiForkNotFound,       "Error",   "API"), // ADR-0220, TASK-0529
        new(DiagnosticCodes.ApiForkInReview,       "Error",   "API"), // ADR-0220, TASK-0529
        new(DiagnosticCodes.ApiForkFull,           "Error",   "API"), // ADR-0220, TASK-0529
        new(DiagnosticCodes.ApiForkFailed,         "Error",   "API"), // ADR-0220, TASK-0529
        new(DiagnosticCodes.ApiRunCompare, "Error", "API"), // ADR-0408 item 4, TASK-0823
        new(DiagnosticCodes.ApiPersonOnly,         "Error",   "API"), // ADR-0223, TASK-0533
        new(DiagnosticCodes.IoBackendMismatch,     "Error",   "IO"),  // ADR-0015 item 6, TASK-0091
        new(DiagnosticCodes.IoNotEncodable,        "Error",   "IO"),  // ADR-0015 item 4, TASK-0091
        new(DiagnosticCodes.IoWriteFailed,         "Error",   "IO"),  // ADR-0015 item 4, TASK-0091
        new(DiagnosticCodes.IoLoadFailed,          "Error",   "IO"),  // ADR-0015 item 8, TASK-0091
        new(DiagnosticCodes.IoSaveFailed,          "Error",   "IO"),  // ADR-0015 item 9, TASK-0091
        new(DiagnosticCodes.IoCompleteRefused,     "Error",   "IO"),  // ADR-0826 item 3, TASK-1659
        new(DiagnosticCodes.IoTruncated,           "Warning", "IO"),  // ADR-0015 item 8, TASK-0091
        new(DiagnosticCodes.IoBackendVersion,      "Warning", "IO"),  // ADR-0015 item 6, TASK-0091
        new(DiagnosticCodes.IoOldFileKept,         "Warning", "IO"),  // ADR-0015 item 9, TASK-0251
        new(DiagnosticCodes.SketchNotFound,        "Error",   "SKETCH"), // ADR-0033 item 6, TASK-0100
        new(DiagnosticCodes.SketchDatumNotFound,   "Error",   "SKETCH"), // ADR-0033 item 6, TASK-0100
        new(DiagnosticCodes.SketchItemNotFound,    "Error",   "SKETCH"), // ADR-0033 item 6, TASK-0100
        new(DiagnosticCodes.SketchLineInvalid,     "Error",   "SKETCH"), // ADR-0033 item 6, TASK-0100
        new(DiagnosticCodes.SketchConstraintInvalid, "Error", "SKETCH"), // ADR-0033 item 6, TASK-0100
        new(DiagnosticCodes.SketchNameInvalid,     "Error",   "SKETCH"), // ADR-0033 items 4 and 6, TASK-0100
        new(DiagnosticCodes.SketchProfileInvalid,  "Error",   "SKETCH"), // ADR-0036 item 4, TASK-0103
        new(DiagnosticCodes.SketchRebuildFailed,   "Warning", "SKETCH"), // ADR-0037 item 6, TASK-0108
        new(DiagnosticCodes.SketchExtrudeConsumed, "Warning", "SKETCH"), // ADR-0037 item 7, TASK-0108
        new(DiagnosticCodes.SketchIdInUse,         "Error",   "SKETCH"), // finding E86, TASK-0106
        new(DiagnosticCodes.SketchHoldDropped,     "Warning", "SKETCH"), // finding E87, TASK-0106
        new(DiagnosticCodes.SketchCurveInvalid,    "Error",   "SKETCH"), // phase K2d, TASK-0117
        new(DiagnosticCodes.AssetTooLarge,         "Error",   "ASSET"), // ADR-0044 item 3, TASK-0147
        new(DiagnosticCodes.AssetBadName,          "Error",   "ASSET"), // ADR-0044 item 1, TASK-0147
        new(DiagnosticCodes.AssetNotFound,         "Error",   "ASSET"), // ADR-0044 item 2, TASK-0147
        new(DiagnosticCodes.AssetCorrupt,          "Error",   "ASSET"), // ADR-0044 item 2, TASK-0147
        new(DiagnosticCodes.AssetWriteFailed,      "Error",   "ASSET"), // ADR-0044 item 2, TASK-0147
        new(DiagnosticCodes.AssetReadFailed,       "Error",   "ASSET"), // finding E114, TASK-0149
        new(DiagnosticCodes.ImageNotFound,         "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageIdInUse,          "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageAssetInvalid,     "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageDatumNotFound,    "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageSizeInvalid,      "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageScaleInvalid,     "Error",   "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.ImageCalibrationInvalid, "Error", "IMAGE"), // ADR-0045 item 6, TASK-0152
        new(DiagnosticCodes.FeatureIdInUse,        "Error",   "FEATURE"), // ADR-0049 item 2, TASK-0163
        new(DiagnosticCodes.FeatureNotFound,       "Error",   "FEATURE"), // ADR-0049 item 2, TASK-0163
        new(DiagnosticCodes.FeatureRebuildFailed,  "Warning", "FEATURE"), // ADR-0049 item 5, TASK-0163
        new(DiagnosticCodes.FeatureNotRemovable,   "Error",   "FEATURE"), // ADR-0609 item 4, TASK-1214
        new(DiagnosticCodes.FeatureSizeIdInUse,       "Error",   "FEATURE"), // ADR-0245 item 2, TASK-0558
        new(DiagnosticCodes.FeatureSizeNotFound,      "Error",   "FEATURE"), // ADR-0245 item 2, TASK-0558
        new(DiagnosticCodes.FeatureSizeRebuildFailed, "Warning", "FEATURE"), // ADR-0245 item 5, TASK-0558
        new(DiagnosticCodes.DatumIdInUse,          "Error",   "DATUM"), // ADR-0051 item 7, TASK-0166
        new(DiagnosticCodes.DatumReferenceInvalid, "Error",   "DATUM"), // ADR-0051 item 7, TASK-0166
        new(DiagnosticCodes.DatumNameInvalid,      "Error",   "DATUM"), // ADR-0051 item 7, TASK-0166
        new(DiagnosticCodes.DatumNotFound,         "Error",   "DATUM"), // ADR-0051 item 7, TASK-0166
        new(DiagnosticCodes.DatumReferenceFailed,  "Warning", "DATUM"), // ADR-0051 item 6, TASK-0166
        new(DiagnosticCodes.DatumFaceNotFound,     "Error",   "DATUM"), // ADR-0053 item 2, TASK-0171
        new(DiagnosticCodes.SketchReferenceInvalid, "Error",  "SKETCH"), // ADR-0052 item 7, TASK-0167
        new(DiagnosticCodes.SketchReferenceCycle,  "Error",   "SKETCH"), // ADR-0052 item 7, TASK-0167
        new(DiagnosticCodes.SketchReferenceFailed, "Warning", "SKETCH"), // ADR-0052 item 8, TASK-0167
        new(DiagnosticCodes.ExportRange,           "Error",   "EXPORT"), // finding E121, TASK-0160
        new(DiagnosticCodes.ExportTooLarge,        "Error",   "EXPORT"), // finding E121, TASK-0160
        new(DiagnosticCodes.ExportWriteFailed,     "Error",   "EXPORT"), // finding E122, TASK-0160
        new(DiagnosticCodes.StlTruncated,          "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.StlSyntax,             "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.StlNotFinite,          "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.StlEmpty,              "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.StlTooLarge,           "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.StlAsset,              "Error",   "STL"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.MeshUnsupported,       "Error",   "MESH"), // ADR-0083, TASK-0258
        new(DiagnosticCodes.CageInvalid,           "Error",   "CAGE"), // ADR-0879, TASK-1740
        new(DiagnosticCodes.CageItemNotFound,      "Error",   "CAGE"), // ADR-0879, TASK-1740
        new(DiagnosticCodes.CageLimit,             "Error",   "CAGE"), // ADR-0879, TASK-1740
        new(DiagnosticCodes.FreeUnsupported,       "Error",   "FREE"), // ADR-0879, TASK-1740
        new(DiagnosticCodes.FreeFaceGone,          "Warning", "FREE"), // ADR-0891, TASK-1760
        new(DiagnosticCodes.ExportBodyFailed,      "Error",   "EXPORT"), // ADR-0070 item 3, TASK-0200
        new(DiagnosticCodes.ExportKindRefused,     "Error",   "EXPORT"), // finding E155, TASK-0224
        new(DiagnosticCodes.CommandKindRefused,    "Error",   "CMD"), // ADR-0071 item 2, TASK-0202
        new(DiagnosticCodes.CommandFieldMissing,   "Error",   "CMD"), // finding E163, TASK-0242
        new(DiagnosticCodes.AssemblyReferenceInvalid, "Error", "ASSEMBLY"), // ADR-0071 item 3, TASK-0202
        new(DiagnosticCodes.AssemblyIdInUse,       "Error",   "ASSEMBLY"), // ADR-0071 item 3, TASK-0202
        new(DiagnosticCodes.CheckTravelInvalid,    "Error",   "CHECK"), // ADR-0195 item 5, TASK-0490
        new(DiagnosticCodes.CheckPoseInvalid,      "Error",   "CHECK"), // ADR-0215 items 1, 3 and 4, TASK-0524
        new(DiagnosticCodes.CheckEnvelopeInvalid,  "Error",   "CHECK"), // ADR-0201 items 1 and 2, TASK-0500
        new(DiagnosticCodes.CheckGroupInvalid,     "Error",   "CHECK"), // ADR-0200 item 1, TASK-0499
        new(DiagnosticCodes.CheckForceInvalid,     "Error",   "CHECK"), // row S4.1, TASK-1617
        new(DiagnosticCodes.ValBodyRoleInvalid,    "Error",   "VAL"), // ADR-0197 item 2, TASK-0494
        new(DiagnosticCodes.ExportNotPrint,        "Error",   "EXPORT"), // ADR-0197 item 3, TASK-0494
        new(DiagnosticCodes.ExportMeshOpen,        "Error",   "EXPORT"), // ADR-0197 item 4, TASK-0494
        new(DiagnosticCodes.ExportMeshDegenerate,  "Error",   "EXPORT"), // ADR-0197 item 4, TASK-0494
        new(DiagnosticCodes.ExportUrdfInvalid,     "Error",   "EXPORT"), // ADR-0211 items 3 and 4, TASK-0518
        new(DiagnosticCodes.JointIdInUse,          "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointNotFound,         "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointInvalid,          "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointConnectorInvalid, "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointParentInUse,      "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointLoop,             "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointLimit,            "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.JointPlaced,           "Error",   "JOINT"), // ADR-0193 item 8, TASK-0479
        new(DiagnosticCodes.InstanceConsumed,      "Error",   "INSTANCE"), // TASK-0578
        new(DiagnosticCodes.InstanceSourceGone,    "Warning", "INSTANCE"), // TASK-0578
        new(DiagnosticCodes.InstanceExpected,      "Error",   "INSTANCE"), // TASK-0581
        new(DiagnosticCodes.JointKindUnsupported,  "Error",   "JOINT"), // ADR-0231 item 5, TASK-0543
        new(DiagnosticCodes.RequirementIdInUse,    "Error",   "REQUIREMENT"), // ADR-0226 item 8, TASK-0538
        new(DiagnosticCodes.RequirementNotFound,   "Error",   "REQUIREMENT"), // ADR-0226 item 8, TASK-0538
        new(DiagnosticCodes.RequirementInvalid,    "Error",   "REQUIREMENT"), // ADR-0226 item 8, TASK-0538
        new(DiagnosticCodes.RequirementReferenceInvalid, "Error", "REQUIREMENT"), // ADR-0226 item 8, TASK-0538
        new(DiagnosticCodes.GroupIdInUse, "Error", "GROUP"), // ADR-0235 item 7, TASK-0547
        new(DiagnosticCodes.GroupNotFound, "Error", "GROUP"), // ADR-0235 item 7, TASK-0547
        new(DiagnosticCodes.GroupInvalid, "Error", "GROUP"), // ADR-0235 item 7, TASK-0547
        new(DiagnosticCodes.ContactIdInUse, "Error", "CONTACT"), // ADR-0254 item 2, TASK-0570
        new(DiagnosticCodes.ContactNotFound, "Error", "CONTACT"), // ADR-0254 item 2, TASK-0570
        new(DiagnosticCodes.ContactInvalid, "Error", "CONTACT"), // ADR-0254 item 2, TASK-0570
        new(DiagnosticCodes.ScrewIdInUse, "Error", "SCREW"), // ADR-0255 item 2, TASK-0571
        new(DiagnosticCodes.ScrewNotFound, "Error", "SCREW"), // ADR-0255 item 2, TASK-0571
        new(DiagnosticCodes.ScrewInvalid, "Error", "SCREW"), // ADR-0255 item 2, TASK-0571
        new(DiagnosticCodes.HardwareIdInUse, "Error", "HARDWARE"), // ADR-0876 item 2, TASK-1737
        new(DiagnosticCodes.HardwareNotFound, "Error", "HARDWARE"), // ADR-0876 item 2, TASK-1737
        new(DiagnosticCodes.HardwareInvalid, "Error", "HARDWARE"), // ADR-0876 item 2, TASK-1737
        new(DiagnosticCodes.FasteningIdInUse, "Error", "FASTENING"), // ADR-0881 item 3, TASK-1743
        new(DiagnosticCodes.FasteningNotFound, "Error", "FASTENING"), // ADR-0881 item 3, TASK-1743
        new(DiagnosticCodes.FasteningInvalid, "Error", "FASTENING"), // ADR-0881 item 3, TASK-1743
        new(DiagnosticCodes.FasteningNotJudged, "Warning", "FASTENING"), // ADR-0881, TASK-1743
        new(DiagnosticCodes.FitIdInUse, "Error", "FIT"), // ADR-0298 item 2, TASK-0659
        new(DiagnosticCodes.FitNotFound, "Error", "FIT"), // ADR-0298 item 2, TASK-0659
        new(DiagnosticCodes.FitInvalid, "Error", "FIT"), // ADR-0298 item 2, TASK-0659
        new(DiagnosticCodes.DataIdInUse, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.DataNotFound, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.DataInUse, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.DataValueInvalid, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.DataSheetInvalid, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.DataSheetTooLarge, "Error", "DATA"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.MakingBodyNotFound, "Error", "MAKING"), // ADR-0604 item 8, TASK-1205
        new(DiagnosticCodes.MakingMassInvalid, "Error", "MAKING"), // ADR-0805 item 1, TASK-1622
        new(DiagnosticCodes.MotorJointKind, "Error", "MOTOR"), // ADR-0807 item 1, TASK-1626
        new(DiagnosticCodes.MotorJointTaken, "Error", "MOTOR"), // ADR-0807 item 1, TASK-1626
        new(DiagnosticCodes.MotorNotFound, "Error", "MOTOR"), // ADR-0807 item 1, TASK-1626
        new(DiagnosticCodes.MotorInvalid, "Error", "MOTOR"), // ADR-0807 item 1, TASK-1626
        new(DiagnosticCodes.SpringNotFound, "Error", "SPRING"), // ADR-0807 item 2, TASK-1626
        new(DiagnosticCodes.SpringInvalid, "Error", "SPRING"), // ADR-0807 item 2, TASK-1626
        new(DiagnosticCodes.TransmissionNotFound, "Error", "TRANSMISSION"), // ADR-0807 item 3, TASK-1626
        new(DiagnosticCodes.TransmissionInvalid, "Error", "TRANSMISSION"), // ADR-0807 item 3, TASK-1626
        new(DiagnosticCodes.MotionNotFound, "Error", "MOTION"), // ADR-0808 item 1, TASK-1627
        new(DiagnosticCodes.MotionInvalid, "Error", "MOTION"), // ADR-0808 item 1, TASK-1627
        new(DiagnosticCodes.MotionConditionsInvalid, "Error", "MOTION"), // ADR-0854 item 1, TASK-1700
        new(DiagnosticCodes.MotionTrialNotFound, "Error", "MOTION"), // ADR-0854 item 3, TASK-1700
        new(DiagnosticCodes.MotionOrderInvalid, "Error", "MOTION"), // ADR-0808 item 2, TASK-1627
        new(DiagnosticCodes.MotionNoHolder, "Error", "MOTION"), // ADR-0808 item 3, TASK-1627
        new(DiagnosticCodes.MotionNotSolved, "Warning", "MOTION"), // ADR-0815 items 3 and 6, TASK-1640
        new(DiagnosticCodes.MotionStep, "Warning", "MOTION"), // ADR-0815 items 3 and 6, TASK-1640
        new(DiagnosticCodes.MotionOutOfRange, "Warning", "MOTION"), // ADR-0815 items 3 and 6, TASK-1640
        new(DiagnosticCodes.MotionNearLimit, "Warning", "MOTION"), // ADR-0815 items 3 and 6, TASK-1640
        new(DiagnosticCodes.MotionResultNotSaved, "Warning", "MOTION"), // ADR-0815 items 3 and 6, TASK-1640
        new(DiagnosticCodes.FloorInvalid, "Error", "FLOOR"), // ADR-0810 item 1, TASK-1632
        new(DiagnosticCodes.FloorNotFound, "Error", "FLOOR"), // ADR-0810 item 1, TASK-1632
        new(DiagnosticCodes.FloorFrictionUnknown, "Warning", "FLOOR"), // ADR-0810 item 4, TASK-1632
        new(DiagnosticCodes.ContactShapeInvalid, "Error", "CONTACT"), // ADR-0810 item 2, TASK-1632
        new(DiagnosticCodes.ComponentNotFound, "Error", "COMPONENT"), // ADR-0812 item 1, TASK-1634
        new(DiagnosticCodes.ComponentIdInUse, "Error", "COMPONENT"), // ADR-0812 item 1, TASK-1634
        new(DiagnosticCodes.ComponentInvalid, "Error", "COMPONENT"), // ADR-0812 items 1 and 2, TASK-1634
        new(DiagnosticCodes.StrengthInvalid, "Error", "STRENGTH"), // ADR-0814 item 2, TASK-1639
        new(DiagnosticCodes.StrengthNotFound, "Error", "STRENGTH"), // ADR-0814 item 2, TASK-1639
        new(DiagnosticCodes.StrengthMemory, "Warning", "STRENGTH"), // ADR-0837 item 4, TASK-1673
        new(DiagnosticCodes.StrengthIdInUse, "Error", "STRENGTH"), // ADR-0814 item 2, TASK-1639
        new(DiagnosticCodes.SavedViewInvalid, "Error", "SAVEDVIEW"), // ADR-0317 item 3, TASK-0695
        new(DiagnosticCodes.SavedViewNotFound, "Error", "SAVEDVIEW"), // ADR-0317 item 3, TASK-0695
        new(DiagnosticCodes.SavedViewIdInUse, "Error", "SAVEDVIEW"), // ADR-0317 item 3, TASK-0695
        new(DiagnosticCodes.WiringPinNotFound, "Error", "WIRING"), // ADR-0813 items 2, 4 and 5, TASK-1635
        new(DiagnosticCodes.WiringSamePin, "Error", "WIRING"), // ADR-0813 item 4, TASK-1635
        new(DiagnosticCodes.WiringExists, "Error", "WIRING"), // ADR-0813 item 4, TASK-1635
        new(DiagnosticCodes.WiringNotFound, "Error", "WIRING"), // ADR-0813 item 6, TASK-1635
        new(DiagnosticCodes.WiringCarrier, "Error", "WIRING"), // ADR-0813 items 1 and 5, TASK-1635
        new(DiagnosticCodes.WiringLimit, "Error", "WIRING"), // ADR-0813 item 4, TASK-1635
        new(DiagnosticCodes.WiringInvalid, "Error", "WIRING"), // ADR-0813 items 1 to 3, TASK-1635
        new(DiagnosticCodes.WiringPathInvalid, "Error", "WIRING"), // ADR-0834 item 2, TASK-1669
        new(DiagnosticCodes.MakingDownInvalid, "Error", "MAKING"), // ADR-0610 item 2, TASK-1216
        new(DiagnosticCodes.RunNotFound, "Error", "RUN"), // ADR-0605 item 7, TASK-1206
        new(DiagnosticCodes.RunQuery, "Error", "RUN"), // ADR-0605 item 7, TASK-1206
        new(DiagnosticCodes.RunBusy, "Error", "RUN"), // ADR-0605 item 7, TASK-1206
        new(DiagnosticCodes.RunFailed, "Error", "RUN"), // ADR-0605 item 7, TASK-1206
        new(DiagnosticCodes.GroupMemberHeld, "Error", "GROUP"), // ADR-0235 item 7, TASK-0547
        new(DiagnosticCodes.JointFollowConflict, "Error", "JOINT"), // ADR-0236 item 2, TASK-0549
        new(DiagnosticCodes.JointLaterParent, "Error", "JOINT"), // ADR-0237 item 5, TASK-0550
        new(DiagnosticCodes.JointParentsUnsupported, "Error", "JOINT"), // ADR-0237 item 6, TASK-0550
        new(DiagnosticCodes.HoleFaceNotFound,      "Error",   "HOLE"), // ADR-0198 item 2, TASK-0496
        new(DiagnosticCodes.HoleFaceCurved,        "Error",   "HOLE"), // ADR-0198 item 2, TASK-0496
        new(DiagnosticCodes.HolePointOffFace,      "Error",   "HOLE"), // ADR-0198 item 2, TASK-0496
        new(DiagnosticCodes.EdgeInvalid,           "Error",   "EDGE"), // ADR-0301 item 5, TASK-0662
        new(DiagnosticCodes.EdgeCorner,            "Error",   "EDGE"), // ADR-0301 item 5, TASK-0662
        new(DiagnosticCodes.EdgeNoRoom,            "Error",   "EDGE"), // ADR-0301 item 5, TASK-0662
        new(DiagnosticCodes.RepeatFaceNotFound,    "Error",   "REPEAT"), // ADR-0606 item 5, TASK-1209
        new(DiagnosticCodes.RepeatFaceCurved,      "Error",   "REPEAT"), // ADR-0606 item 5, TASK-1209
        new(DiagnosticCodes.RepeatValueInvalid,    "Error",   "REPEAT"), // ADR-0606 item 6, TASK-1209
        new(DiagnosticCodes.RepeatNoRoom,          "Error",   "REPEAT"), // ADR-0606 item 6, TASK-1209
        new(DiagnosticCodes.RepeatTooMany,         "Error",   "REPEAT"), // ADR-0606 item 6, TASK-1209
        new(DiagnosticCodes.RepeatNotWhole,        "Error",   "REPEAT"), // ADR-0606 items 7 and 8, TASK-1209
        new(DiagnosticCodes.RepeatCut,             "Warning", "REPEAT"), // ADR-0606 item 9, TASK-1209
        new(DiagnosticCodes.RepeatNotFound,        "Error",   "REPEAT"), // ADR-0606 item 11, TASK-1219
        new(DiagnosticCodes.RepeatIdInUse,         "Error",   "REPEAT"), // ADR-0606 item 11, TASK-1219
        new(DiagnosticCodes.HollowInvalid,         "Error",   "HOLLOW"), // ADR-0607 item 5, TASK-1210
        new(DiagnosticCodes.HollowForm,            "Error",   "HOLLOW"), // ADR-0607 item 4, TASK-1210
        new(DiagnosticCodes.HollowSharpCorner,     "Warning", "HOLLOW"), // ADR-0608 item 5, TASK-1211
        new(DiagnosticCodes.LidInvalid,            "Error",   "LID"), // ADR-0616 item 3, TASK-1225
        new(DiagnosticCodes.LidNoRoom,             "Error",   "LID"), // ADR-0616 item 3, TASK-1225
        new(DiagnosticCodes.LidNotFound,           "Error",   "LID"), // ADR-0616 item 3, TASK-1225
        new(DiagnosticCodes.TongueInvalid,         "Error",   "TONGUE"), // ADR-0315, TASK-0693
        new(DiagnosticCodes.TongueNoRoom,          "Error",   "TONGUE"), // ADR-0315, TASK-0693
        new(DiagnosticCodes.TongueNotFound,        "Error",   "TONGUE"), // ADR-0315, TASK-0693
        new(DiagnosticCodes.TongueNotJudged,       "Warning", "TONGUE"), // ADR-0315 item 7, TASK-1704
        new(DiagnosticCodes.MirrorPlane,           "Error",   "MIRROR"), // TASK-1227
        new(DiagnosticCodes.MirrorEmpty,           "Error",   "MIRROR"), // TASK-1227
        new(DiagnosticCodes.MirrorApart,           "Error",   "MIRROR"), // TASK-1227
        new(DiagnosticCodes.LookInvalid,           "Error",   "LOOK"), // ADR-0874 item 2, TASK-1734
        new(DiagnosticCodes.LookDropped,           "Info",    "LOOK"), // ADR-0874 item 3, TASK-1734
        new(DiagnosticCodes.SheetNotFound,         "Error",   "SHEET"), // ADR-0153 item 6, TASK-0389
        new(DiagnosticCodes.SheetInvalid,          "Error",   "SHEET"), // ADR-0153 item 6, TASK-0389
        new(DiagnosticCodes.SheetIdInUse,          "Error",   "SHEET"), // ADR-0153 item 6, TASK-0389
        new(DiagnosticCodes.SheetViewNotFound,     "Error",   "SHEET"), // ADR-0155 item 6, TASK-0393
        new(DiagnosticCodes.SheetViewInvalid,      "Error",   "SHEET"), // ADR-0155 item 6, TASK-0393
        new(DiagnosticCodes.SheetDimensionNotFound, "Error",  "SHEET"), // ADR-0158 item 5, TASK-0395
        new(DiagnosticCodes.SheetDimensionInvalid, "Error",   "SHEET"), // ADR-0158 item 5, TASK-0395
        new(DiagnosticCodes.SheetSourceNotFound,   "Error",   "SHEET"), // ADR-0158 item 5, TASK-0395
        new(DiagnosticCodes.SheetFrameInvalid,     "Error",   "SHEET"), // ADR-0166 item 1, TASK-0406
        new(DiagnosticCodes.SheetTitleInvalid,     "Error",   "SHEET"), // ADR-0179 item 2, TASK-0428
        new(DiagnosticCodes.MeasureNameNotFound,   "Error",   "MEASURE"), // phase K15a, TASK-0432
        new(DiagnosticCodes.MeasureCurved,         "Error",   "MEASURE"), // phase K15a, TASK-0432
        new(DiagnosticCodes.CheckPairInvalid,      "Error",   "CHECK"), // phase K11, TASK-0436
        new(DiagnosticCodes.CheckWorkLimit,        "Error",   "CHECK"), // phase P0.174, TASK-0438
        new(DiagnosticCodes.CheckLimitInvalid,     "Error",   "CHECK"), // ADR-0252 item 2, phase K30b, TASK-0568
        new(DiagnosticCodes.NamedSizeFormula, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeUnit, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeCircle, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeLimit, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeCount, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeName, "Error", "NAMEDSIZE"), // ADR-0878, TASK-1739
        new(DiagnosticCodes.NamedSizeUsed, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeField, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeLinked, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeNotFound, "Error", "NAMEDSIZE"),
        new(DiagnosticCodes.NamedSizeNotFollowed, "Warning", "NAMEDSIZE"),
    };

    public static IResult Handle() => Results.Json(Codes, ApiJson.Options);
}
