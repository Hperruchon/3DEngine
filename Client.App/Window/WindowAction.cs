using Design.Contracts.Images;
using Client.Core.Models;
using Client.Core.Sketching;
using System.Numerics;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;

namespace Client.App.Ui;

// What a control of the panel asks for (ADR-0029 item 7, TASK-0086). The panel changes nothing
// itself; the host applies each action as a command of the session or as a change of the
// selection, as it applies an intent.
internal abstract record WindowAction;

internal sealed record SelectBodyAction(Guid Body) : WindowAction;

// ADR-0101 items 3 and 5 (phase R17b, TASK-0315): "Focus" on the ring or in the command line starts a focus on the selected
// body or ends it; a press with no selected body ends it. Neither one gives a command.
internal sealed record FocusAction : WindowAction;

internal sealed record EndFocusAction : WindowAction;

internal sealed record RenameBodyAction(Guid Body, string Name) : WindowAction;

internal sealed record SetVisibleAction(Guid Body, bool Visible) : WindowAction;

internal sealed record ShowAllAction : WindowAction;

// ADR-0102 (phase P9g, TASK-0316): the project path of the window. "Open project..." opens the dialog of the system for a
// project file in each folder; a recent row opens its path; "Save as..." and "Export STL..." open the save dialog of the
// system. Until TASK-0316 a save, an open and an export took the name of a field in the document folder (ADR-0030 item 3).
internal sealed record OpenProjectAction : WindowAction;

internal sealed record OpenRecentAction(string Path) : WindowAction;

// ADR-0601 (row B2.3, TASK-1202): the places of the answer card, and the choice of the person, which the device keeps.
internal enum AnswerPlace { Near, Right, Bottom }
internal sealed record KeepAnswerPlaceAction(AnswerPlace Place, bool Folded) : WindowAction;

internal sealed record SaveAsAction : WindowAction;

// ADR-0205 item 2 (phase R34, TASK-0508): "Save" writes the document of the phone to its content address, with no dialog.
internal sealed record SaveAction : WindowAction;

internal sealed record ExportStlAction : WindowAction;

// Row B7.7 (TASK-0687): the files to make each part, the answer of one part in the card, and the process or the material of one part. Sheet is null for a
// sheet of the library that the project does not have.
internal sealed record MakeFilesAction : WindowAction;

// Row B7.8 (TASK-0697): the picture of the view.
internal sealed record MakePictureAction : WindowAction;

internal sealed record ShowMakingAction(Guid Body) : WindowAction;

// Row B8.4: the lip of the lid of this box becomes slanted.
internal sealed record SlantLipAction(Guid Box) : WindowAction;

internal sealed record ChooseMakingAction(Guid Body, string Family, string Key, Guid? Sheet) : WindowAction;

// One value of a part, by the key of its field. With no values the pad asks them.
internal sealed record SetMakingAction(Guid Body, string Key, double[]? Values = null) : WindowAction;

// ADR-0268 item 1 (phase K6c, TASK-0584): "Export STEP..." opens the save dialog of a STEP file.
internal sealed record ExportStepAction : WindowAction;

// ADR-0826 item 5 (row B11.21, TASK-1659): "Complete project..." opens the save dialog of one ZIP file.
internal sealed record ExportCompleteAction : WindowAction;

// ADR-0102 item 5 (Q3 A): the answer to the question before a change of project while the document has no file.
internal enum ChangeAnswer
{
    SaveAs,
    Discard,
    Cancel,
}

internal sealed record AnswerAction(ChangeAnswer Answer) : WindowAction;

// ADR-0031 item 11: an Undo or a Redo of the session.
internal sealed record UndoAction : WindowAction;

internal sealed record RedoAction : WindowAction;

// ADR-0032 item 4: the numbers of an apply of the pad, for a new box or a move of a body.
internal sealed record CreateBoxAction(double X, double Y, double Z) : WindowAction;

// Phase K5b (ADR-0076, TASK-0244): the radius and the height of an apply of the pad, for a new cylinder.
internal sealed record CreateCylinderAction(double Radius, double Height) : WindowAction;

// Phase K5e (ADR-0089 item 5, TASK-0298): the sizes of an apply of the pad, for a new cone, sphere or torus.
internal sealed record CreateConeAction(double Radius, double Height) : WindowAction;

internal sealed record CreateSphereAction(double Radius) : WindowAction;

internal sealed record CreateTorusAction(double Radius, double TubeRadius) : WindowAction;

internal sealed record MoveBodyAction(Guid Body, double Dx, double Dy, double Dz) : WindowAction;

