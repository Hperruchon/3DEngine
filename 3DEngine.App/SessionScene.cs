using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Desktop;

// The scene of a session at the start: its orbit camera only. SessionBodies brings
// each live body of the session into it (roadmap phase R5). The desktop and the image
// test start from this one scene (TASK-0076).
internal static class SessionScene
{
    // ADR-0096: the yaw and the pitch of the camera of a new document. ADR-0222 item 2 (phase R48, TASK-0532): the
    // home view of the net of the views gives them back.
    public const double StartYawDegrees = 135.0;
    public const double StartPitchDegrees = 30.0;

    // ADR-0222 item 2: the home view: the view with perspective, at the yaw and the pitch of a new document. The host frames
    // the bodies after it.
    public static void ShowHomeView(Camera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        camera.LeaveFlat();
        (camera.YawDegrees, camera.PitchDegrees) = (StartYawDegrees, StartPitchDegrees);
    }

    public static Scene Create()
    {
        var scene = new Scene { Name = "Session" };
        // ADR-0094 (the redesign, slice k, TASK-0305): a framed part fills 45 % of the half picture, as in the render "mix",
        // so the ring and the values around it have room. ADR-0096 (slice m, TASK-0307): z is up, as in the render, and the yaw
        // of 135 degrees and the pitch of 30 degrees put the eye on the positive side of x, y and z, so the notch of ADR-0025
        // shows with three different shades.
        scene.Cameras.Add(new Camera { Name = "Orbit camera", Distance = 40, YawDegrees = StartYawDegrees, PitchDegrees = StartPitchDegrees, FrameFill = 0.45f, ZUp = true });
        return scene;
    }
}
