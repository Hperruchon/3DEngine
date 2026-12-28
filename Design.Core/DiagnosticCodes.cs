namespace Design.Core;

// Seed diagnostic codes per TASK-0001. Mirrors docs/diagnostics.md.
// Append-only: codes never change meaning once shipped.
public static class DiagnosticCodes
{
    public const string CommandUnknown = "E-CMD-UNKNOWN";
    public const string CommandVersionStale = "E-CMD-VERSION-STALE";
    public const string CommandBusBusy = "E-CMD-BUS-BUSY";

    // ADR-0031 item 8: an Undo with no step to reverse, and a Redo with no undone step.
    public const string CommandNothingToUndo = "E-CMD-NOTHING-TO-UNDO";
    public const string CommandNothingToRedo = "E-CMD-NOTHING-TO-REDO";

    // ADR-0188 item 4 (phase P16, TASK-0463): an Undo or a Redo with a group; a group holds steps only.
    public const string CommandGroupMove = "E-CMD-GROUP-MOVE";
    public const string QueryUnknown = "E-QRY-UNKNOWN";

    // TASK-0485 (finding E17 of the codebase review of 2026-09-30, R-0028): a handler gave a result of another type than the
    // type that the caller in the process asked for. Until TASK-0485 the bus gave E-QRY-UNKNOWN, which has another meaning.
    public const string QueryResultType = "E-QRY-RESULT-TYPE";
    public const string ApiBadRequest = "E-API-BAD-REQUEST";
    public const string ApiWsInvalidSubscribe = "E-API-WS-INVALID-SUBSCRIBE";
    public const string ApiWsLagged = "W-API-WS-LAGGED";
    public const string ApiSubscriptionRemoved = "W-API-SUBSCRIPTION-REMOVED";

    // ADR-0030 item 4: a route that this host does not serve, for example an open
    // over HTTP in design-api-http.
    public const string ApiNotSupported = "E-API-NOT-SUPPORTED";

    // ADR-0030 item 4: the host accepted an open, and its next session holds the file,
    // so it refuses each command, save and open until then (TASK-0099).
    public const string ApiOpenPending = "E-API-OPEN-PENDING";

    // TASK-0326: the queue of the proposals of an agent in the HTTP host. A ninth open proposal, an identifier that no open
    // or kept proposal has, and a withdraw of a proposal that is not open.
    public const string ApiProposalQueueFull = "E-API-PROPOSAL-QUEUE-FULL";
    public const string ApiProposalNotFound = "E-API-PROPOSAL-NOT-FOUND";
    public const string ApiProposalClosed = "E-API-PROPOSAL-CLOSED";
    public const string ApiProposalCommandKnown = "E-API-PROPOSAL-COMMAND-KNOWN";

    // TASK-0473 (finding E245 of the codebase review of 2026-11-25): an accept stopped at a command, and the Undo of its group
    // did not apply, so the commands before that command stay in the Document and in the file.
    public const string ApiProposalNotReversed = "E-API-PROPOSAL-NOT-REVERSED";

    // TASK-0456 (phase P15a): the fork of the preview of a proposal could not replay the log of the Document.
    public const string ApiPreviewFailed = "E-API-PREVIEW-FAILED";

    // ADR-0188 item 6 (phase P16, TASK-0463): an accept ran the dry run again, and its result is not the result that the person
    // saw. Nothing applied, and the proposal waits with the new preview.
    public const string ApiProposalResultChanged = "W-API-PROPOSAL-RESULT-CHANGED";

    // TASK-0461 (finding E240 of the codebase review of 2026-11-23): the host stopped while a request waited for the preview of
    // a proposal, so the request gets no preview.
    public const string ApiHostStopped = "E-API-HOST-STOPPED";

    // Row B16.12 (TASK-1763): the window drew no frame in 5 s, so a request of GET /picture gets no picture.
    public const string ApiPictureLate = "E-API-PICTURE-LATE";

    // ADR-0220 (phase P27, TASK-0529): the fork of an agent. No fork is open; the fork is in review, so it takes no command; the
    // fork holds 256 commands; the fork could not replay the log of the Document.
    public const string ApiForkNotFound = "E-API-FORK-NOT-FOUND";
    public const string ApiForkInReview = "E-API-FORK-IN-REVIEW";
    public const string ApiForkFull = "E-API-FORK-FULL";
    public const string ApiForkFailed = "E-API-FORK-FAILED";