// ADR-0073 item 1 (phase R14e3, TASK-0227): a cut of the body with the tool, the command Subtract.
internal sealed record JoinAction(Guid Body) : WindowAction;
internal sealed record JoinModeAction(JoinMode Mode) : WindowAction;
internal sealed record CloseJoinAction : WindowAction;
internal sealed record LidAction(Guid Body) : WindowAction;
internal sealed record LidFieldAction(LidField Field) : WindowAction;

// Row B5.3: a choice of the card of the lid. Field and Value are the number that the pad gives. Make is true for « Créer ».
internal sealed record LidChoiceAction(LidChoice Choice, LidField? Field = null, double Value = 0, bool Make = false) : WindowAction;
internal sealed record TurnLidAction(bool Open) : WindowAction;
internal sealed record CloseLidAction : WindowAction;
internal sealed record CatchAction(Guid Body) : WindowAction;
internal sealed record AddCatchAction : WindowAction;
internal sealed record ChooseCatchMaterialAction(Guid Body) : WindowAction;
internal sealed record TiltBoxAction(float Degrees) : WindowAction;

// Row B7.13 (TASK-0695): the tool « Caméra et lumière » opens or closes, a saved view shows, a view is kept (null for a new one), gets a name or goes away.
internal sealed record CameraLightAction : WindowAction;

// Row B18.3: the card « Couleur » opens or closes; a colour for the part in the hand (null: the usual one); the same look for the parts of its source.
internal sealed record ColourAction : WindowAction;

internal sealed record ChooseColourAction(string? Colour) : WindowAction;

internal sealed record CopyColourAction : WindowAction;

internal sealed record ShowViewAction(Guid View) : WindowAction;

internal sealed record KeepViewAction(Guid? View, string Name) : WindowAction;

internal sealed record RenameViewAction(Guid View, string Name) : WindowAction;

internal sealed record RemoveViewAction(Guid View) : WindowAction;

// The lens in mm; null is the picture with no perspective.
internal sealed record LensAction(double? Lens) : WindowAction;

// Row B7.14 (ADR-0852): the camera follows this part from now on, or no part.
internal sealed record FollowAction(Guid? Body) : WindowAction;
internal sealed record FillingAction(bool Full, double? Percent = null) : WindowAction;
internal sealed record HoleAction(Guid Body) : WindowAction;
internal sealed record DrillAction(Guid Body, Design.Contracts.Sketch.DatumReference Face, (double X, double Y, double Z) Point, double Diameter, double Depth, Design.Contracts.BodyPlacement At) : WindowAction;

// Row B6.4 (TASK-0689): the card of the repeat. Row is the row that exists, or null for a new one.
internal sealed record RepeatAction(Guid Body, Guid? Row = null) : WindowAction;
internal sealed record RepeatFieldAction(RepeatField Field) : WindowAction;
internal sealed record RepeatNumberAction(RepeatField Field, double Value) : WindowAction;
internal sealed record RepeatChoiceAction(RepeatChoice Choice) : WindowAction;
internal sealed record RepeatButtonAction(RepeatButton Button) : WindowAction;

internal enum RepeatButton
{
    Make,
    Stop,
    More,
    Close,
}

// Row B3.4 (TASK-0691): the card « Arrondir ». Step is the step of the list that the person pressed, or null.
internal sealed record RoundAction(Guid Body, Guid? Step = null) : WindowAction;
internal sealed record RoundKindAction(bool Bevel) : WindowAction;
internal sealed record RoundNumberAction(double Value) : WindowAction;
internal sealed record RoundButtonAction(RoundButton Button) : WindowAction;

internal enum RoundButton
{
    Number,
    Outline,
    Corners,
    All,
    Remove,
    Done,
}

// Row B5.12 (TASK-0693): the card « Languette ». Step is the tongue of the list that the person pressed, or null.
internal sealed record TongueAction(Guid Body, Guid? Step = null) : WindowAction;
internal sealed record TongueFunctionAction(string Function) : WindowAction;
internal sealed record TongueNumberAction(bool Height, double Value) : WindowAction;
internal sealed record TongueButtonAction(TongueButton Button) : WindowAction;

internal enum TongueButton
{
    Thickness,
    Height,
    Outline,
    Stop,
    Make,
    Close,
}

// Row B4.4 (TASK-0690): the card « Vider ». Step is the step of the list that the person pressed, or null.
internal sealed record HollowAction(Guid Body, Guid? Step = null) : WindowAction;
internal sealed record HollowFieldAction(HollowField Field) : WindowAction;
internal sealed record HollowNumberAction(HollowField Field, double Value) : WindowAction;
internal sealed record HollowChoiceAction(HollowChoice Choice) : WindowAction;
internal sealed record HollowButtonAction(HollowButton Button) : WindowAction;

