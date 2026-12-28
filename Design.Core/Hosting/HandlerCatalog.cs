using Design.Contracts.Handlers;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Design.Core.Hosting;

// Per ADR-0016: one list of handlers, used by each host and by the canonical
// replay determinism gate.
//
// Before this catalog existed, seven positions in the solution registered
// handlers by hand. The consequence was register entry R-0003: the canonical
// gate registered two handlers and each host registered five, therefore the
// gate did not exercise the set that the hosts use.
//
// The list is explicit. It is not a scan of the assembly. Two reasons:
// replay determinism needs a fixed set and a fixed order, and a scan makes the
// set implicit at the moment when a person most needs to read it.
//
// A narrow unit test registers its own handlers on purpose. Such a test checks
// one behaviour of the bus, and it must not receive each handler. Use this
// catalog for a host and for a gate that must agree with a host.
public static class HandlerCatalog
{
    // ADR-0083 item 2 (TASK-0258): assets is the store of the assets of the host, which the handler of ImportStl reads;
    // a host with no store gives null, and its imports are refused.
    public static IReadOnlyList<ICommandHandler> CommandHandlers(IAssetSource? assets = null) =>
    [
        new NoOpCommandHandler(),
        new CreateBoxCommandHandler(),
        new CreateCylinderCommandHandler(),
        new CreateConeCommandHandler(),
        new CreateSphereCommandHandler(),
        new CreateTorusCommandHandler(),
        new TranslateCommandHandler(),
        new RotateCommandHandler(),
        new SubtractCommandHandler(),
        // Phase K16 (TASK-0433): the union and the intersection, in the form of Subtract.
        new UnionCommandHandler(),
        new IntersectCommandHandler(),
        new HoleCommandHandler(), // ADR-0198, phase K23, TASK-0496
        new ChamferEdgesCommandHandler(), // ADR-0301, row B3.1, TASK-0662
        new RoundEdgesCommandHandler(), // ADR-0304, row B3.2, TASK-0666
        new RepeatShapeCommandHandler(), // ADR-0606, row B6.2, TASK-1209
        new SetRepeatCommandHandler(), // ADR-0606 item 11, row B6.3, TASK-1219
        new MirrorBodyCommandHandler(), // row B6.6, TASK-1227
        new SetMirrorCommandHandler(), // row B6.6, TASK-1227
        new HollowBodyCommandHandler(), // ADR-0607, row B4.1, TASK-1210
        new SetHollowCommandHandler(), // ADR-0314, row B4.4, TASK-0690
        new CutForLidCommandHandler(), // ADR-0616, row B5.2, TASK-1225
        new CreateLidCommandHandler(), // ADR-0616 item 4, row B5.2, TASK-1225
        new SetLidCommandHandler(), // ADR-0616 item 6, row B5.2, TASK-1225
        new AddTongueCommandHandler(), // ADR-0315, row B5.12, TASK-0693
        new CutTongueGrooveCommandHandler(), // ADR-0315, row B5.12, TASK-0693
        new SetTongueCommandHandler(), // ADR-0315, row B5.12, TASK-0693
        new RenameBodyCommandHandler(),
        new SetBodyVisibilityCommandHandler(),
        new SetBodyRoleCommandHandler(), // ADR-0197 item 2, TASK-0494
        new UndoCommandHandler(),
        new RedoCommandHandler(),
        new CreateSketchCommandHandler(),
        new AddSketchPointCommandHandler(),
        new AddSketchLineCommandHandler(),
        new AddSketchCircleCommandHandler(),
        new AddSketchArcCommandHandler(),
        new AddSketchConstraintCommandHandler(),
        new SetSketchConstraintValueCommandHandler(),
        new MoveSketchPointCommandHandler(),
        new DeleteSketchItemCommandHandler(),
        new ExtrudeCommandHandler(),
        new PlaceImageCommandHandler(),
        new CalibrateImageCommandHandler(),
        new SetExtrudeDistanceCommandHandler(),
        // ADR-0245 item 1 (phase P12, TASK-0558): the size of a box or a cylinder in effect.
        new SetBoxSizeCommandHandler(),
        new FreeBaseCommandHandler(), new UnfreeBaseCommandHandler(), new MoveCagePointsCommandHandler(), new SetCageCreaseCommandHandler(), new KeepMatterCommandHandler(), // ADR-0879
        new SetCylinderSizeCommandHandler(),
        new SetConeSizeCommandHandler(),
        new SetSphereSizeCommandHandler(),
        // ADR-0609 (row B3.5, TASK-1214): a chamfer and a round change, and a step leaves its body.
        new SetChamferCommandHandler(),
        new SetRoundCommandHandler(),
        new RemoveFeatureCommandHandler(),
        new CreateDatumCommandHandler(),
        new AddSketchReferenceCommandHandler(),
        new AddPartReferenceCommandHandler(),
        new ImportStlCommandHandler(assets),
        // ADR-0153 item 6 (phase P10.1, TASK-0389): the commands of a sheet.
        new CreateSheetCommandHandler(),
        new RenameSheetCommandHandler(),
        new RemoveSheetCommandHandler(),
        new AddSheetViewCommandHandler(),
        new MoveSheetViewCommandHandler(),
        new SetSheetViewLinesCommandHandler(),
        new ScaleSheetViewCommandHandler(),
        new MoveSheetViewsCommandHandler(),
        new AddSheetSectionCommandHandler(),
        new SetSheetTitleCommandHandler(),
        new RemoveSheetViewCommandHandler(),
        new PlaceSheetDimensionCommandHandler(),
        new RemoveSheetDimensionCommandHandler(),
        // ADR-0191 item 3 (phase P11.0, TASK-0474): the placement of a body.
        new PlaceBodyCommandHandler(),
        new AddInstanceCommandHandler(),
        new AddPatternCommandHandler(),
        new MakeIndependentCommandHandler(),
        // ADR-0193 item 6 (phase P11a, TASK-0479): the commands of a joint.
        new AddJointCommandHandler(),
        new SetJointValueCommandHandler(),
        new RemoveJointCommandHandler(),
        // ADR-0194 items 2 and 4 (phase P11b, TASK-0489).
        new SetJointStateCommandHandler(),
        new SetJointLimitsCommandHandler(), // ADR-0249 item 1, TASK-0564
        new AddRequirementCommandHandler(), // ADR-0226 item 6, TASK-0538
        new SetRequirementStatusCommandHandler(), // ADR-0226 item 6, TASK-0538
        new RemoveRequirementCommandHandler(), // ADR-0226 item 6, TASK-0538
        new AddGroupCommandHandler(), // ADR-0235 item 6, TASK-0547
        new RemoveGroupCommandHandler(), // ADR-0235 item 6, TASK-0547
        new AddIntendedContactCommandHandler(), // ADR-0254 item 2, TASK-0570
        new RemoveIntendedContactCommandHandler(), // ADR-0254 item 2, TASK-0570
        new AddScrewCommandHandler(), // ADR-0255 item 2, TASK-0571
        new RemoveScrewCommandHandler(), // ADR-0255 item 2, TASK-0571
        new AddFitCommandHandler(), // ADR-0298 item 2, TASK-0659
        new SetFitCommandHandler(), // ADR-0298 item 2, TASK-0659
        new RemoveFitCommandHandler(), // ADR-0298 item 2, TASK-0659
        new AddDataSheetCommandHandler(), // ADR-0604 item 3, TASK-1205
        new SetDataValueCommandHandler(), // ADR-0604 item 3, TASK-1205
        new RemoveDataValueCommandHandler(), // ADR-0604 item 3, TASK-1205
        new RemoveDataSheetCommandHandler(), // ADR-0604 item 3, TASK-1205
        new SetBodyMaterialCommandHandler(), // ADR-0604 item 6, TASK-1205
        new SetBodyMassCommandHandler(), // ADR-0805 item 1, TASK-1622
        new SetBodyProcessCommandHandler(), // ADR-0610 item 2, TASK-1216
        new RemoveBodyCommandHandler(), // ADR-0246 item 1, TASK-0559
        new PlaceByConnectorsCommandHandler(),
        new AddMotorCommandHandler(), // ADR-0807 item 1, TASK-1626
        new SetMotorCommandHandler(), // ADR-0807 item 1, TASK-1626
        new RemoveMotorCommandHandler(), // ADR-0807 item 1, TASK-1626
        new AddSpringCommandHandler(), // ADR-0807 item 2, TASK-1626
        new SetSpringCommandHandler(), // ADR-0807 item 2, TASK-1626
        new RemoveSpringCommandHandler(), // ADR-0807 item 2, TASK-1626
        new AddHardwareCommandHandler(), // ADR-0876 item 2, TASK-1737
        new SetHardwareCommandHandler(), // ADR-0876 item 2, TASK-1737
        new RemoveHardwareCommandHandler(), // ADR-0876 item 2, TASK-1737
        new AddFasteningCommandHandler(), // ADR-0881 item 3, TASK-1743
        new SetFasteningCommandHandler(), // ADR-0881 item 4, TASK-1743
        new RemoveFasteningCommandHandler(), // ADR-0881 item 5, TASK-1743
        new SetHoleCommandHandler(), // ADR-0881 item 2, TASK-1743
        new AddTransmissionCommandHandler(), // ADR-0807 item 3, TASK-1626
        new SetTransmissionCommandHandler(), // ADR-0807 item 3, TASK-1626
        new RemoveTransmissionCommandHandler(), // ADR-0807 item 3, TASK-1626
        new AddMotionCommandHandler(), // ADR-0808 item 1, TASK-1627
        new SetMotionCommandHandler(), // ADR-0808 item 1, TASK-1627
        new RemoveMotionCommandHandler(), // ADR-0808 item 1, TASK-1627
        new SetMotionConditionsCommandHandler(), // ADR-0854 item 1, TASK-1700
        new AddMotionTrialCommandHandler(), // ADR-0854 item 3, TASK-1700
        new RemoveMotionTrialCommandHandler(), // ADR-0854 item 3, TASK-1700
        new SetFloorCommandHandler(), // ADR-0810 item 1, TASK-1632
        new RemoveFloorCommandHandler(), // ADR-0810 item 1, TASK-1632
        new SetContactShapeCommandHandler(), // ADR-0810 item 2, TASK-1632
        new RemoveContactShapeCommandHandler(), // ADR-0810 item 2, TASK-1632
        new SetBodyLookCommandHandler(), // ADR-0874 item 2, TASK-1734
        new AddComponentCommandHandler(), // ADR-0812 item 1, TASK-1634
        new RenameComponentCommandHandler(), // ADR-0812 item 1, TASK-1634
        new SetComponentSheetCommandHandler(), // ADR-0812 item 3, TASK-1634
        new SetComponentBodyCommandHandler(), // ADR-0812 item 4, TASK-1634
        new SetComponentSettingCommandHandler(), // ADR-0812 item 2, TASK-1634
        new RemoveComponentCommandHandler(), // ADR-0812 item 1, TASK-1634
        new ConnectPinsCommandHandler(), // ADR-0813 item 4, TASK-1635
        new ConnectPlugsCommandHandler(), // ADR-0813 item 5, TASK-1635
        new SetConnectionCommandHandler(), // ADR-0813 item 6, TASK-1635
        new DisconnectPinsCommandHandler(), // ADR-0813 item 6, TASK-1635
        new ConfirmPinOrderCommandHandler(), // ADR-0813 item 2, TASK-1635
        new SetElectricConditionsCommandHandler(), // ADR-0813 item 3, TASK-1635
        new SetWirePathCommandHandler(), // ADR-0834 item 2, TASK-1669
        new RemoveWirePathCommandHandler(), // ADR-0834 item 2, TASK-1669
        new AddStrengthCheckCommandHandler(), // ADR-0814 item 1, TASK-1639
        new SetStrengthCheckCommandHandler(), // ADR-0814 item 1, TASK-1639
        new RemoveStrengthCheckCommandHandler(), // ADR-0814 item 1, TASK-1639
        new AddSavedViewCommandHandler(), // ADR-0317 item 2, TASK-0695
        new SetSavedViewCommandHandler(), // ADR-0317 item 2, TASK-0695
        new RemoveSavedViewCommandHandler(), // ADR-0317 item 2, TASK-0695
        new AddNamedSizeCommandHandler(), // ADR-0878, TASK-1739
        new SetNamedSizeCommandHandler(), // ADR-0878, TASK-1739
        new RemoveNamedSizeCommandHandler(), // ADR-0878, TASK-1739
        new SetSizeFormulaCommandHandler(), // ADR-0878, TASK-1739
    ];