    // ADR-0223 item 3 (phase P17b, TASK-0533): on the desktop only the person opens and saves the Document.
    public const string ApiPersonOnly = "E-API-PERSON-ONLY";
    public const string GeomCapMissing = "E-GEOM-CAP-MISSING";
    public const string GeomInvalidParam = "E-GEOM-INVALID-PARAM";
    public const string GeomBodyNotFound = "E-GEOM-BODY-NOT-FOUND";
    public const string GeomNativeOp = "E-GEOM-NATIVE-OP";
    public const string GeomBackendInit = "E-GEOM-BACKEND-INIT";

    // ADR-0114 item 1 (finding E201, TASK-0339): a quaternion of finite parts whose sum of squares is below 2^-969.
    public const string GeomQuaternionTooSmall = "E-GEOM-QUATERNION-TOO-SMALL";

    // ADR-0058 item 3: GetFaces of a body with a fault, and of a body that the owned kernel cannot build.
    public const string GeomBodyFaulted = "E-GEOM-BODY-FAULTED";

    // ADR-0401 item 1 (P0.501, TASK-0807): the fault of a body that a step made from a body with a fault.
    public const string GeomOperandFaulted = "W-GEOM-OPERAND-FAULTED";
    public const string GeomFacesFailed = "E-GEOM-FACES-FAILED";

    // ADR-0028 item 3: a name of a body that breaks the rules of a name.
    public const string ValBodyNameInvalid = "E-VAL-BODY-NAME-INVALID";

    // ADR-0197 item 2 (phase P14, TASK-0494): a role that is not print, context, excluded or bought.
    public const string ValBodyRoleInvalid = "E-VAL-BODY-ROLE-INVALID";

    // ADR-0015 item 6: a log entry of another backend than the backend of the replay.
    public const string IoBackendMismatch = "E-IO-BACKEND-MISMATCH";

    // ADR-0015 items 4, 6, 8 and 9: the document file.
    public const string IoNotEncodable = "E-IO-NOT-ENCODABLE";
    public const string IoWriteFailed = "E-IO-WRITE-FAILED";
    public const string IoLoadFailed = "E-IO-LOAD-FAILED";
    public const string IoSaveFailed = "E-IO-SAVE-FAILED";
    public const string IoTruncated = "W-IO-TRUNCATED";
    public const string IoBackendVersion = "W-IO-BACKEND-VERSION";
    public const string IoOldFileKept = "W-IO-OLD-FILE-KEPT";

    // ADR-0826: a complete project that the app did not write, or that changed.
    public const string IoCompleteRefused = "E-IO-COMPLETE-REFUSED";

    // ADR-0033 item 6: the refusals of a sketch command.
    public const string SketchNotFound = "E-SKETCH-NOT-FOUND";
    public const string SketchDatumNotFound = "E-SKETCH-DATUM-NOT-FOUND";
    public const string SketchItemNotFound = "E-SKETCH-ITEM-NOT-FOUND";
    public const string SketchLineInvalid = "E-SKETCH-LINE-INVALID";
    public const string SketchConstraintInvalid = "E-SKETCH-CONSTRAINT-INVALID";
    public const string SketchNameInvalid = "E-SKETCH-NAME-INVALID";

    // ADR-0036 item 4: the lines of a sketch do not form one closed loop, or the sketch
    // is not solved, so an extrude has no profile.
    public const string SketchProfileInvalid = "E-SKETCH-PROFILE-INVALID";

    // ADR-0037 items 6 and 7: an edit of a sketch applies, and an extrude of it does not
    // follow: its profile broke, or a later command consumed it.
    public const string SketchRebuildFailed = "W-SKETCH-REBUILD-FAILED";
    public const string SketchExtrudeConsumed = "W-SKETCH-EXTRUDE-CONSUMED";

    // Findings E86 and E87 of the codebase review of 2026-10-29: a command whose identifier
    // the log holds, and a move whose point the solver could not hold.
    public const string SketchIdInUse = "E-SKETCH-ID-IN-USE";
    public const string SketchHoldDropped = "W-SKETCH-HOLD-DROPPED";

    // Phase K2d (TASK-0117): a circle with a radius that is not a positive finite number, or an
    // arc whose centre, start and end are not three different points.
    public const string SketchCurveInvalid = "E-SKETCH-CURVE-INVALID";

