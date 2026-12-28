using Client.Core.Models;
using Client.Core.Picking;
using Client.Core.Rendering;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App;

// The draw of the scene of a session into one target (roadmap phases R3 to R6). Update
// brings the live bodies of the session into the scene (SessionBodies, ADR-0024), and
// frames them with the camera when the set of visible bodies goes from empty to not empty
// (ADR-0025 item 6, ADR-0029 item 8). Record walks the scene
// into a draw list relative to the eye, and the Vulkan layer executes the list
// (ADR-0023). The window and the image test use this one renderer, so the test draws
// what the person sees (TASK-0076).
internal sealed unsafe class SceneRenderer : IDisposable, IWindowScene
{
    // The colour of the clear: red, green and blue from 0 to 1. ADR-0078 item 1 (TASK-0246): the viewport-clear of the
    // theme of the redesign, in place of the green key of the first image tests, which read this field.
    public static readonly (float R, float G, float B) Background = (Ui.Theme.Clear.R / 255f, Ui.Theme.Clear.G / 255f, Ui.Theme.Clear.B / 255f);

    private readonly GraphicsDevice _device;
    private readonly VkRenderPass _renderPass;
    private readonly SessionBodies _bodies;
    private readonly DrawList _drawList = new();
    private readonly Dictionary<string, GpuMesh> _meshes = new(StringComparer.Ordinal);

    // ADR-0838 (row B7.12): the sun, its shadow on the parts and on the floor, and the time of a frame with it.
    private readonly SunShadow _sun;
    private readonly FrameClock _clock;

    // The direction and the force of the light. Pace says when the shadow waits on a slow card; with none it always shows.
    // Row B18.3: the colour of each part in the view « Couleurs », or null while the view is off.
    public Func<string, System.Numerics.Vector4?>? PartColours { get; set; }

    // True while the person chooses a colour: the selected part shows its true colour, and only its outline is the sign.
    public bool SelectedSolid { get; set; }

    public SunLight Light { get; set; } = SunLight.Work;

    public ShadowPace? Pace { get; set; }

    // One picture alone has no later frame that takes the edge lines of a large body, the cut of a section or the shapes of a proposal, so it makes them
    // in the update.
    public bool AllAtOnce
    {
        init
        {
            if (!value)
                return;
            _bodies.MostTrianglesAtUpload = int.MaxValue;
            _section = new SectionView { RunCut = cut => Task.FromResult(cut()) };
            _preview = new PreviewMeshes { RunPrepare = work => Task.FromResult(work()) };
        }
    }

    // The highlight of the selected body (ADR-0029 item 2).
    private readonly RenderPipeline _highlight;
    private readonly DrawListExecutor _highlighter;
    private readonly List<DrawRecord> _selected = new();
    private readonly List<DrawRecord> _others = new();

    // ADR-0109 (phase R18b, TASK-0333): the depth of the selected body, its edge lines, and its hidden edge lines.
    private readonly RenderPipeline _depth;
    private readonly DrawListExecutor _depthWriter;
    private readonly EdgePipeline _edges;
    private readonly EdgePipeline _hiddenEdges;

    // ADR-0109 item 2: the colour and the half width in pixels of the edge lines of a body, and of the selected body; the
    // dash of a hidden edge of the selected body in pixels (item 3).
    internal static readonly System.Numerics.Vector4 EdgeColour = new(0.92f, 0.95f, 1.0f, 1.0f);
    internal static readonly System.Numerics.Vector4 SelectedEdgeColour = new(1.0f, 0.55f, 0.1f, 1.0f);
    internal const float EdgeHalfWidth = 0.75f;
    internal const float SelectedEdgeHalfWidth = 1.0f;
    internal const float HiddenDash = 6f;

    // ADR-0109 item 3: the transparent fill of the selected body, the colour of the selection at alpha 0.25. ADR-0187 item 9
    // (phase R33, TASK-0470): the renderer gives it to highlight.frag; until TASK-0470 it was a constant of the shader.
    internal static readonly System.Numerics.Vector4 SelectedFill = SelectedEdgeColour with { W = 0.25f };

    // The images of the scene, each on a quad (ADR-0043, phase V1a).
    private readonly ImageRenderer _images;