    public static IReadOnlyList<IQueryHandler> QueryHandlers() =>
    [
        new GetBoundingBoxQueryHandler(),
        new GetTessellationQueryHandler(),
        new GetBodyInfoQueryHandler(),
        new GetSketchQueryHandler(),
        new GetDatumQueryHandler(),
        new GetFaceAtQueryHandler(),
        new GetFacesQueryHandler(),
        new GetFeaturesQueryHandler(),
        new GetPartReferencesQueryHandler(),
        new GetSheetQueryHandler(),
        new GetViewLinesQueryHandler(),
        new GetMassPropertiesQueryHandler(),
        new GetDistanceQueryHandler(),
        new GetAngleQueryHandler(),
        new CheckInterferenceQueryHandler(),
        new GetConnectorsQueryHandler(),
        new GetSheetsQueryHandler(),
        new GetJointsQueryHandler(), // ADR-0193 item 7, TASK-0479
        new GetFreeMotionsQueryHandler(), // ADR-0231 item 6, TASK-0543
        new GetRequirementsQueryHandler(), // ADR-0226 item 7, TASK-0538
        new GetGroupsQueryHandler(), // ADR-0235 item 8, TASK-0547
        new GetIntendedContactsQueryHandler(), // ADR-0254 item 5, TASK-0570
        new GetScrewsQueryHandler(), // ADR-0255 item 5, TASK-0571
        new GetFitsQueryHandler(), // ADR-0298 item 4, TASK-0659
        new GetDataSheetsQueryHandler(), // ADR-0604 item 3, TASK-1205
        new GetLibraryQueryHandler(), // ADR-0604 item 9, TASK-1207
        new GetMakingQueryHandler(), // ADR-0604 item 6, TASK-1205
        new GetInertiaQueryHandler(), // ADR-0805 item 3, TASK-1622
        new CheckScrewsQueryHandler(), // ADR-0256, TASK-0572
        new CheckToolAccessQueryHandler(), // ADR-0264, TASK-0580
        new GetBodyDependantsQueryHandler(), // ADR-0246 item 3, TASK-0559
        new GetCageQueryHandler(), new GetUnfreedZonesQueryHandler(), // ADR-0879
        new CheckTravelQueryHandler(), // ADR-0195, TASK-0490
        new CheckPosesQueryHandler(), // ADR-0215, TASK-0524
        new CheckEnvelopeQueryHandler(), // ADR-0201, TASK-0500
        new CheckAssemblyOrderQueryHandler(), // ADR-0200, TASK-0499
        new CheckWallsAndGapsQueryHandler(), // ADR-0250, TASK-0565
        new CheckFitsQueryHandler(), // ADR-0299, TASK-0660
        new CheckMakingQueryHandler(), // ADR-0613, TASK-1221
        new GetWallRangeQueryHandler(), // ADR-0302, TASK-0663
        new CheckBendingQueryHandler(), // row S4.1, TASK-1617
        new GetThinZonesQueryHandler(), // row S4.2, TASK-0820
        new GetBodiesQueryHandler(),
        new ProposeSheetDimensionsQueryHandler(), // ADR-0203, TASK-0504
        new GetMotorsQueryHandler(), // ADR-0807 item 7, TASK-1626
        new GetSpringsQueryHandler(), // ADR-0807 item 7, TASK-1626
        new GetHardwareQueryHandler(), // ADR-0876 item 4, TASK-1737
        new GetShoppingListQueryHandler(), // ADR-0889, TASK-1756
        new GetFasteningsQueryHandler(), // ADR-0881 item 6, TASK-1743
        new GetTransmissionsQueryHandler(), // ADR-0807 item 7, TASK-1626
        new GetMotionsQueryHandler(), // ADR-0808 item 4, TASK-1627
        new GetMotionConditionsQueryHandler(), // ADR-0854 item 1, TASK-1700
        new GetMotionTrialsQueryHandler(), // ADR-0854 item 3, TASK-1700
        new GetNamedSizesQueryHandler(), // ADR-0878 item 4, TASK-1739
        new ProposeNamedSizeChangeQueryHandler(), // ADR-0878 item 5, TASK-1746
        new CheckMotionQueryHandler(), // ADR-0815, TASK-1640
        new CheckStanceQueryHandler(), // ADR-0818, TASK-1648
        new GetStanceMarksQueryHandler(), // ADR-0846, TASK-1688
        new GetFloorQueryHandler(), // ADR-0810 item 5, TASK-1632
        new GetContactShapesQueryHandler(), // ADR-0810 item 5, TASK-1632
        new GetLooksQueryHandler(), // ADR-0874 item 4, TASK-1734
        new GetComponentsQueryHandler(), // ADR-0812 item 6, TASK-1634
        new GetComponentBodyStepsQueryHandler(), // ADR-0409 item 2, TASK-0825
        new CheckPlugAccessQueryHandler(), // ADR-0828, TASK-1661
        new CheckWirePathQueryHandler(), // ADR-0834, TASK-1670
        new CheckWireMotionQueryHandler(), // ADR-0414, TASK-0833
        new CheckBoxHeatQueryHandler(), // ADR-0828 item 6, TASK-1661
        new GetElectricNetsQueryHandler(), // ADR-0813 item 8, TASK-1635
        new GetWiringStepsQueryHandler(), // row S5.16, TASK-1689
        new GetWirePathsQueryHandler(), // ADR-0834 item 4, TASK-1669
        new CheckElectricQueryHandler(), // ADR-0813 item 9, TASK-1635
        new GetStrengthChecksQueryHandler(), // ADR-0814 item 3, TASK-1639
        new CheckCatchQueryHandler(), // ADR-0814 item 4, TASK-1639
        new CheckStrengthQueryHandler(), // ADR-0837, TASK-1674
        new GetMeasuredErrorsQueryHandler(), // ADR-0827 item 3, TASK-1660
        new GetSavedViewsQueryHandler(), // ADR-0317 item 2, TASK-0695
    ];

    public static void RegisterAll(CommandRegistry commands, QueryRegistry queries, IAssetSource? assets = null)
    {
        foreach (var handler in CommandHandlers(assets))
            commands.Register(handler);

        foreach (var handler in QueryHandlers())
            queries.Register(handler);
    }
}
