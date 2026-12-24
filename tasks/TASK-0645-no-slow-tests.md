---
id: 0645
title: The slow tests that the owner does not want are gone, and small tests hold their rules
status: Done
phase: P0.293
opened: 2026-12-24
depends-on: [0643, 0646]
governed-by: [0143, 0147, 0155, 0164, 0165, 0173, 0180, 0182, 0183, 0185, 0187, 0188, 0191, 0193, 0195, 0196, 0200, 0206, 0220, 0225, 0239, 0244, 0245, 0247, 0248, 0256, 0262, 0264, 0267, 0273, 0275, 0280, 0283, 0289, 0290, 0291]
writes:
  create:
    - tasks/TASK-0645-no-slow-tests.md
    - Engine.Tests/Features/KernelWalkTests.cs
    - Engine.Tests/Queries/NearestTreeTests.cs
  modify:
    - tasks/TASK-0645-no-slow-tests.md
    - Engine.Tests/Assembly/BookcaseCaseTests.cs
    - Engine.Tests/Assembly/BookcaseModuleCase.cs
    - Engine.Tests/Assembly/BookcaseScenarioTests.cs
    - Engine.Tests/Assembly/LampSupportCase.cs
    - Engine.Tests/Assembly/LampSupportCaseTests.cs
    - Engine.Tests/Commands/CreateSphereAndTorusCommandTests.cs
    - Engine.Tests/Commands/InstanceTests.cs
    - Engine.Tests/Commands/JointTests.cs
    - Engine.Tests/Commands/PlaceBodyTests.cs
    - Engine.Tests/Commands/PrimitiveSizeTests.cs
    - Engine.Tests/DocumentSessionConcurrencyTests.cs
    - Engine.Tests/DocumentSessionReentryTests.cs
    - Engine.Tests/Drawing/SectionCutTests.cs
    - Engine.Tests/Drawing/SheetViewTests.cs
    - Engine.Tests/Drawing/ViewCurvesTests.cs
    - Engine.Tests/Export/StepSampleFilesTests.cs
    - Engine.Tests/Features/FeatureListTests.cs
    - Engine.Tests/Features/KeptBooleanCollection.cs
    - Engine.Tests/Features/KeptBooleanTests.cs
    - Engine.Tests/Features/RegenerationTests.cs
    - Engine.Tests/Hosting/DocumentWriteGateTests.cs
    - Engine.Tests/Http/AgentForkTests.cs
    - Engine.Tests/Http/DocumentEndpointTests.cs
    - Engine.Tests/Http/EngineHostStopTests.cs
    - Engine.Tests/Http/HostGuardTests.cs
    - Engine.Tests/Http/HttpConcurrencyTests.cs
    - Engine.Tests/Http/PoseSequenceTests.cs
    - Engine.Tests/Http/ProposalPreviewTests.cs
    - Engine.Tests/Kernel/KernelWorkTests.cs
    - Engine.Tests/Kernel/PlaneCutTests.cs
    - Engine.Tests/Kernel/SideFilterTests.cs
    - Engine.Tests/OneSystem.cs
    - Engine.Tests/Pipeline/QuickCheckTests.cs
    - Engine.Tests/Queries/CheckAssemblyOrderTests.cs
    - Engine.Tests/Queries/CheckInterferenceQueryTests.cs
    - Engine.Tests/Queries/CheckPosesTests.cs
    - Engine.Tests/Queries/CheckScrewsTests.cs
    - Engine.Tests/Queries/CheckSlideTests.cs
    - Engine.Tests/Queries/CheckToolAccessTests.cs
    - Engine.Tests/Queries/CheckTravelTests.cs
    - Engine.Tests/Queries/GetConnectorsQueryTests.cs
    - Engine.Tests/Queries/MeasureQueryTests.cs
    - Engine.Tests/Queries/MeshCrossingsTests.cs
    - Engine.Tests/Queries/PairCheckWorkTests.cs
    - Engine.Tests/Scenarios/ScenarioFixtures.cs
    - Engine.Tests/Scenarios/ScenarioHarnessTests.cs
    - docs/CURRENT-STATE.md
    - docs/INDEX.md
    - docs/adr/0155-the-views-of-a-sheet.md
    - docs/adr/0173-a-lost-runner-gets-one-automatic-re-run.md
    - docs/adr/0191-the-placement-of-a-body.md
    - docs/adr/0206-the-pair-check-of-bodies-with-holes.md
    - docs/adr/0220-the-fork-of-the-agent.md
    - docs/adr/0244-one-harness-takes-the-builder-of-a-scenario-and-its-criteria.md
    - docs/adr/0245-the-size-of-a-box-or-a-cylinder-and-the-checks-after-a-rebuild.md
    - docs/adr/0267-the-bookcase-scenario.md
    - docs/adr/0275-some-tests-run-on-linux-only.md
    - docs/adr/0283-a-prism-in-a-passage-before-the-sweeps.md
    - docs/adr/0290-a-merge-waits-for-the-quick-check-of-the-pc.md
    - .github/workflows/ci.yml
    - Engine.Tests/Governance/KeptBooleanCollectionGateTests.cs
    - docs/design/lane/order.template.md
    - docs/design/order.md
    - docs/fr/choix-faits-sans-toi.md
    - docs/fr/ou-on-en-est.md
    - docs/roadmap.md
    - eng/quick-check/readers.txt
    - eng/quick-check/slow-tests.txt
    - eng/test-floor.txt
    - tasks/TASK-0466-the-lamp-support-case.md
  forbid:
    - Engine.Contracts/**
    - Engine.Core/**
    - Engine.Kernel/**
    - Engine.Api.Http/**
---

# TASK-0645 — The slow tests that the owner does not want are gone, and small tests hold their rules

This task uses Simplified Technical English (ASD-STE100). See `CLAUDE.md`, section "Language".

## Context

The list of the slow tests had about 50 tests. The owner read what they do on 2026-12-24. He asked to remove two groups: the tests
of whole objects (the shelf, the lamp), and the long tests of load and of wide comparisons. He does not think that they help in the
long term.

## Goal

A slow test does not come back, and no rule of the calculation loses its last guard.

## Scope

In: the two groups of tests, a small test for each rule that no other test holds, the lists of the quick check, and the decisions
that name a removed test.

Out: the test that gives one result on each platform (promise 6 of the charter), the tests of the tools of the lanes and of the
commits, and three tests of the window. They stay slow, and the quick check runs them only when a change touches them.

## Acceptance criteria

- [x] The table below gives the tests that hold the rule of each removed test. The ledger entry gives each rule with no guard now.
- [x] Each new test takes less than one second.
- [x] A second agent plants faults that the old test saw, and the new test sees them too.

## Outcome

See the ledger entry v0.634. The table gives each removed test and the small test that holds its rule.

| Removed test | What holds its rule now |
|---|---|
| `CheckTravelTests.A_Body_Under_The_Child_Turns_With_It` | `CheckTravelTests.A_Body_Under_The_Child_Turns_With_It_And_Is_Named` |
| `CheckTravelTests.A_Travel_Just_Below_A_Whole_Turn_Meets_A_Body_On_Its_Way` | `CheckTravelTests.A_Travel_Just_Below_A_Whole_Turn_Meets_A_Body` |
| `CheckTravelTests.Limits_Of_One_Direction_Have_One_Sample_And_A_Travel_Crosses_A_Half_Turn` | `CheckTravelTests.Limits_Of_One_Direction_Have_One_Sample`, `CheckTravelTests.A_Travel_Crosses_A_Half_Turn`, `CheckSlideTests.A_Slide_Has_At_Most_4096_Samples` |
| `CheckPosesTests.Each_Pose_Gives_The_Answer_Of_The_Commands` | `CheckPosesTests.A_Pose_Of_Two_Joints_Gives_The_Answer_Of_The_Commands`, `CheckPosesTests.The_Crossings_Of_A_Mesh_Body_And_Its_Joint_Parent_Are_No_Fault_In_A_Pose` |
| `CheckAssemblyOrderTests.A_Round_Pin_In_Its_Hole_Leaves_Along_Its_Axis` | `CheckAssemblyOrderTests.A_Peg_In_A_Round_Hole_Leaves_Along_Its_Axis`, `CheckAssemblyOrderTests.A_Prism_In_A_Passage_Needs_At_Most_Five_Intersections`, `CheckAssemblyOrderTests.A_Peg_That_Overlaps_Its_Round_Hole_Is_Stuck_In_Each_Direction`, `CheckAssemblyOrderTests.A_Plate_With_An_Open_Slot_Leaves_Its_Peg_On_The_Closed_Side` |
| `CheckToolAccessTests.A_Body_Beside_The_Axis_Blocks_Only_A_Tool_That_Reaches_It` | `CheckToolAccessTests.A_Body_Beside_The_Axis_Blocks_A_Tool_That_Reaches_It` |
| `CheckScrewsTests.The_Head_Needs_A_Smaller_Hole_And_Room_Above_The_Seat` | `CheckScrewsTests.A_Hole_As_Large_As_The_Head_Does_Not_Hold_It`, `CheckScrewsTests.A_Cap_On_The_Seat_Blocks_A_Head_Above_The_Seat_Only` |
| `GetConnectorsQueryTests.An_Extrude_Of_A_Circle_Gives_Its_Axis_And_Each_Other_Curved_Face_Has_No_Frame` | `GetConnectorsQueryTests.The_Side_Of_A_Cone_And_Of_An_Arc_Have_No_Frame`, `GetConnectorsQueryTests.An_Extrude_Of_A_Circle_Gives_Its_Axis_And_Its_Item`, `GetConnectorsQueryTests.The_Surface_Of_A_Sphere_Has_No_Frame` |
| `JointTests.A_Curved_Face_That_Is_Not_The_Side_Of_A_Cylinder_Is_No_Connector` | `JointTests.The_Side_Of_A_Cone_Is_No_Connector` |
| `RegenerationTests.Each_Live_Body_Has_The_Solid_That_A_Build_From_Nothing_Gives_After_Each_Command` | `RegenerationTests.A_Cut_Whose_Operand_Fails_Has_The_Fault`, `RegenerationTests.An_Edit_Of_One_Operand_Keeps_The_Distance_In_Effect_Of_The_Other` |
| `FeatureListTests.The_Fold_Gives_What_A_Walk_Of_The_Whole_Log_Gives_After_Each_Command` | `FeatureListTests.The_Fold_Of_A_Written_Log_Gives_What_The_Walk_Gives` |
| `DocumentWriteGateTests.Each_Query_Of_The_Catalog_Leaves_The_Document_And_The_Events_As_They_Were` | `DocumentWriteGateTests.No_Query_Of_The_Catalog_Changes_The_Document_The_Events_Or_The_Geometry`, `DocumentWriteGateTests.No_Query_Of_The_Screws_Changes_The_Document_The_Events_Or_The_Geometry` |
| `DocumentSessionConcurrencyTests.Commands_Queries_And_Snapshot_Copies_In_Parallel_Never_Overlap` | `DocumentSessionConcurrencyTests.Each_Call_Waits_While_A_Read_Holds_The_Section`, `DocumentSessionReentryTests.A_Query_Handler_That_Calls_The_Session_Gets_An_Exception` |
| `PoseSequenceTests.Twenty_Poses_Through_The_Preview_Give_The_Overlap_Of_One_Pose_And_Change_Nothing` | `PoseSequenceTests.A_Pose_Through_The_Preview_Gives_The_Overlap_Of_A_Body_That_Only_Moves`, `PoseSequenceTests.A_Body_That_Only_Slides_Or_Only_Turns_Is_Checked_Again` |
| `ProposalPreviewTests.A_Pair_Above_The_Bound_Of_Work_Has_The_State_Limit` | `ProposalAcceptTests.The_Checks_Of_One_Preview_Share_One_Bound_Of_Work`, `ProposalPreviewTests.A_Pair_That_The_Piece_Limit_Refuses_Spends_No_Work_Of_The_Preview` |
| `DocumentEndpointTests.A_Name_That_Is_Not_A_Plain_File_Name_Is_Refused` | `DocumentEndpointTests.Each_Name_That_Is_Not_A_Plain_File_Name_Is_Refused` |
| `HttpConcurrencyTests.Queries_And_Commands_In_Parallel_Get_No_Http_500` | `HttpConcurrencyTests.No_Route_Reads_The_Document_Or_The_Backend_Of_The_Host` |
| `HostGuardTests.A_Change_Of_The_Configuration_File_After_The_Start_Starts_No_Endpoint` | `HostGuardTests.A_Reload_Of_The_Configuration_After_The_Start_Starts_No_Endpoint` |
| `EngineHostStopTests.A_Stop_Frees_The_Backend_Only_After_The_Running_Command_Ends` | `EngineHostStopTests.A_Stop_And_A_Disposal_Free_The_Backend_Only_After_The_Running_Command_Ends` |
| `SectionCutTests.The_Cut_By_A_Plane_Gives_The_Section_Of_The_Subtract_Of_A_Box` | `SectionCutTests.A_Section_Has_The_Length_Of_Its_Parent_In_Each_Look`, `SectionCutTests.A_Cut_Through_A_Point_Far_From_The_Solid_Is_Closed`, `SectionCutTests.A_Cut_On_A_Face_In_Pieces_Has_No_Cap`, `SectionCutTests.A_Cut_Of_Two_Pieces_With_A_Gap_Is_Closed` |
| `SectionCutTests.The_Cut_Of_A_Sphere_Splits_Far_Fewer_Polygons_Than_The_Subtract_Of_A_Box` | `SectionCutTests.A_Cut_Splits_Each_Polygon_One_Time_And_Its_Cap_Has_Few_Walls` |
| `SheetViewTests.A_Read_Of_Three_Views_Of_A_Sphere_Gives_Its_Circles` | `SheetViewTests.The_Curves_On_The_Paper_Have_The_Size_Of_The_Design_At_The_Scale_Of_The_View`, `SheetViewTests.A_Read_Builds_The_BRep_Again_When_A_Body_Changes_And_Keeps_None_Of_A_Body_That_Is_Gone` |
| `SheetViewTests.A_View_Of_Any_Length_Gives_The_Curves_Of_The_Design` | `SheetViewTests.A_Frame_Of_Any_Length_Has_A_Finite_Length_And_Eye`, `SheetViewTests.The_Curves_On_The_Paper_Have_The_Size_Of_The_Design_At_The_Scale_Of_The_View`, `ViewCurvesTests.A_Frame_Of_Any_Length_Gives_The_Curves_Of_The_Design` |
| `ViewCurvesTests.The_Outline_Of_A_Sphere_Is_One_Whole_Circle` | `ViewCurvesTests.The_Outline_Of_A_Sphere_Is_The_Circle_Of_The_Design` |
| `PlaceBodyTests.The_Mass_Of_A_Cut_Of_A_Placed_Result_Of_A_Step_Has_Its_Centre_In_Its_Place` | `PlaceBodyTests.The_Mass_Of_A_Cut_Of_A_Placed_Step_Moves_One_Time`, `PlaceBodyTests.The_Mass_Of_A_Placed_Cut_Moves_From_The_Place_Of_Its_First_Body` |
| `PlaceBodyTests.The_Section_Of_A_Sheet_Cuts_A_Placed_Body_In_Its_Place` | `PlaceBodyTests.A_Section_Cuts_A_Placed_Body_In_Its_Place` |
| `CreateSphereAndTorusCommandTests.A_Sphere_Cuts_A_Hole_Of_One_Name` | `KernelWorkTests.The_Work_Of_A_Subtract_Stays_Below_A_Bound`, `KernelWorkTests.A_Point_Near_The_Plane_Needs_No_Exact_Sign`, `KernelWorkTests.Each_Walk_Of_A_Deep_Tree_Needs_A_Small_Stack_Only` |
| `PrimitiveSizeTests.A_New_Diameter_Of_The_Collar_Rebuilds_The_Knob_And_The_Check_Reads_It` | `PrimitiveSizeTests.The_Check_Of_A_Pair_Reads_The_New_Size`, `PrimitiveSizeTests.A_Placed_Box_Keeps_Its_Place_And_Takes_Its_First_Size_Again` |
| `BookcaseScenarioTests.A_Stale_Proposal_Asks_Again_Only_When_Its_Result_Differs` | `ProposalAcceptTests.A_Commit_That_Changes_The_Result_Applies_Nothing_And_Shows_The_New_Preview`, `ProposalAcceptTests.A_Commit_That_Does_Not_Change_The_Result_Runs_One_Fork_And_Applies` |
| `BookcaseScenarioTests.The_Proposal_Of_A_Wider_Module_Previews_Its_Result_And_Keeps_Each_Reference` | `InstanceTests.A_Preview_Measures_An_Instance_Whose_Shape_Changes` |
| `ScenarioHarnessTests.The_Lamp_Support_Meets_Each_Criterion` | `NearestTreeTests.The_Tree_Gives_The_Answer_Of_The_Loop_Over_Each_Pair`, `NearestTreeTests.Two_Rows_Of_Pieces_Need_Few_Tests`, `NearestTreeTests.The_Limit_Of_Work_Is_Above_The_Need_Of_The_Lamp` |
| `BookcaseCaseTests.One_Hundred_And_Fifty_Turns_Of_A_Module_About_Its_Hinge_Keep_Its_Box_And_Replay_The_Same` | `KernelWalkTests.The_Walk_Of_450_Steps_Fits_In_The_Stack` |
| `LampSupportCaseTests.Each_Pair_That_The_Bound_Refuses_Shares_No_Volume` | `UnionIntersectCommandTests.Touching_And_Apart_Cubes_Join_And_Share_No_Volume`, `CheckInterferenceQueryTests.A_Curved_Body_Is_Checked_On_Its_Facets_With_The_Mark_Of_A_Mesh` |
| `AgentForkTests.An_Agent_Builds_40_Commands_On_The_Shelf_And_The_Person_Accepts_Them_In_One_Step` | `AgentForkTests.An_Accept_Empties_The_Fork_And_Moves_Its_Base` |
| `AgentForkTests.The_Fork_Refuses_Undo_And_Holds_At_Most_256_Commands` | `AgentForkTests.The_Fork_Refuses_The_Command_After_The_Limit`, `AgentRouteTests.On_The_Desktop_The_Fork_Refuses_An_Unknown_Name_And_Undo` |
| `SideFilterTests.The_Filter_Gives_The_Exact_Side_Of_Each_Vertex_Of_A_Sphere` | `SideFilterTests.A_Point_On_A_Plane_Or_A_Tiny_Distance_From_It_Gets_The_Exact_Side` |
| `PairCheckWorkTests.The_Tree_Gives_The_Pair_Of_The_Loop_Over_Each_Pair_Of_Pieces` | `PairCheckWorkTests.Of_Pairs_At_One_Distance_The_Tree_Gives_The_First_Of_The_Loop_And_Each_Lower_Limit_Stops_It`, `PairCheckWorkTests.Far_Pieces_Cost_Few_Tests` |
| `CheckInterferenceQueryTests.Two_Spheres_Apart_Need_Few_Tests_And_A_Check_Stops_At_Its_Limit` | `CheckInterferenceQueryTests.The_Exact_Intersection_Counts_In_The_Work_And_One_Test_Less_Stops_The_Check` |
| `MeshCrossingsTests.The_Class_Of_Each_Pair_With_The_Bracket_Is_The_Class_Of_The_Exact_Intersection` | `MeshCrossingsTests.Two_Faces_Of_One_Plane_Are_Evidence_Only_With_A_Shared_Area_And_One_Direction`, `MeshCrossingsTests.The_Walk_Finds_The_Evidence_At_Each_Piece_Of_A_Side`, `MeshCrossingsTests.A_Mesh_Whose_Ray_Goes_Through_A_Wall_Of_The_Other_Is_Apart`, `MeshCrossingsTests.A_Mesh_Inside_A_Mesh_Whose_Rays_Each_Meet_A_Corner_Takes_The_Exact_Intersection` |
| `MeasureQueryTests.The_Distance_From_A_Sphere_To_Faces_Bodies_And_Spheres` | `MeasureQueryTests.The_Curve_Of_A_Sphere_Is_Measured_To_Faces_And_Bodies`, `MeasureQueryTests.The_Curves_Of_Two_Spheres_Are_Apart_Or_One_In_The_Other_Or_Cross` |
| `MeasureQueryTests.The_Distance_Between_A_Sphere_And_The_Side_Of_A_Cylinder_Or_A_Cone` | `MeasureQueryTests.The_Curve_Of_A_Sphere_Is_Measured_To_The_Side_Of_A_Cylinder_Or_A_Cone` |
| `MeasureQueryTests.A_Cone_Or_A_Sphere_Through_A_Plate_Gives_The_Volume_Of_The_Curve` | `MeasureQueryTests.A_Sphere_In_A_Plate_Removes_The_Volume_Of_The_Curve_Of_Its_Cap` |

## Method

Five agents replaced the tests, each in its own files. Five other agents then tried to fool the small tests: each planted faults in
the code of the app and compared the old test with the new one. Two pairs of small tests hold nearly the same rule of the search of
the nearest pieces. They stay, because each one was written for another planted fault.

Self-review: the diff was read as a whole after the five groups came together. It had one builder with no caller
(`BookcaseModuleCase.Widen`), and three comments that named removed tests. They are corrected.

## Progress

- 2026-12-24: opened on the branch `p0293-no-slow-tests`.
- 2026-12-25: another agent reviewed the whole change: 2 medium and 8 low findings. Each one is corrected, except the small margin of
  `KernelWalkTests` on Windows: it is the real limit of the app (register entry R-0106). Done at v0.634.