    // ADR-0044 (phase V1b, TASK-0147): the store of the assets of an account.
    public const string AssetTooLarge = "E-ASSET-TOO-LARGE";
    public const string AssetBadName = "E-ASSET-BAD-NAME";
    public const string AssetNotFound = "E-ASSET-NOT-FOUND";
    public const string AssetCorrupt = "E-ASSET-CORRUPT";
    public const string AssetWriteFailed = "E-ASSET-WRITE-FAILED";

    // Finding E114 of the codebase review of 2026-10-31 (c) (TASK-0149).
    public const string AssetReadFailed = "E-ASSET-READ-FAILED";

    // ADR-0045 (phase V2a, TASK-0152): an image on a datum and its calibration.
    public const string ImageNotFound = "E-IMAGE-NOT-FOUND";
    public const string ImageIdInUse = "E-IMAGE-ID-IN-USE";
    public const string ImageAssetInvalid = "E-IMAGE-ASSET-INVALID";
    public const string ImageDatumNotFound = "E-IMAGE-DATUM-NOT-FOUND";
    public const string ImageSizeInvalid = "E-IMAGE-SIZE-INVALID";
    public const string ImageScaleInvalid = "E-IMAGE-SCALE-INVALID";
    public const string ImageCalibrationInvalid = "E-IMAGE-CALIBRATION-INVALID";

    // ADR-0049 (phase K0f, TASK-0163): an edit of the distance of an extrude.
    public const string FeatureIdInUse = "E-FEATURE-ID-IN-USE";
    public const string FeatureNotFound = "E-FEATURE-NOT-FOUND";
    public const string FeatureRebuildFailed = "W-FEATURE-REBUILD-FAILED";

    // ADR-0609 item 4 (row B3.5, TASK-1214): RemoveFeature on a step that cannot leave, or that a step or a record in effect names.
    public const string FeatureNotRemovable = "E-FEATURE-NOT-REMOVABLE";

    // ADR-0245 (phase P12, TASK-0558): an edit of the size of a box or a cylinder.
    public const string FeatureSizeIdInUse = "E-FEATURE-SIZE-ID-IN-USE";
    public const string FeatureSizeNotFound = "E-FEATURE-SIZE-NOT-FOUND";
    public const string FeatureSizeRebuildFailed = "W-FEATURE-SIZE-REBUILD-FAILED";

    // ADR-0051 (phase K0g, TASK-0166): a datum on a face of a feature.
    public const string DatumIdInUse = "E-DATUM-ID-IN-USE";
    public const string DatumReferenceInvalid = "E-DATUM-REFERENCE-INVALID";
    public const string DatumNameInvalid = "E-DATUM-NAME-INVALID";
    public const string DatumNotFound = "E-DATUM-NOT-FOUND";
    public const string DatumReferenceFailed = "W-DATUM-REFERENCE-FAILED";

    // ADR-0053 (phase K0i, TASK-0171): the face under a point of a hit.
    public const string DatumFaceNotFound = "E-DATUM-FACE-NOT-FOUND";

    // ADR-0052 (phase K0h, TASK-0167): an edge or a vertex of a feature as a reference of a sketch.
    public const string SketchReferenceInvalid = "E-SKETCH-REFERENCE-INVALID";
    public const string SketchReferenceCycle = "E-SKETCH-REFERENCE-CYCLE";
    public const string SketchReferenceFailed = "W-SKETCH-REFERENCE-FAILED";

    // Findings E121 and E122 of the codebase review of 2026-11-01 (TASK-0160): the STL export of ADR-0048.
    public const string ExportRange = "E-EXPORT-RANGE";

    // ADR-0197 items 3 and 4 (phase P14, TASK-0494): the print export of one body: a body that is not to print, a mesh that is
    // not closed and oriented, and a mesh with a triangle of no area.
    public const string ExportNotPrint = "E-EXPORT-NOT-PRINT";
    public const string ExportMeshOpen = "E-EXPORT-MESH-OPEN";
    public const string ExportMeshDegenerate = "E-EXPORT-MESH-DEGENERATE";
    public const string ExportTooLarge = "E-EXPORT-TOO-LARGE";
    public const string ExportWriteFailed = "E-EXPORT-WRITE-FAILED";