    // ADR-0184 (phase R26, TASK-0447): the meshes of the section view, and the colour of the hatch of a cap: the accent of the
    // theme, the colour of a tool in use.
    private readonly SectionView _section = new();
    private readonly List<DrawRecord> _caps = new();
    // Theme.Accent is packed as Dear ImGui packs a colour: alpha, blue, green, red from the high byte.
    internal static readonly System.Numerics.Vector4 HatchColour = new(
        (Ui.Theme.Accent & 0xFF) / 255f, ((Ui.Theme.Accent >> 8) & 0xFF) / 255f, ((Ui.Theme.Accent >> 16) & 0xFF) / 255f, 1f);
    internal const float HatchHalfWidth = 0.75f;

    // ADR-0184 item 1: the plane of the section view that the window gives before each frame, or null with no section.
    public SectionCut? Section { get; set; }

    // ADR-0184 items 3 and 4: the section view, for a test.
    internal SectionView SectionMeshes => _section;

    // ADR-0186 item 2 (phase R18p, TASK-0458): the ground with the soft light of the render, the first draw after the clear.
    private readonly GroundPipeline _ground;

    // ADR-0187 item 5 (phase R25, TASK-0462): the preview of the shown proposal that the window gives before each frame, or
    // null; the meshes of its shapes; and the draws of its shapes in one frame. The new shapes are dashed lines in the amber of
    // a proposal (Theme.Amber, #ffa040), at full alpha where they are in front of the scene and at
    // PreviewHiddenAlpha behind it, so a shape inside a body still shows. Until TASK-0470 a shape had no fill.
    public PreviewDraw? ProposalPreview { get; set; }

    private readonly PreviewMeshes _preview = new();
    private readonly DrawList _previewList = new();

    // Row S8.11 (TASK-1691): the bent shape of a calculated part, in the place of the part, or null.
    public BentDrawing? Bent { get; set; }

    private readonly BentMeshes _bent = new();
    private readonly DrawList _bentList = new();
    private bool _bentShows;
    internal static readonly System.Numerics.Vector4 PreviewColour = new(
        (Ui.Theme.Amber & 0xFF) / 255f, ((Ui.Theme.Amber >> 8) & 0xFF) / 255f, ((Ui.Theme.Amber >> 16) & 0xFF) / 255f, 1f);
    internal const float PreviewHalfWidth = 1.0f;
    internal const float PreviewDash = 5f;
    internal const float PreviewHiddenAlpha = 0.45f;

    // ADR-0187 item 9 (phase R33, TASK-0470, Q6 A and Q7 A of 2026-11-25): while a preview shows, the selected body takes the
    // accent of the theme (Theme.Accent, #30eaff) for its edges and its fill, apart from the amber of a proposal. In the mode
    // "After" each new shape has a faint fill in the amber of its lines, at PreviewFillAlpha. The accent is packed as Dear
    // ImGui packs a colour: alpha, blue, green, red from the high byte.
    internal static readonly System.Numerics.Vector4 PreviewSelectedEdgeColour = new(
        (Ui.Theme.Accent & 0xFF) / 255f, ((Ui.Theme.Accent >> 8) & 0xFF) / 255f, ((Ui.Theme.Accent >> 16) & 0xFF) / 255f, 1f);
    internal static readonly System.Numerics.Vector4 PreviewSelectedFill = PreviewSelectedEdgeColour with { W = 0.25f };
    internal const float PreviewFillAlpha = 0.15f;

    // ADR-0218 item 3 (phase R43, TASK-0527): in "Both" each body that the proposal removes keeps its fill, and its edges are a
    // dotted grey line in the place of the light line of a body: dots of GoneDash pixels, at GoneHiddenAlpha behind the scene. So
    // the person sees which present body goes before Accept. The selected body keeps the colour of the selection.
    internal static readonly System.Numerics.Vector4 GoneColour = new(0.6f, 0.6f, 0.62f, 1.0f);
    internal const float GoneHalfWidth = 1.0f;
    internal const float GoneDash = 2f;
    internal const float GoneHiddenAlpha = 0.45f;
    private readonly List<DrawRecord> _gone = new();

    // ADR-0187 item 5: the shapes of the preview, for a test.
    internal PreviewMeshes PreviewMeshes => _preview;