internal enum HollowButton
{
    Make,
    Stop,
    Close,
    RoundInside,
}

// ADR-0049 item 8: the button Distance of a selected extrude, which asks the host for the pad with
// the distance in effect, and the new distance of an apply of that pad.
internal sealed record EditDistanceAction(Guid Body) : WindowAction;

// ADR-0083 D1 and D6 (TASK-0259): the file dialog of the system for an STL file; a new part document; the home screen; and
// the frame of the camera on the visible bodies. ADR-0102 item 1 (TASK-0316): the import has its own name, apart from the
// open of a project; until TASK-0316 it was OpenFileAction, "Open file".
internal sealed record ImportStlAction : WindowAction;

internal sealed record NewPartAction : WindowAction;

internal sealed record HomeAction : WindowAction;

// ADR-0222 items 2 and 3 (phase R48, TASK-0532): the home view of the camera, and the way back from the home screen to the
// open document.
internal sealed record HomeViewAction : WindowAction;

internal sealed record CloseHomeAction : WindowAction;

internal sealed record FrameAction : WindowAction;

// ADR-0137 item 4 (phase R21a, TASK-0369): a flat view of the camera, or with no view the return to the view with perspective.
internal sealed record FlatViewAction(FlatView? View) : WindowAction;

// ADR-0167 items 2 and 5 (phase R30b, TASK-0407): "Add to sheet" with a flat view, "Standard views", the pad of a new sheet,
// and the scale of each view of the sheet.
internal sealed record AddToSheetAction(IReadOnlyList<FlatView> Views) : WindowAction
{
    public bool Equals(AddToSheetAction? other) => other is not null && Views.SequenceEqual(other.Views);

    public override int GetHashCode() => Views.Count;
}

internal sealed record CreateSheetAction(string Paper, bool Landscape, long ScaleNumerator, long ScaleDenominator, IReadOnlyList<FlatView> Views) : WindowAction
{
    public bool Equals(CreateSheetAction? other)
        => other is not null && (Paper, Landscape, ScaleNumerator, ScaleDenominator) == (other.Paper, other.Landscape, other.ScaleNumerator, other.ScaleDenominator) && Views.SequenceEqual(other.Views);

    public override int GetHashCode() => HashCode.Combine(Paper, Landscape, ScaleNumerator, ScaleDenominator);
}

internal sealed record ScaleSheetAction(long ScaleNumerator, long ScaleDenominator, Guid? Sheet = null, Guid? View = null) : WindowAction;

// ADR-0168 (phase R30c, TASK-0408): the actions of the sheet page.
internal sealed record SheetMoveAction(Guid Sheet, Guid View, double X, double Y, bool Aligned) : WindowAction;

internal sealed record SheetRemoveAction(Guid Sheet, Guid View) : WindowAction;

internal sealed record SheetLinesAction(Guid Sheet, Guid View, bool HiddenLines, bool CentreLines) : WindowAction;

internal sealed record SheetAddAtAction(Guid Sheet, FlatView View, double X, double Y) : WindowAction;

// ADR-0176 items 2 and 5 (phase R30e, TASK-0421): "Put on sheet" in the pad of a value of the flat view.
internal sealed record PutOnSheetAction(FlatView View, EdgeValues.Value Value) : WindowAction;

// ADR-0171 item 4 (TASK-0413): "Section" of the sheet page: the parent, the look, the point of the cut in the design and the
// place of the section on the paper.
internal sealed record SheetSectionAction(Guid Sheet, Guid View, string Look, double PointX, double PointY, double PointZ, double X, double Y) : WindowAction;

// ADR-0170 item 1 (phase R30d, TASK-0412): "Export" of the sheet page and of the command line, in one format.
internal sealed record SheetExportAction(Guid Sheet, SheetFormat Format) : WindowAction;

// ADR-0082 item 3 (TASK-0254): the new value of a constraint of the sketch of the selected extrude, from the pad of its chip
// on an edge, with no active sketch.
internal sealed record SetBodyValueAction(Guid Sketch, Guid Constraint, double Value) : WindowAction;

internal sealed record SetDistanceAction(Guid Body, double Distance) : WindowAction;

// ADR-0199 item 2 (phase R23, TASK-0497): the cosine and the sine of an apply of the pad of the angle of a pivot, for one
// SetJointValue. Row S11.3: or the turn of a ball; and the distance of a turning slide, and the limits of both kinds, as the pads give them.
internal sealed record SetJointValueAction(Guid Joint, JointValue Value) : WindowAction;

internal sealed record SetJointDistanceAction(Guid Joint, double Distance) : WindowAction;

internal sealed record SetJointLimitsAction(JointShown Joint, double? Lean, double? From, double? To, bool Travel) : WindowAction;