    // ADR-0211 items 3 and 4 (phase P22a, TASK-0518): the URDF export of the joints of a part: no tight joint holds a body, a slider
    // has no limits, or a placement or a limit gives a number that is not finite.
    public const string ExportUrdfInvalid = "E-EXPORT-URDF-INVALID";

    // ADR-0083 (phase P9b, TASK-0258): the import of an STL file as a mesh body, and the operations that a mesh body refuses.
    public const string StlTruncated = "E-STL-TRUNCATED";
    public const string StlSyntax = "E-STL-SYNTAX";
    public const string StlNotFinite = "E-STL-NOT-FINITE";
    public const string StlEmpty = "E-STL-EMPTY";
    public const string StlTooLarge = "E-STL-TOO-LARGE";
    public const string StlAsset = "E-STL-ASSET";
    public const string MeshUnsupported = "E-MESH-UNSUPPORTED";

    // ADR-0070 (phase K6a, TASK-0200): a body that the STEP export does not write.
    public const string ExportBodyFailed = "E-EXPORT-BODY-FAILED";

    // Finding E155 of the codebase review of 2026-11-06 (b) (TASK-0224): an export of the command line read an assembly.
    // An assembly holds references and no body, and the engine does not resolve a reference (ADR-0071 item 7).
    public const string ExportKindRefused = "E-EXPORT-KIND-REFUSED";

    // ADR-0071 (phase P8b1, TASK-0202): the kind of a Document, and a reference of an assembly.
    public const string CommandKindRefused = "E-CMD-KIND-REFUSED";

    // Finding E163 of the codebase review of 2026-11-06 (d) (TASK-0242): a command with no value for a required field.
    public const string CommandFieldMissing = "E-CMD-FIELD-MISSING";
    public const string AssemblyReferenceInvalid = "E-ASSEMBLY-REFERENCE-INVALID";
    public const string AssemblyIdInUse = "E-ASSEMBLY-ID-IN-USE";

    // ADR-0153 item 6 (phase P10.1, TASK-0389): the commands of a sheet.
    public const string SheetNotFound = "E-SHEET-NOT-FOUND";
    public const string SheetInvalid = "E-SHEET-INVALID";
    public const string SheetIdInUse = "E-SHEET-ID-IN-USE";

    // ADR-0155 item 6 (phase P10.2, TASK-0393): the commands of a view of a sheet.
    public const string SheetViewNotFound = "E-SHEET-VIEW-NOT-FOUND";
    public const string SheetViewInvalid = "E-SHEET-VIEW-INVALID";

    // ADR-0158 item 5 (phase P10.3, TASK-0395): the commands of a dimension of a sheet.
    public const string SheetDimensionNotFound = "E-SHEET-DIMENSION-NOT-FOUND";
    public const string SheetDimensionInvalid = "E-SHEET-DIMENSION-INVALID";
    public const string SheetSourceNotFound = "E-SHEET-SOURCE-NOT-FOUND";

    // ADR-0166 item 1 (phase R30a, TASK-0406): the query of the lines of one frame.
    public const string SheetFrameInvalid = "E-SHEET-FRAME-INVALID";

    // ADR-0179 item 2 (phase R30i, TASK-0428): a field of SetSheetTitle that breaks the rules of a name.
    public const string SheetTitleInvalid = "E-SHEET-TITLE-INVALID";

    // Phase K15a (TASK-0432): a name of a measure query that the body does not have, and a curved face where the slice
    // measures plane faces only. MeasureTarget gives the decision.
    public const string MeasureNameNotFound = "E-MEASURE-NAME-NOT-FOUND";
    public const string MeasureCurved = "E-MEASURE-CURVED";

    // Phase K11 (TASK-0436): a list of the pair check CheckInterference that is not valid: a text that is not an identifier,
    // a body twice, fewer than two bodies, or an intended pair that is not two bodies of the check.
    public const string CheckPairInvalid = "E-CHECK-PAIR-INVALID";

    // Phase P0.174 (TASK-0438, finding E233): a pair check whose work, the sum of the products of the pieces of its pairs,
    // is above its limit, so that it does not hold the session for minutes.
    public const string CheckWorkLimit = "E-CHECK-WORK-LIMIT";