    public SceneRenderer(GraphicsDevice device, VkRenderPass renderPass, ISessionHost host)
    {
        _device = device;
        _renderPass = renderPass;
        _sun = new SunShadow(device, renderPass);
        _clock = new FrameClock(device);
        _highlight = new RenderPipeline(device, renderPass, "mesh.vert", "highlight.frag", highlight: true);
        _highlighter = new DrawListExecutor(device, _highlight);
        // ADR-0187 item 9 (TASK-0470): the depth pipeline writes no colour, so it takes mesh.frag, which reads no tint.
        _depth = new RenderPipeline(device, renderPass, "mesh.vert", "mesh.frag", depthOnly: true);
        _depthWriter = new DrawListExecutor(device, _depth);
        _edges = new EdgePipeline(device, renderPass, hidden: false);
        _hiddenEdges = new EdgePipeline(device, renderPass, hidden: true);
        _images = new ImageRenderer(device, renderPass);
        _ground = new GroundPipeline(device, renderPass);
        _bodies = new SessionBodies(host);
    }

    // Each live body with its kind, its name and its visibility, for the panel of the user
    // interface (ADR-0027 item 7, ADR-0029 item 7).
    public IReadOnlyList<LiveBody> LiveBodies => _bodies.Live;

    // Phase R35 (TASK-0505): true when the mesh of the body draws its edge lines, so the measure of the phone draws its frames
    // after the search of the thread pool is complete.
    internal bool HasEdgeLines(Guid body) => _meshes.TryGetValue(body.ToString(), out var mesh) && mesh.EdgeVertexCount > 0;

    // The triangles of each live body for a pick (ADR-0029 item 1). ADR-0101 item 2: while a focus lasts, a pick finds the
    // body of the focus only.
    public IEnumerable<PickBody> PickBodies
        => Focus is { } focus ? _bodies.PickBodies.Select(body => body.Id == focus ? body : body with { Visible = false }) : _bodies.PickBodies;

    // ADR-0101 item 2 (phase R17b, TASK-0315): the body of the focus, or null. This is the one place of the rule: while a focus
    // lasts, the renderer draws the body of the focus only, a pick finds it only, and the dimensions take its box only. The
    // visibility of each body, the box of the far plane and the camera do not change.
    public Guid? Focus { get; set; }

    // ADR-0101 item 2: a draw list that keeps the draws of the mesh of the focus only.
    private sealed class FocusList(DrawList list, string meshId) : IDrawList
    {
        public void Add(string mesh, System.Numerics.Matrix4x4 modelView)
        {
            if (mesh == meshId)
                list.Add(mesh, modelView);
        }
    }

    // ADR-0029 item 8 (decision KD6 of the owner): the camera frames the visible bodies only
    // when their set goes from empty to not empty, so a later change of a body, a rename or a
    // hide, does not move the camera. Until TASK-0086 the camera framed each change.
    public static bool ShouldFrame(int visibleBefore, int visibleAfter) => visibleBefore == 0 && visibleAfter > 0;

    // ADR-0038 items 2 and 7: the pivot of the gizmo of a body, and the preview of its drag.
    public (double X, double Y, double Z)? Pivot(Guid bodyId) => _bodies.Pivot(bodyId);

    public void Preview(Guid bodyId, System.Numerics.Vector3 offset) => _bodies.Preview(bodyId, offset);

    // ADR-0199 items 3 and 5 (phase R23, TASK-0497): the placement of a body for the frame of the turn handle, and the preview of a
    // drag of the handle.
    public Design.Contracts.BodyPlacement PlacementOf(Guid bodyId) => _bodies.PlacementOf(bodyId);

    public void PreviewTurn(Guid bodyId, (double X, double Y, double Z) pivot, (double W, double X, double Y, double Z)? turn)
        => _bodies.PreviewTurn(bodyId, pivot, turn);

    // Row B5.7: the drawing of a box and of all that its joints hold at the angle of « Pencher la boîte ». Null gives each drawing back.
    public void PreviewTilt(WindowDispatch.Tilt? tilt, IEnumerable<Design.Contracts.Joints.JointRecord>? joints)
    {
        if (tilt is null && _tilted is null)
            return;
        var live = joints?.ToList() ?? [];
        foreach (var body in _tilted ?? [])
            PreviewTurn(body, default, null);
        _tilted = tilt is null ? null : TurnHandle.Subtree(live, tilt.Box).ToList();
        var lid = tilt is null ? [] : TurnHandle.Subtree(live, tilt.Lid).ToHashSet();
        foreach (var body in _tilted ?? [])
            _bodies.PreviewTurn(body, tilt!.Pivot, tilt.Turn, lid.Contains(body) ? tilt.Shift : default);
    }