// ADR-0202 items 2 and 3 (phase R27, TASK-0503): an apply of the pad "Turn" of a body that no joint holds, by an angle in degrees
// about the axis of the Document with the index (0 for x, 1 for y, 2 for z), for one PlaceBody; and "Snap", which arms the next
// tap for one PlaceByConnectors.
internal sealed record TurnBodyAction(Guid Body, int Axis, double Degrees) : WindowAction;

internal sealed record SnapBodyAction(Guid Body) : WindowAction;

// ADR-0803 item 10 (row S4.1, TASK-1617): "does it hold" for the body and a force in N. The next two taps give the place of the force and the held face.
internal sealed record AskBendingAction(Guid Body, double ForceN) : WindowAction;

// Row S8.11 (TASK-1691): « Toute la pièce » or « Voir le calcul », on the card of « Ça tient ? ».
internal sealed record AskStrengthAction(Guid Body) : WindowAction;

// Row S8.11: how many times the bent shape is drawn larger than it is, 1 to 50.
internal sealed record ExaggerateAction(double Factor) : WindowAction;

// Row S8.11: the three calculations of the card, or back to its answer.
internal sealed record StrengthDetailAction : WindowAction;

// Annex 4, "Window" (row B1.6, TASK-0669): the steps of the function of a gap. The start takes the selected face, or arms a tap.
internal sealed record StartFunctionAction(Guid Body) : WindowAction;

internal sealed record ChooseFunctionAction(string Function) : WindowAction;

// The person takes the two opposite faces that the check found, or touches them.
internal sealed record UseOppositeFacesAction : WindowAction;

internal sealed record TouchOppositeFacesAction : WindowAction;

// The answer of one line of the check, by its number in the last answer.
internal sealed record OpenFitLineAction(int Line) : WindowAction;

// ADR-0307 item 6 (row B2.4, TASK-0671): the thinnest wall of one part.
internal sealed record OpenWallAction(Guid Body) : WindowAction;

// The contacts with no function, and one accept that gives "rest" to all of them.
internal sealed record ListContactsAction : WindowAction;

internal sealed record RestContactsAction : WindowAction;

internal sealed record CloseFunctionAction : WindowAction;

// ADR-0309 item 5 (row B2.8, TASK-0673): two parts that go one into the other on purpose. The app keeps the pair and does not refuse it any
// more, or it reports the pair again.
internal sealed record KeepContactAction(Guid BodyA, Guid BodyB) : WindowAction;

internal sealed record ReportAgainAction(Guid BodyA, Guid BodyB) : WindowAction;

// The answer of a pair that a person keeps and that has no line of the check now.
internal sealed record OpenKeptPairAction(Guid BodyA, Guid BodyB) : WindowAction;

// ADR-0212 item 5 (phase R36, TASK-0520): "Joint" arms the six taps on the rims of the selected mesh body and of one other mesh
// body, and a kind after the sixth tap sends one AddJoint.
internal sealed record JointArmAction(Guid Body) : WindowAction;

internal sealed record JointKindAction(string Kind) : WindowAction;

// ADR-0233 items 2 and 3 (phase R38c, TASK-0545): "Fix here" arms a fixed joint as placed, and "Face on face" arms the two taps of
// a planar joint.
internal sealed record FixHereAction(Guid Body) : WindowAction;

internal sealed record FaceOnFaceAction(Guid Body) : WindowAction;

// ADR-0034 item 6: a new sketch on a datum, the edit of a live sketch, and the end of the mode.
internal sealed record NewSketchAction(Guid Datum) : WindowAction;

// ADR-0053 item 6 (phase K0i, TASK-0171): the button Face arms the next tap of the mode Scene for a sketch on a face.
internal sealed record SketchOnFaceAction : WindowAction;

internal sealed record EditSketchAction(Guid Sketch) : WindowAction;

internal sealed record FinishSketchAction : WindowAction;

// ADR-0034 items 4, 7 and 8: the tool, the end and the close of a chain, the next point from the
// pad, and a row that selects an item.
internal sealed record SketchToolAction(SketchToolKind Kind) : WindowAction;

// Row B2.12 (TASK-0678): « Percer »: a circle of the active sketch becomes a hole of the part that has the face of the sketch.
internal sealed record DrillCircleAction(Guid Circle) : WindowAction;

internal sealed record EndChainAction : WindowAction;

internal sealed record CloseChainAction : WindowAction;

internal sealed record NextPointAction(double A, double B) : WindowAction;

internal sealed record ToggleSketchItemAction(Guid Item) : WindowAction;