    // ADR-0252 item 2 (row K30b, TASK-0568): a requirement that CheckWallsAndGaps names is no limit of a length.
    public const string CheckLimitInvalid = "E-CHECK-LIMIT-INVALID";

    // ADR-0195 item 5 (phase K12a, TASK-0490): a travel of a joint that is not a pivot with limits, or a tolerance that is not a
    // finite length above zero.
    public const string CheckTravelInvalid = "E-CHECK-TRAVEL-INVALID";

    // ADR-0215 items 1, 3 and 4 (phase K28 step 2, TASK-0524): a text of poses of CheckPoses that is not valid, more poses than the
    // limit, or a margin that is not a finite length of zero or more.
    public const string CheckPoseInvalid = "E-CHECK-POSE-INVALID";

    // ADR-0201 items 1 and 2 (phase K13, TASK-0500): an envelope whose reference is not a plane face of the body, whose joint is
    // not a pivot or a slider with limits, or whose reference body moves with the joint.
    public const string CheckEnvelopeInvalid = "E-CHECK-ENVELOPE-INVALID";

    // ADR-0200 item 1 (phase K19, TASK-0499): a list of the groups of CheckAssemblyOrder that is not valid.
    public const string CheckGroupInvalid = "E-CHECK-GROUP-INVALID";

    // Row S4.1 (TASK-1617): a force of CheckBending with no direction, or with a low side above its high side.
    public const string CheckForceInvalid = "E-CHECK-FORCE-INVALID";

    // ADR-0193 item 8 (phase P11a, TASK-0479): the commands of a joint.
    public const string JointIdInUse = "E-JOINT-ID-IN-USE";
    public const string JointNotFound = "E-JOINT-NOT-FOUND";
    public const string JointInvalid = "E-JOINT-INVALID";
    public const string JointConnectorInvalid = "E-JOINT-CONNECTOR-INVALID";
    public const string JointParentInUse = "E-JOINT-PARENT-IN-USE";
    public const string JointLoop = "E-JOINT-LOOP";
    public const string JointLimit = "E-JOINT-LIMIT";
    public const string JointPlaced = "E-JOINT-PLACED";

    // ADR-0262 items 3 and 4 (phase P20a, TASK-0578): a step that consumes an instance, and the fault of an instance whose source
    // is gone.
    public const string InstanceConsumed = "E-INSTANCE-CONSUMED";
    public const string InstanceSourceGone = "W-INSTANCE-SOURCE-GONE";

    // ADR-0265 item 1 (phase P20b, TASK-0581): MakeIndependent names a body that is not an instance.
    public const string InstanceExpected = "E-INSTANCE-EXPECTED";

    // ADR-0236 item 2 (phase P0.220, TASK-0549, finding E271 of the codebase review of 2026-12-13): a boolean whose follow of the
    // joints would give the result two parent joints or close a loop.
    public const string JointFollowConflict = "E-JOINT-FOLLOW-CONFLICT";

    // ADR-0237 items 5 and 6 (phase P11d2, TASK-0550): a value of a later parent joint, which places nothing, and a consumer that
    // takes one parent joint for each body, as the travel checks, CheckPoses and the URDF export.
    public const string JointLaterParent = "E-JOINT-LATER-PARENT";
    public const string JointParentsUnsupported = "E-JOINT-PARENTS-UNSUPPORTED";

    // ADR-0231 item 5 (phase P11c2, TASK-0543): a consumer of the joints that cannot use the kind of a joint, as the URDF export,
    // CheckTravel, CheckEnvelope and CheckPoses with a planar joint.
    public const string JointKindUnsupported = "E-JOINT-KIND-UNSUPPORTED";

    // ADR-0226 item 8 (phase P13a, TASK-0538): the commands of a requirement.
    public const string RequirementIdInUse = "E-REQUIREMENT-ID-IN-USE";
    public const string RequirementNotFound = "E-REQUIREMENT-NOT-FOUND";
    public const string RequirementInvalid = "E-REQUIREMENT-INVALID";
    public const string RequirementReferenceInvalid = "E-REQUIREMENT-REFERENCE-INVALID";

    // ADR-0235 item 7 (phase P18, TASK-0547): the commands of a group of bodies.
    public const string GroupIdInUse = "E-GROUP-ID-IN-USE";
    public const string GroupNotFound = "E-GROUP-NOT-FOUND";
    public const string GroupInvalid = "E-GROUP-INVALID";
    public const string GroupMemberHeld = "E-GROUP-MEMBER-HELD";