    private List<Guid>? _tilted;

    // Row S3.8: the drawing of the parts that a motion plays. Null gives each drawing back.
    public void PreviewMotion(IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, System.Numerics.Vector3 Shift)>? poses)
    {
        foreach (var body in _posed.Where(body => poses?.ContainsKey(body) != true))
            PreviewTurn(body, default, null);
        _posed = [.. poses?.Keys ?? []];
        foreach (var body in _posed)
        {
            var (turn, shift) = poses![body];
            _bodies.PreviewTurn(body, default, (turn.W, turn.X, turn.Y, turn.Z), shift);
        }
    }

    private List<Guid> _posed = [];

    // The box around the live bodies that the scene holds, or null.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds => _bodies.Bounds;

    // Finding V197 (TASK-0410): the box of the bodies that a sheet draws.
    public SheetPlacement.Box? SheetBox => _bodies.SheetBox;

    // ADR-0056 items 3 and 6 (phase R13): the boxes of the dimension overlay, kept until a change (V81).
    // ADR-0101 item 2: while a focus lasts, the box of the body of the focus only.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Union(bool hiddenToo)
        => Focus is { } focus ? _bodies.BoxOf(focus) : _bodies.Union(hiddenToo);

    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId) => _bodies.BoxOf(bodyId);

    // The box of what one picture shows: the visible bodies or the focus, the shapes of the proposal and the images.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Drawn(IReadOnlyList<ImageQuad>? images)
    {
        var shapes = ProposalPreview is null ? null : _preview.Bounds;
        return SceneBox(shapes is { } drawn ? Client.Core.Measuring.Dimensions.Union(Union(false) is { } known ? [known, drawn] : [drawn]) : Union(false), images);
    }

    // V248 (TASK-0593): the gaps of the selected body, with each hidden body while "Hidden too" is on.
    public (bool Board, IReadOnlyList<Client.Core.Measuring.Gaps.Gap>? Gaps) GapsOf(
        Guid selected, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, bool hiddenToo)
        => _bodies.GapsOf(selected, box, hiddenToo);

    // V109 (TASK-0243): the geometry key of the mesh of a live body, or null.
    public Guid? KeyOf(Guid bodyId) => _bodies.KeyOf(bodyId);

    // V87 (TASK-0191): the box of a body with no offset of a preview.
    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? RestBoxOf(Guid bodyId) => _bodies.RestBoxOf(bodyId);

    // Brings each change of the live bodies into the scene. When the first visible body
    // comes, the camera frames the visible bodies for the aspect of the target. Register
    // entry R-0051 (TASK-0179): at each change the far plane follows the box of the visible
    // bodies, so a model larger than the default far plane shows whole.
    // Finding V78 of the codebase review of 2026-11-05 (TASK-0181): the far plane follows the eye too, so the host calls
    // this in each frame and the far plane is set in each frame, from the kept box (V81), also with no change of a body.
    // Finding V86 of the codebase review of 2026-11-05 (b) (TASK-0191): the box holds each live image too, so an image
    // larger than the default far plane, also with no body, shows whole.
    public void Update(Scene scene, Camera camera, float aspect, IReadOnlyList<ImageQuad>? images = null)
    {
        var before = _bodies.VisibleCount;
        var changed = _bodies.Apply(scene, _meshes, _device);
        // ADR-0184 items 3 and 4: the cut of each body for the plane of the section, after the meshes of this frame.
        _section.Follow(Section, Section is null ? [] : _bodies.SectionBodies, _bodies.Bounds, _meshes, _device);
        // ADR-0187 item 5: the shapes of the preview, after the meshes of this frame. The far plane holds them too, so a new
        // shape far from the bodies shows whole; the camera does not frame them.
        _preview.Follow(ProposalPreview?.Card, _meshes, _device);
        _bent.Follow(Bent, _meshes, _device);
        var bodies = ProposalPreview is { Mode: not PreviewMode.Before } && _preview.Bounds is { } shapes
            ? Client.Core.Measuring.Dimensions.Union(_bodies.Bounds is { } known ? [known, shapes] : [shapes])
            : _bodies.Bounds;
        if (SceneBox(bodies, images) is not { } box)
            return;

        // Frame keeps the distance at half the far plane, so the far plane of the box comes before the frame, and again
        // after it, from the new eye.
        camera.FarPlane = camera.FarPlaneFor(box.Min, box.Max);
        if (changed && ShouldFrame(before, _bodies.VisibleCount))
        {
            if (!camera.Frame(box.Min, box.Max, aspect))
                Console.WriteLine($"[WARN] The bodies do not fit between the near plane ({camera.NearPlane}) and the far plane ({camera.FarPlane}) of the camera, so a part of them is not drawn.");
            camera.FarPlane = camera.FarPlaneFor(box.Min, box.Max);
        }
    }

    // V86 (TASK-0191): the box of the bodies and of the four corners of each image quad, or null when both are absent.
    internal static ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? SceneBox(
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? bodies, IReadOnlyList<ImageQuad>? images)
    {
        var box = bodies;
        foreach (var quad in images ?? [])
        {
            var (o, r, u) = (quad.Origin, quad.Right, quad.Up);
            foreach (var corner in new (double X, double Y, double Z)[] { o, (o.X + r.X, o.Y + r.Y, o.Z + r.Z), (o.X + u.X, o.Y + u.Y, o.Z + u.Z), (o.X + r.X + u.X, o.Y + r.Y + u.Y, o.Z + r.Z + u.Z) })
                box = box is { } known
                    ? ((Math.Min(known.Min.X, corner.X), Math.Min(known.Min.Y, corner.Y), Math.Min(known.Min.Z, corner.Z)),
                       (Math.Max(known.Max.X, corner.X), Math.Max(known.Max.Y, corner.Y), Math.Max(known.Max.Z, corner.Z)))
                    : (corner, corner);
        }

        return box;
    }

    // ADR-0043 item 4: uploads an image under its identifier, one time. The caller uploads outside
    // a frame.
    public void Upload(string imageId, uint width, uint height, ReadOnlySpan<byte> rgba) => _images.Upload(imageId, width, height, rgba);

    // Records the render pass of one frame: the clear, then each draw of the scene, then each image
    // on its quad (ADR-0043 item 3), then the overlay, for example the user interface (ADR-0027
    // item 3), in the same render pass.
    // ADR-0109 items 2 and 3 (phase R18b, TASK-0333): each body but the selected one draws opaque, then the images, then
    // the edge lines of those bodies. The selected body draws last: its depth, its transparent fill (the highlight), its
    // hidden edges dashed, and its visible edges, each in the colour of the selection. So a body behind the selected body
    // shows through it.
    public void Record(VkCommandBuffer commandBuffer, VkFramebuffer framebuffer, VkExtent2D extent, Scene scene, Camera camera, Action<VkCommandBuffer>? overlay = null, Guid? selected = null, IReadOnlyList<ImageQuad>? images = null)
    {
        _drawList.Clear();
        SceneWalker.Fill(scene, camera, Focus is { } focus ? new FocusList(_drawList, focus.ToString()) : _drawList);

        var projection = camera.Projection((float)extent.width / extent.height);
        Sort(selected);
        _bentList.Clear();
        if (_bentShows)
            SceneWalker.Fill(_bent.Scene, camera, _bentList);
        // ADR-0838: the depths that the sun sees, before the pass of the picture. With no visible body nothing has a light.
        var time = _clock.Start(commandBuffer);
        var share = Pace?.Share(State(projection), time, _clock.CanMeasure) ?? 1;
        var box = Focus is { } alone ? _bodies.BoxOf(alone) : _bodies.Bounds;
        var light = box is { } lit ? Light.Fit(lit, camera, share) : default;
        if (light.Values.Sun.W > 0)
            _sun.Cast(commandBuffer, light.Values, _meshes, _others, _gone, _caps, _selected, _bentList.Records);
        else
            _sun.Cast(commandBuffer, light.Values, _meshes);

        // The colour, and the depth of the far plane of the reversed projection.
        VkClearValue* clearValues = stackalloc VkClearValue[2];
        clearValues[0] = new VkClearValue { color = new VkClearColorValue(Background.R, Background.G, Background.B, 1.0f) };
        clearValues[1] = new VkClearValue { depthStencil = new VkClearDepthStencilValue(DepthBuffer.ClearDepth, 0) };

        VkRenderPassBeginInfo renderPassInfo = new()
        {
            renderPass = _renderPass,
            framebuffer = framebuffer,
            renderArea = new VkRect2D
            {
                offset = new VkOffset2D(0, 0),
                extent = extent
            },
            clearValueCount = 2,
            pClearValues = clearValues
        };

        _device.DeviceApi.vkCmdBeginRenderPass(commandBuffer, &renderPassInfo, VkSubpassContents.Inline);

        // ADR-0186 item 2: the ground first, so each draw below lies over its light. Until TASK-0458 the clear was the ground.
        _ground.Execute(commandBuffer, extent, Ui.Theme.GroundVector(Ui.Theme.GroundMiddle), Ui.Theme.GroundVector(Ui.Theme.GroundCorner));
        // ADR-0838: the floor over the ground, when the eye is over it. A part draws over it, so it needs no depth.
        if (box is { } parts && camera.Eye().Z > parts.Min.Z)
        {
            // The far plane stands just behind the parts and would cut the floor in a hard line, so the floor has one depth.
            var open = projection with { M13 = projection.M14 / 2, M23 = projection.M24 / 2, M33 = projection.M34 / 2, M43 = projection.M44 / 2 };
            _sun.DrawFloor(commandBuffer, extent, open, light.Centre, light.Right, light.Up);
        }

        _sun.DrawParts(commandBuffer, extent, _others, _meshes, projection);
        _sun.DrawParts(commandBuffer, extent, _gone, _meshes, projection);
        // ADR-0184 item 5: each cap is opaque with the shading of a body, also the cap of the selected body, and its hatch is in
        // the accent colour.
        _sun.DrawParts(commandBuffer, extent, _caps, _meshes, projection);
        _sun.DrawParts(commandBuffer, extent, _bentList.Records, _meshes, projection);
        foreach (var (mesh, colour) in _bentList.Records.Count > 0 ? BentMeshes.Fills : [])
            _highlighter.Execute(commandBuffer, extent, [.. _bentList.Records.Where(record => record.MeshId == mesh)], _meshes, projection, colour);
        if (images is { Count: > 0 })
            _images.Record(commandBuffer, extent, images.Select(quad => (quad.ImageId, quad.ModelView(camera))), projection);
        _edges.Execute(commandBuffer, extent, _others, _meshes, projection, EdgeColour, EdgeHalfWidth, 0f);
        _edges.Execute(commandBuffer, extent, _caps, _meshes, projection, HatchColour, HatchHalfWidth, 0f);
        if (_gone.Count > 0)
        {
            _hiddenEdges.Execute(commandBuffer, extent, _gone, _meshes, projection, GoneColour with { W = GoneHiddenAlpha }, GoneHalfWidth, GoneDash);
            _edges.Execute(commandBuffer, extent, _gone, _meshes, projection, GoneColour, GoneHalfWidth, GoneDash);
        }

        if (_selected.Count > 0)
        {
            // ADR-0187 item 9 (TASK-0470): while a preview shows, the colour of the selection is the accent.
            var (edge, fill) = ProposalPreview is null ? (SelectedEdgeColour, SelectedFill) : (PreviewSelectedEdgeColour, PreviewSelectedFill);
            if (SelectedSolid)
            {
                _sun.DrawParts(commandBuffer, extent, _selected, _meshes, projection);
            }
            else
            {
                _depthWriter.Execute(commandBuffer, extent, _selected, _meshes, projection);
                _highlighter.Execute(commandBuffer, extent, _selected, _meshes, projection, fill);
                _hiddenEdges.Execute(commandBuffer, extent, _selected, _meshes, projection, edge, SelectedEdgeHalfWidth, HiddenDash);
            }

            _edges.Execute(commandBuffer, extent, _selected, _meshes, projection, edge, SelectedEdgeHalfWidth, 0f);
        }

        // ADR-0187 item 5: the new shapes of the preview last, over each body, in dashed amber lines: behind the scene at a lower
        // alpha, then in front of it. While a focus lasts, only the shape of the body of the focus (ADR-0101 item 2).
        if (ProposalPreview is { Mode: not PreviewMode.Before } && _preview.Scene.Entities.Count > 0)
        {
            _previewList.Clear();
            SceneWalker.Fill(_preview.Scene, camera, Focus is { } shapeFocus ? new FocusList(_previewList, PreviewMeshes.MeshId(shapeFocus)) : _previewList);
            _hiddenEdges.Execute(commandBuffer, extent, _previewList.Records, _meshes, projection, PreviewColour with { W = PreviewHiddenAlpha }, PreviewHalfWidth, PreviewDash);
            _edges.Execute(commandBuffer, extent, _previewList.Records, _meshes, projection, PreviewColour, PreviewHalfWidth, PreviewDash);
            // ADR-0187 item 9 (TASK-0470): in "After" a faint amber fill, after the lines: the depth of each shape, then one tint
            // of each pixel where a shape is nearest. The fill has the colour of the lines, so a pixel of a line keeps its colour.
            if (ProposalPreview.Mode == PreviewMode.After)
            {
                _depthWriter.Execute(commandBuffer, extent, _previewList.Records, _meshes, projection);
                _highlighter.Execute(commandBuffer, extent, _previewList.Records, _meshes, projection, PreviewColour with { W = PreviewFillAlpha });
            }
        }

        overlay?.Invoke(commandBuffer);
        _device.DeviceApi.vkCmdEndRenderPass(commandBuffer);
        _clock.Stop(commandBuffer, share > 0);
    }

    // Puts each draw of the frame in the list of its look.
    private void Sort(Guid? selected)
    {
        _selected.Clear();
        _others.Clear();
        _caps.Clear();
        _gone.Clear();
        var selectedMesh = selected?.ToString();
        // ADR-0187 item 4: in the mode "After" each body that the proposal removes or gives a new solid does not draw.
        var replaced = ProposalPreview is { Mode: PreviewMode.After } after ? after.Card.Replaced : null;
        // ADR-0218 item 3 (TASK-0527): in the mode "Both" each body that the proposal removes has a dotted grey outline.
        var going = ProposalPreview is { Mode: PreviewMode.Both, Card.Bodies.Removed: { Count: > 0 } removed }
            ? removed.Select(body => body.Handle.Id.ToString()).ToHashSet(StringComparer.Ordinal)
            : null;
        var bent = _bent.Body?.ToString();
        _bentShows = false;
        foreach (var drawn in _drawList.Records)
        {
            // Row B18.2: the colour of the part, also on its kept part and its cap.
            var record = drawn with { Fill = PartColours is { } view ? view(drawn.MeshId) : _bodies.Fill(drawn.MeshId) };
            // Row S8.11: the bent shape takes the place of its part. A part that is hidden has no record, and its bent shape does not show either.
            if (record.MeshId == bent)
            {
                _bentShows = true;
                continue;
            }

            if (replaced is { Count: > 0 } && Guid.TryParse(record.MeshId, out var gone) && replaced.Contains(gone))
                continue;
            var list = record.MeshId == selectedMesh ? _selected : going is not null && going.Contains(record.MeshId) ? _gone : _others;
            // ADR-0184 item 4: while a section lasts, a cut body draws its kept part in the place of its mesh, and its cap with
            // the same model-view matrix; a body on the side that goes draws nothing.
            if (Section is not null && Guid.TryParse(record.MeshId, out var body) && _section.Draws(body) is { } cut)
            {
                if (cut.Kept is { } kept)
                    list.Add(record with { MeshId = kept });
                if (cut.Cap is { } cap)
                    _caps.Add(record with { MeshId = cap });
                continue;
            }

            list.Add(record);
        }
    }

    // A number that changes when the view or a part moves.
    private int State(System.Numerics.Matrix4x4 projection)
    {
        var state = new HashCode();
        state.Add(projection);
        foreach (var record in _drawList.Records)
            state.Add(record);
        state.Add(_bent.Version);
        return state.ToHashCode();
    }

    // Before TASK-0027 the host released nothing, and the process exit freed each
    // Vulkan object. The validation layer now also checks the teardown.
    public void Dispose()
    {
        // The GPU must be idle before a pipeline or a buffer goes.
        _bodies.Dispose();
        // Finding V145 of the codebase review of 2026-11-08 (b) (TASK-0303): on a lost device the wait fails, and the objects
        // go in each case, as Vulkan permits after a loss (E192). Until TASK-0303 the wait threw, and the renderer of the
        // interface, the context of ImGui and the device stayed.
        try
        {
            _device.WaitIdle();
        }
        catch (VkException exception) when (exception.Result == VkResult.ErrorDeviceLost)
        {
        }
        foreach (var mesh in _meshes.Values)
            mesh.Dispose();
        _meshes.Clear();
        _sun.Dispose();
        _clock.Dispose();
        _highlight.Dispose();
        _depth.Dispose();
        _edges.Dispose();
        _hiddenEdges.Dispose();
        _images.Dispose();
        _ground.Dispose();
    }
}