// ADR-0034 item 8: the commands of the window of the sketch. The items of a constraint are in the
// order of its kind (ADR-0033 item 3).
internal sealed record AddConstraintAction(string Kind, IReadOnlyList<Guid> Items, IReadOnlyList<double> Values) : WindowAction;

internal sealed record SetConstraintValueAction(Guid Constraint, IReadOnlyList<double> Values) : WindowAction;

internal sealed record MoveSketchPointAction(Guid Point, double X, double Y) : WindowAction;

internal sealed record DeleteSketchItemsAction(IReadOnlyList<Guid> Items) : WindowAction;

// ADR-0036 item 9: an extrude of the active sketch by the signed distance of the pad.
internal sealed record ExtrudeAction(double Distance) : WindowAction;

// ADR-0075 item 3 (phase R12a, TASK-0236): a sketch on the selected face, as the armed tap of ADR-0053 item 6 makes it.
internal sealed record SketchOnSelectedFaceAction : WindowAction;

// ADR-0075 item 3: the selected face for the panel and the scene: its line, whether a sketch can start on it (a curved
// face has no one plane), and its outline in pixels of the window.
// ADR-0077 item 4 (phase R12b, TASK-0245): the text and the segments of the selected edge, or null.
// ADR-0100 item 1 (phase R17a, TASK-0314): the short names of the face and of the edge for the path line, as "Face +z" and
// "Edge +x | +z", or null.
// ADR-0245 item 7 (phase P12, TASK-0558): the box or the cylinder that made the face, live or consumed, or null.
internal sealed record FaceLine(string Text, bool CanSketch, IReadOnlyList<(System.Numerics.Vector2 A, System.Numerics.Vector2 B)> Outline,
    string? EdgeText = null, IReadOnlyList<(System.Numerics.Vector2 A, System.Numerics.Vector2 B)>? Edge = null,
    string? Name = null, string? EdgeName = null, FacePrimitive? Primitive = null,
    // ADR-0266 item 2 (phase R29, TASK-0582): the arrow of the face, whose drag changes its value, and the value during a drag.
    (System.Numerics.Vector2 Foot, System.Numerics.Vector2 Tip)? Arrow = null, string? ArrowText = null);

// ADR-0245 item 7: the CreateBox or the CreateCylinder that made a face: the identifier of the command and its name.
internal sealed record FacePrimitive(Guid Feature, string Kind);

// ADR-0245 item 7: "Set size" opens the pad of the size in effect of the box or the cylinder.
internal sealed record EditSizeAction(Guid Feature) : WindowAction;

// ADR-0245 item 7: the new size of a box from its pad.
internal sealed record SetBoxSizeAction(Guid Box, double SizeX, double SizeY, double SizeZ) : WindowAction;

// ADR-0245 item 7: the new radius and height of a cylinder from its pad, which shows the diameter.
internal sealed record SetCylinderSizeAction(Guid Cylinder, double Radius, double Height) : WindowAction;

internal sealed record SetConeSizeAction(Guid Cone, double Radius, double Height) : WindowAction;

internal sealed record SetSphereSizeAction(Guid Sphere, double Radius) : WindowAction;

// ADR-0246 item 8 (phase P25, TASK-0559): "Remove" on the ring or in the command line. The host reads the dependants of the body:
// with none it removes the body, else it opens the card of the removal.
internal sealed record RemoveBodyAction(Guid Body) : WindowAction;

// ADR-0246 item 8: "Remove" or "Remove with its joints" on the card of the removal.
internal sealed record ConfirmRemoveAction(Guid Body, bool WithJoints) : WindowAction;

// ADR-0246 item 9: "Remove" on a row of an unresolved dependant in the structure view.
internal sealed record RemoveDependantAction(Design.Core.Features.DependantEntry Dependant) : WindowAction;

// ADR-0246 item 9: one row of an unresolved dependant: the entry, its text, and true when a command removes it.
internal sealed record UnresolvedRow(Design.Core.Features.DependantEntry Entry, bool Removable);

// Row P0.502 (TASK-0665): the start screen opens or deletes work that is not saved, and the person closes the notice on a file.
internal sealed record OpenKeptAction(string Path) : WindowAction;

internal sealed record DeleteKeptAction(string Path) : WindowAction;

internal sealed record CloseNoticeAction(FileNotice Notice) : WindowAction;

// The line of the document file in the panel: the name of the file, or null for an
// unsaved document, and the result of the last save or open. Finding V99 of the codebase review of 2026-11-06 (c)
// (TASK-0232): a host with no files, as the phone, has a line too, with the message only, so that a rejection shows.
// ADR-0102 item 7 (TASK-0316): the folder of the file, which the top bar shows after its name, or null.
// ADR-0100 item 4 (phase R17a, TASK-0314): the kind of the document, "part" or "assembly", for the rows of the document;
// null gives "part".
// ADR-0205 item 2 (TASK-0508): Save is true when the document has an origin where "Save" writes; only the phone has one.
internal sealed record DocumentLine(string? FileName, string? Message, bool Files = true, string? Folder = null, string? Kind = null, bool Save = false);