    // ADR-0254 item 2 (row P13b, TASK-0570): the commands of an intended contact.
    public const string ContactIdInUse = "E-CONTACT-ID-IN-USE";
    public const string ContactNotFound = "E-CONTACT-NOT-FOUND";
    public const string ContactInvalid = "E-CONTACT-INVALID";

    // ADR-0255 item 2 (row P19, TASK-0571): the commands of a screw.
    public const string ScrewIdInUse = "E-SCREW-ID-IN-USE";
    public const string ScrewNotFound = "E-SCREW-NOT-FOUND";
    public const string ScrewInvalid = "E-SCREW-INVALID";

    // ADR-0876 items 2 and 3 (row B11.4, TASK-1737): the hardware.
    public const string HardwareIdInUse = "E-HARDWARE-ID-IN-USE";
    public const string HardwareNotFound = "E-HARDWARE-NOT-FOUND";
    public const string HardwareInvalid = "E-HARDWARE-INVALID";

    // ADR-0881 items 3 to 5 (row B11.6, TASK-1743): the fixings.
    public const string FasteningIdInUse = "E-FASTENING-ID-IN-USE";
    public const string FasteningNotFound = "E-FASTENING-NOT-FOUND";
    public const string FasteningInvalid = "E-FASTENING-INVALID";
    public const string FasteningNotJudged = "W-FASTENING-NOT-JUDGED";

    // ADR-0298 item 2 (row B1.1, TASK-0659): the commands of the function of a gap.
    public const string FitIdInUse = "E-FIT-ID-IN-USE";
    public const string FitNotFound = "E-FIT-NOT-FOUND";
    public const string FitInvalid = "E-FIT-INVALID";

    // ADR-0604 items 3 to 6 (row B2.1, TASK-1205): the data sheets of the project, and the making of a body.
    public const string DataIdInUse = "E-DATA-ID-IN-USE";
    public const string DataNotFound = "E-DATA-NOT-FOUND";
    public const string DataInUse = "E-DATA-IN-USE";
    public const string DataValueInvalid = "E-DATA-VALUE-INVALID";
    public const string DataSheetInvalid = "E-DATA-SHEET-INVALID";
    public const string DataSheetTooLarge = "E-DATA-SHEET-TOO-LARGE";
    public const string MakingBodyNotFound = "E-MAKING-BODY-NOT-FOUND";

    // ADR-0805 item 1 (row S3.1, TASK-1622): the mass of a body that is not a value in grams.
    public const string MakingMassInvalid = "E-MAKING-MASS-INVALID";

    // ADR-0610 item 2 (row B7.1, TASK-1216): a direction down with no length, or with a part of its three numbers.
    public const string MakingDownInvalid = "E-MAKING-DOWN-INVALID";

    // ADR-0807 items 1 to 3 (row S3.2, TASK-1626): the commands of a motor, a spring and a transmission.
    public const string MotorJointKind = "E-MOTOR-JOINT-KIND";
    public const string MotorJointTaken = "E-MOTOR-JOINT-TAKEN";
    public const string MotorNotFound = "E-MOTOR-NOT-FOUND";
    public const string MotorInvalid = "E-MOTOR-INVALID";
    public const string SpringNotFound = "E-SPRING-NOT-FOUND";
    public const string SpringInvalid = "E-SPRING-INVALID";
    public const string TransmissionNotFound = "E-TRANSMISSION-NOT-FOUND";
    public const string TransmissionInvalid = "E-TRANSMISSION-INVALID";

    // ADR-0808 items 1 to 3 (row S3.3, TASK-1627): the commands of a motion.
    public const string MotionNotFound = "E-MOTION-NOT-FOUND";
    public const string MotionInvalid = "E-MOTION-INVALID";
    public const string MotionConditionsInvalid = "E-MOTION-CONDITIONS-INVALID";
    public const string MotionTrialNotFound = "E-MOTION-TRIAL-NOT-FOUND";
    public const string MotionOrderInvalid = "E-MOTION-ORDER-INVALID";
    public const string MotionNoHolder = "E-MOTION-NO-HOLDER";