// ADR-0034 item 8: what the window of the sketch shows. Live holds each live sketch; Active is the
// record of the active sketch, or null in the mode Scene.
internal sealed record SketchPanel(
    IReadOnlyCollection<Design.Core.Queries.SketchInfo> Live,
    Design.Core.Queries.SketchInfo? Active,
    SketchToolKind Tool,
    bool ChainOpen,
    IReadOnlyList<Guid> Selection,
    string? Message,
    IReadOnlyList<HistoryStep>? Makes = null);

// ADR-0046 items 3 and 4: the place of a PNG file on an origin plane, and the calibration of a live
// image by two taps on it and a real distance.
internal sealed record PlaceImageAction(string Path, Guid Datum) : WindowAction;

internal sealed record StartCalibrationAction(Guid Image) : WindowAction;

internal sealed record CalibrateImageAction(double Distance) : WindowAction;

internal sealed record CancelCalibrationAction : WindowAction;

// ADR-0047 items 3 and 4: the proposal of a contour of a live image, and its accept or its reject.
internal sealed record ProposeContourAction(Guid Image) : WindowAction;

internal sealed record AcceptContourAction : WindowAction;

internal sealed record RejectContourAction : WindowAction;

// ADR-0046 items 3 and 4: what the window of the images shows. Calibrating is the image of the
// calibration, or null, and Points the number of its taps.
internal sealed record ImagePanel(IReadOnlyCollection<ImageRecord> Live, Guid? Calibrating, int Points, string? Message, int ProposalPoints = 0);

// Row B2.7 (TASK-0672, screens.md 2.1): the five spaces, in the order of the window.
internal enum Space
{
    Draw,
    Assemble,
    Animate,
    Check,
    Make,
}

// Row B2.7 (screens.md 2.2): a tool of a space. Slot is its place in the bar, or 0 for a tool that only "Plus" shows. A tool with no
// Run waits for a thing, and Hint says what it waits for.
// Row B2.8 (ADR-0309 items 2 and 3): Ring is the direction of the tool in the ring, in eighths of a turn from the top with the clock, and
// Letter is its key. Null is a tool that the ring does not hold, or that has no key.
internal sealed record SpaceTool(Space Space, string Key, string Name, string Icon, int Slot, Action? Run, bool On = false, string Hint = "", int? Ring = null, Client.Core.Input.InputKey? Letter = null);

// Row B2.7: a line of the list of the parts. Body is null for a group, which a press does not select.
internal sealed record PartLine(Guid Id, Guid? Body, string Name, int Depth, string? State, bool Failed, bool Hidden, bool Selected);

// Row B2.7: the lists that are open: "Pièces" in the spaces that do not open it, "Pièces" in « Fabriquer », and the checks in « Vérifier ».
internal readonly record struct OpenLists(bool Parts, bool Make, bool Checks);

// Row B2.7: the lists that the person left open, which the device keeps.
internal sealed record KeepListsAction(OpenLists Lists) : WindowAction;

// Row B2.8: the choices of the device: the ring with no bar of tools, a pull that stops at the first contact, and that the app already
// showed the faster way to a tool.
internal readonly record struct WindowChoices(bool RingOnly, bool StopAtContact, bool Faster);

internal sealed record KeepChoicesAction(WindowChoices Choices) : WindowAction;

// The state of the session for the fixed controls: the count of the entries of the log (null before the
// first read), and true when the document has its own file, false while it is in the folder of the unsaved documents, null for a host
// with no folder of documents.
// Row B2.9 (TASK-0676): Overlaps is the count of the pairs of live bodies that overlap and that no line of the list of the checks names.
// It is null when that check stopped with no answer (its limit of work, a body that it cannot read). OverlapsCurrent is false while it runs.
// ADR-0245 item 8: Change is the note of the last edit of a size (SizeNote), or null.
internal sealed record SessionStatus(int? Log, bool? Saved, int? Overlaps = 0, bool OverlapsCurrent = true)
{
    public string? Change { get; init; }
}

// Row B2.9 (TASK-0676): « Bilan », the worst word of all the checks, and the count of its lines. Good is only for checks that all ran on the
// present design and that all gave "good".
internal enum SummaryWord
{
    Refused,
    Running,
    NotVerified,
    Good,
}

internal sealed record ChecksSummary(SummaryWord Word, int Count);

// Row B2.7: what the bars of a frame show. Commands holds each command that can act now, with its name of the command line, and On the
// names of the ones that are on. Focus is the part that shows alone, and RingMay is true when a ring may open. Idle is true when no part, no card and no page is open. Summary is null when the design has nothing to checks.
internal sealed record BarsState(
    Vector2 Display,
    Vector4 Safe,
    bool Page,
    bool Idle,
    bool Sketching,
    DocumentLine? Document,
    SessionStatus Status,
    IReadOnlyList<LiveBody> Bodies,
    Guid? Selection,
    IReadOnlyList<(string Name, Action Run)> Commands,
    IReadOnlyList<string> On,
    IReadOnlyList<UnresolvedRow> Unresolved,
    ChecksSummary? Summary = null,
    Guid? Focus = null,
    bool RingMay = false);

// Row B2.9 (TASK-0676): a line of the list of the command field: its first name in the window, its name for the person, and what it does.
internal sealed record FieldCommand(string Key, string Name, Action Run);

// What the field says after an order: a text, the choices when two parts or two sizes fit, and the three buttons of a change that ran.
internal sealed record FieldAnswer(string Text, IReadOnlyList<string> Options, bool Again = false);

// The field takes the text of a refusal: its two hints and the bytes that it can have.
internal sealed record FieldReason(string Hint, string Short, int Bytes);

// What a frame of the field reads. Inset is the room of the bars and of the field, and Safe is the room under the field of a phone.
internal sealed record FieldState(
    Vector2 Display,
    Vector4 Inset,
    float Safe,
    FieldReason? Reason,
    IReadOnlyList<FieldCommand> Commands,
    Func<string, IReadOnlyList<FieldCommand>> Values,
    Func<string, bool> Reads);

// screens.md 2.4: a clear order that the person typed, the part or the size that the person chose, and the change done again with a part of it.
internal sealed record OrderAction(string Text) : WindowAction;

internal sealed record OrderChoiceAction(int Index) : WindowAction;

internal sealed record OrderAgainAction(double Part) : WindowAction;

// ADR-0199 items 1 to 6 (phase R23, TASK-0497): the joint that holds the selected body, as the host gives it to the window: the body,
// the joint, its kind, its value now (the value of the drag during a drag), the picture of the turn handle or null, the state and the
// note of the travel, and true during a drag of the handle. ADR-0240 item 4 (phase R38b1, TASK-0553): during a move drag of the joint
// gizmo, the text of the value and the pixel of the origin of the gizmo.
internal sealed record JointShown(
    Guid Body,
    Guid JointId,
    string Kind,
    JointValue Value,
    TurnHandle.Picture? Picture = null,
    TurnHandle.Travel Travel = TurnHandle.Travel.None,
    string? Note = null,
    bool Dragging = false,
    string? MoveText = null,
    Vector2? MoveAt = null)
{
    // Row S11.3: the limits of a ball or of a turning slide, for their pads.
    public JointLimits? Limits { get; init; }
}

// Row B2.10 (TASK-0677): an example of the start.
internal enum StartExample { Axis, Arm, Lid }

internal sealed record ExampleAction(StartExample Example) : WindowAction;

// Reject and Accept of the waiting proposal. The host applies them; no route of the surface does.
internal sealed record AcceptProposalAction(Guid Proposal) : WindowAction;

// A reject carries the value of its reason and its text, or null for each.
internal sealed record RejectProposalAction(Guid Proposal, string? Reason = null, string? Text = null) : WindowAction;

// Row B2.13 (TASK-0680): what the window gives to the proposal panel in one frame. The panel says each value (ProposalPanel.Around).
internal sealed record ProposalFrame(Vector2 Display, Vector4 Inset, Vector4 Free, IReadOnlyList<Vector4> Windows, IReadOnlyList<LiveBody> Bodies, string Unit, Guid? Page, bool Away, bool Sketching, bool Held, int? Log);

// Rows S5.8 and S5.9 (TASK-1678, TASK-1679, sheet electronique.md 5): what the person asks of the wiring.
internal abstract record WiringAction : WindowAction;

// Sheet is null for a sheet of the library that the project does not have.
internal sealed record AddPartAction(string Key, Guid? Sheet) : WiringAction;

internal sealed record ConnectAction(Guid Id, Guid A, string PinA, Guid B, string PinB, string? Key, Guid? Sheet, double? Length, string Color) : WiringAction;

// Row S5.10 (TASK-1681): a ready-made cable from plug to plug.
internal sealed record ConnectCableAction(Guid Id, Guid A, string PlugA, Guid B, string PlugB, string Key, Guid? Sheet, double? Length) : WiringAction;

// The number of the correction that the person takes.
internal sealed record FixAction(int Number) : WiringAction;