    // ADR-0815 (row S3.6, TASK-1640): the codes that the lines of CheckMotion start with.
    public const string MotionNotSolved = "W-MOTION-NOT-SOLVED";
    public const string MotionStep = "W-MOTION-STEP";
    public const string MotionOutOfRange = "W-MOTION-OUT-OF-RANGE";
    public const string MotionNearLimit = "W-MOTION-NEAR-LIMIT";
    public const string MotionResultNotSaved = "W-MOTION-RESULT-NOT-SAVED";

    // ADR-0810 items 1, 2 and 4 (row S7.5, TASK-1632): the floor of the project and the contact shape of a body.
    public const string FloorInvalid = "E-FLOOR-INVALID";
    public const string FloorNotFound = "E-FLOOR-NOT-FOUND";
    public const string FloorFrictionUnknown = "W-FLOOR-FRICTION-UNKNOWN";
    public const string ContactShapeInvalid = "E-CONTACT-SHAPE-INVALID";

    // ADR-0812 items 1 and 2 (row S5.5, TASK-1634): the commands of an electric part.
    public const string ComponentNotFound = "E-COMPONENT-NOT-FOUND";
    public const string ComponentIdInUse = "E-COMPONENT-ID-IN-USE";
    public const string ComponentInvalid = "E-COMPONENT-INVALID";

    // ADR-0813 (row S5.6, TASK-1635): the commands of the wiring.
    public const string WiringPinNotFound = "E-WIRING-PIN-NOT-FOUND";
    public const string WiringSamePin = "E-WIRING-SAME-PIN";
    public const string WiringExists = "E-WIRING-EXISTS";
    public const string WiringNotFound = "E-WIRING-NOT-FOUND";
    public const string WiringCarrier = "E-WIRING-CARRIER";
    public const string WiringLimit = "E-WIRING-LIMIT";
    public const string WiringInvalid = "E-WIRING-INVALID";
    public const string WiringPathInvalid = "E-WIRING-PATH-INVALID";

    // ADR-0814 item 2 (row B5.6, TASK-1639): the commands of a question about the strength.
    public const string StrengthInvalid = "E-STRENGTH-INVALID";
    public const string StrengthNotFound = "E-STRENGTH-NOT-FOUND";

    // ADR-0837 item 4 (row S8.9, TASK-1673): the strength of a part needs more memory than this device gives.
    public const string StrengthMemory = "W-STRENGTH-MEMORY";
    public const string StrengthIdInUse = "E-STRENGTH-ID-IN-USE";

    // ADR-0317 item 3 (row B7.13, TASK-0695): the commands of a saved view.
    public const string SavedViewInvalid = "E-SAVEDVIEW-INVALID";
    public const string SavedViewNotFound = "E-SAVEDVIEW-NOT-FOUND";
    public const string SavedViewIdInUse = "E-SAVEDVIEW-ID-IN-USE";

    // ADR-0605 item 7 (row B2.2, TASK-1206): an identifier that no run has, a query with no long form, too many calculations that wait,
    // and a calculation that ended with a fault.
    public const string RunNotFound = "E-RUN-NOT-FOUND";
    public const string RunQuery = "E-RUN-QUERY";
    public const string RunBusy = "E-RUN-BUSY";
    public const string RunFailed = "E-RUN-FAILED";

    // ADR-0408 item 4 (row S4.3, TASK-0823): two runs that cannot be compared.
    public const string ApiRunCompare = "E-API-RUN-COMPARE";

    // ADR-0198 item 2 (phase K23, TASK-0496): a hole on a face that the body does not have, on a face that is not one plane,
    // or at a point that is not on the face.
    public const string HoleFaceNotFound = "E-HOLE-FACE-NOT-FOUND";
    public const string HoleFaceCurved = "E-HOLE-FACE-CURVED";
    public const string HolePointOffFace = "E-HOLE-POINT-OFF-FACE";

    // ADR-0301 item 5 (row B3.1, TASK-0662): an edge that a step cannot cut: it is not an outside edge of two flat faces, its corner is not
    // square, or a face beside it is too narrow.
    public const string EdgeInvalid = "E-EDGE-INVALID";
    public const string EdgeCorner = "E-EDGE-CORNER";
    public const string EdgeNoRoom = "E-EDGE-NO-ROOM";

    // ADR-0606 items 5, 6 and 8 (row B6.2, TASK-1209): a row of ribs that a face cannot take, a rib that is not whole on the body, and the
    // warning that names the ribs that an opening or a sloped edge changes.
    public const string RepeatFaceNotFound = "E-REPEAT-FACE-NOT-FOUND";
    public const string RepeatFaceCurved = "E-REPEAT-FACE-CURVED";
    public const string RepeatValueInvalid = "E-REPEAT-VALUE-INVALID";
    public const string RepeatNoRoom = "E-REPEAT-NO-ROOM";
    public const string RepeatTooMany = "E-REPEAT-TOO-MANY";
    public const string RepeatNotWhole = "E-REPEAT-NOT-WHOLE";
    public const string RepeatCut = "W-REPEAT-CUT";

    // ADR-0606 item 11 (row B6.3, TASK-1219): the refusals of an identifier of SetRepeat.
    public const string RepeatNotFound = "E-REPEAT-NOT-FOUND";
    public const string RepeatIdInUse = "E-REPEAT-ID-IN-USE";

    // ADR-0607 items 4 and 5 (row B4.1, TASK-1210): the refusals of HollowBody.
    public const string HollowInvalid = "E-HOLLOW-INVALID";
    public const string HollowForm = "E-HOLLOW-FORM";
    public const string HollowSharpCorner = "W-HOLLOW-SHARP-CORNER";

    // ADR-0616 item 3 (row B5.2, TASK-1225): the refusals of a lid.
    public const string LidInvalid = "E-LID-INVALID";
    public const string LidNoRoom = "E-LID-NO-ROOM";
    public const string LidNotFound = "E-LID-NOT-FOUND";

    // The sheet plus-de-formes, E5 (row B17.18, TASK-1738): why a formula of a named size has no value.
    public const string NamedSizeFormula = Design.Values.SizeFormula.Unreadable;
    public const string NamedSizeUnit = Design.Values.SizeFormula.WrongUnit;
    public const string NamedSizeCircle = Design.Values.SizeFormula.Circle;
    public const string NamedSizeLimit = Design.Values.SizeFormula.OverLimit;
    public const string NamedSizeCount = Design.Values.SizeFormula.NotWhole;

    // ADR-0878 (row B17.4, TASK-1739): the named sizes and the formulas of the steps.
    public const string NamedSizeName = "E-NAMEDSIZE-NAME";
    public const string NamedSizeUsed = "E-NAMEDSIZE-USED";
    public const string NamedSizeField = "E-NAMEDSIZE-FIELD";
    public const string NamedSizeLinked = "E-NAMEDSIZE-LINKED";
    public const string NamedSizeNotFound = "E-NAMEDSIZE-NOT-FOUND";
    public const string NamedSizeNotFollowed = "W-NAMEDSIZE-NOT-FOLLOWED";

    // ADR-0315 (row B5.12, TASK-0693): the refusals of a tongue and of its groove.
    public const string TongueInvalid = "E-TONGUE-INVALID";
    public const string TongueNoRoom = "E-TONGUE-NO-ROOM";
    public const string TongueNotFound = "E-TONGUE-NOT-FOUND";
    public const string TongueNotJudged = "W-TONGUE-NOT-JUDGED"; // Finding E308, TASK-1704: a later step that the check of a new size cannot follow.

    // Row B6.6, TASK-1227: a plane that gives no mirror, a mirror that adds nothing, and two halves that are not one piece.
    public const string MirrorPlane = "E-MIRROR-PLANE";
    public const string MirrorEmpty = "E-MIRROR-EMPTY";
    public const string MirrorApart = "E-MIRROR-APART";

    // Row B18.1, TASK-1734: a colour or a texture that is none, and a field that a union did not keep.
    public const string LookInvalid = "E-LOOK-INVALID";
    public const string LookDropped = "I-LOOK-DROPPED";
    // Row B9.3, TASK-1740: a cage that gives no good skin, a point or an edge that it does not have, a cage over a limit,
    // and an operation that a free body does not take.
    public const string CageInvalid = "E-CAGE-INVALID";
    public const string CageItemNotFound = "E-CAGE-ITEM-NOT-FOUND";
    public const string CageLimit = "E-CAGE-LIMIT";
    public const string FreeUnsupported = "E-FREE-UNSUPPORTED";
    // Row B9.4, TASK-1760: a free form takes a part of the original faces of an exact step.
    public const string FreeFaceGone = "W-FREE-FACE-GONE";
}