internal sealed record WireLengthAction(Guid Wire, double Length) : WiringAction;

internal sealed record DisconnectAction(Guid Wire) : WiringAction;

internal sealed record RemovePartAction(Guid Part) : WiringAction;

internal sealed record PlacePartAction(Guid Part) : WiringAction;

// The person looked at the plug, and its order is the order of the sheet.
internal sealed record ConfirmOrderAction(Guid Part, string Connector, string Method) : WiringAction;

internal sealed record WiringAgainAction : WiringAction;

// Row S5.16 (TASK-1689): the notice in one format, and the steps that the person did.
internal sealed record ExportNoticeAction(string Format) : WiringAction;

internal sealed record KeepStepsAction(IReadOnlyList<string> Done) : WiringAction;

// Row S5.15 (TASK-1690): the path of a wire, with the points of SetWirePath, and what the person does with one point: it leaves, or its clip changes. No point removes the path.
internal sealed record WirePathAction(Guid Wire, string Points) : WiringAction;

internal sealed record WirePointAction(int Point, bool Remove) : WiringAction;

// Row S3.7 (TASK-1682): what the person asks of the motor, the springs and the transmission of a joint. Origin is a word of ValueStates.
internal abstract record DriveAction : WindowAction;

// Typed has the numbers of a motor that the person types, and Key and Sheet are then null. A joint that has a motor gets this one in its place.
internal sealed record UseMotorAction(Guid Joint, string? Key, Guid? Sheet, IReadOnlyDictionary<string, double>? Typed, string Origin, string? Model = null) : DriveAction;

internal sealed record TurnMotorAction(Guid Motor) : DriveAction;

internal sealed record UseTransmissionAction(Guid Joint, string Kind, string Name, double First, double Second, bool Opposite) : DriveAction;

// Null is a pad with no number.
internal sealed record AddSpringAction(Guid Id, Guid Joint, bool Turns, double? Stiffness, string Origin) : DriveAction;

internal sealed record FreePlaceAction(Guid Spring, double? Place) : DriveAction;

internal sealed record SetDriveValueAction(Guid Sheet, string Key, string Unit, string? Condition, double? Value, string Origin, double? Spread = null) : DriveAction;

internal sealed record RemoveDriveAction(Guid Id) : DriveAction;

// Row S7.13 (TASK-1688): the line of « Vérifier » opens « Équilibre ».
internal sealed record OpenBalanceAction : WindowAction;

// P0.548: a material of the person, as the text of its data sheet.
internal sealed record AddMaterialAction(string Text) : WindowAction;

// B17.15: a change of the named sizes. The page saw a copy with the change first, when a part can change.
internal sealed record ExportShoppingAction(byte[] Table) : WindowAction;

internal sealed record NamedSizeAction(NamedSizes.Work Work) : WindowAction;

// Row S7.13: one step of the person on the floor, or on a part that touches it.
internal abstract record FloorAction : WindowAction;

internal sealed record SetFloorAction(FloorRecord Floor) : FloorAction;

internal sealed record RemoveFloorAction : FloorAction;

internal sealed record TouchAction(ContactShapeRecord Shape) : FloorAction;

// The numbers of the person for each pair of a part and the floor. Low alone is « Mon sol accroche assez ».
internal sealed record GripAction(IReadOnlyList<string> Surfaces, string Key, double? Low, double? Value, double? High) : FloorAction;

// Row S3.8: a change of the list « Ordres ». Seen is the list that the person saw.
internal sealed record ChangeOrdersAction(string Seen, OrderChange Change) : WindowAction;

// Row S3.9: « Arrêter » of the calculation of the motion.
internal sealed record StopMotionAction : WindowAction;

// Row S6.1 (TASK-1700): one step of the person on the conditions or on a trial of « Programmer ».
internal abstract record ProgramAction : WindowAction;

internal sealed record SetConditionsAction(Design.Contracts.Mechanics.MotionConditionsRecord Conditions) : ProgramAction;

internal sealed record RemoveTrialAction(Guid Id) : ProgramAction;

// Row S6.2 (ADR-0855): the seconds when a sensor touches. Null takes them away.
internal sealed record SetSensorAction(Guid Component, string? Seconds) : ProgramAction;

// Row S7.15: « Garder l'essai » of a motion on the floor.
internal sealed record KeepRunAction : WindowAction;

// Row S3.10: « Voir » of the card of the motion puts the drawing at the instant at which the motion fails.
internal sealed record SeeMotionAction(double? Time, Guid? Body) : WindowAction;

// « Corriger » opens the proposals of the card, and « Revenir » closes them.
internal sealed record FixMotionAction : WindowAction;

internal sealed record ApplyMotionFixAction(int Number) : WindowAction;
