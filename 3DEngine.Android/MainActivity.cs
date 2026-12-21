using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Org.Libsdl.App;
using ThreeDEngine.Desktop;

namespace ThreeDEngine.Android;

// Phase R14e2 (ADR-0061 item 9, TASK-0226): the activity of the program. SDLActivity of ppy.SDL3-CS loads the native
// SDL and runs Main on its own thread, the main thread of SDL, as Program.Main runs the desktop. The activity keeps
// itself through a change of the screen, so a rotation gives a resize of the window and not a new activity.
// Phase R14e3 (ADR-0073 item 4, TASK-0227): the screen stays in portrait until the slice of the pre-rotation, because
// the swapchain takes the transform of the surface and the renderer does not turn its picture yet.
// Phase R14f3 (ADR-0074, TASK-0233): a fixed name of the activity, so that the pipeline starts it with the extra "probe".
// ADR-0079 (TASK-0247): the activity may start again in its process, and it names the weight of the font and the
// grammatical gender as changes that it takes itself.
[Activity(Name = "org.threedengine.phone.MainActivity", Label = "3DEngine", MainLauncher = true, Exported = true, ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation
        | ConfigChanges.UiMode | ConfigChanges.Density | ConfigChanges.FontScale | ConfigChanges.Locale
        | ConfigChanges.LayoutDirection | ConfigChanges.ColorMode | ConfigChanges.Touchscreen | ConfigChanges.Mcc
        | ConfigChanges.Mnc | ConfigChanges.FontWeightAdjustment | ConfigChanges.GrammaticalGender)]
public sealed class MainActivity : SDLActivity
{
    protected override string[] GetLibraries() => ["SDL3"];

    // Finding V105 of the codebase review of 2026-11-06 (d) (TASK-0243): on a freshly booted emulator the process ended
    // with the code 0 and no line, which a new start of the activity explains: SDL ends the process when an activity
    // starts again in it. Each create, change of the configuration and destroy writes a line, so that the next failure
    // names its cause; the configuration changes above hold each change that the emulator gave no line for.
    // ADR-0079 item 4 (TASK-0255): the turn of this create of the activity, for its session.
    private int _turn;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        _turn = SessionTurns.Phone.Begin();
        Console.Error.WriteLine($"3DEngine: the activity is created{(savedInstanceState is null ? string.Empty : ", with a saved state")}.");
        // ADR-0219 item 3 (phase R46, TASK-0528): a session that SDL paused in the background waits for a resume with no time
        // limit (BlockOnPause in PhoneHost), and the create of SDL below starts a new thread and sends no resume. The callbacks
        // of this activity, now stale, leave SDL, so no destroy wakes the session either. So the create resumes SDL first, and
        // the session sees its stale turn, keeps its document and gives up the window. The resume comes before base.OnCreate,
        // because nativeSetupJNI there makes a new semaphore for the events of the life cycle, and the session waits on the old one.
        if (MSDLThread is not null && NativeState.Paused!.Equals(MCurrentNativeState))
        {
            Console.Error.WriteLine("3DEngine: an earlier session waits in the background, so the create resumes SDL for it.");
            NativeResume();
        }

        base.OnCreate(savedInstanceState);

        // ADR-0079 item 1 (TASK-0247): SDLActivity loaded SDL in base.OnCreate, so the hint can be set now; a later create of
        // the activity in this process then goes on, where SDL ended the process with the code 0 (run 42289169473).
        PhoneHost.AllowNewStart();
        // ADR-0205 item 9 (phase R34, TASK-0508): the shown name of a content address of the picker, from its provider.
        StlOpening.ContentName = ShownName;
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        Console.Error.WriteLine($"3DEngine: the configuration of the activity changed: {newConfig}.");
        base.OnConfigurationChanged(newConfig);
    }

    // ADR-0219 item 3 (phase R46, TASK-0528): SDL 3.5.0 keeps the state of its life cycle in statics of SDLActivity, and SDL
    // belongs to the newest activity. With NEW_TASK and CLEAR_TASK, Android creates the new activity before it stops and
    // destroys the old one. In run 47711192286 the onDestroy of the old activity broke the events of the new session. In run
    // 47712817236 the onStop of the old activity paused SDL after the new session started, and in run 47712828799 the
    // surfaceDestroyed of the old surface did the same. A session that SDL pauses waits for a resume (BlockOnPause in
    // PhoneHost), and no resume came. So each callback of a stale activity and of its surface leaves SDL.
    private bool IsStale => _turn != 0 && !SessionTurns.Phone.IsLast(_turn);

    // True, with a line for the test of the emulator, when a newer activity holds SDL.
    private bool LeavesSdl(string callback)
    {
        if (!IsStale)
            return false;

        Console.Error.WriteLine($"3DEngine: a newer activity holds SDL, so the {callback} of this activity leaves SDL.");
        return true;
    }

    // The callback of SDLActivity of a stale activity runs while mBrokenLibraries is true, so SDLActivity skips its native
    // work. pauseNativeThread and resumeNativeThread set the next state before they read the flag, so the state comes back
    // with the flag. The statics are safe here: each method of SDLActivity that reads or writes them runs on the main thread
    // of Android, as these callbacks do.
    private void ForSdl(string callback, Action call)
    {
        if (!LeavesSdl(callback))
        {
            call();
            return;
        }

        var broken = MBrokenLibraries;
        var next = MNextNativeState;
        var resumed = MIsResumedCalled;
        MBrokenLibraries = true;
        try
        {
            call();
        }
        finally
        {
            MBrokenLibraries = broken;
            MNextNativeState = next;
            MIsResumedCalled = resumed;
        }
    }

    protected override void OnStart() => ForSdl("start", base.OnStart);

    protected override void OnResume() => ForSdl("resume", base.OnResume);

    // ADR-0205 item 11 (phase R34, TASK-0508): the document goes to its origin before SDL pauses the session.
    protected override void OnPause()
    {
        PhoneHost.WriteAtPause();
        ForSdl("pause", base.OnPause);
    }

    protected override void OnStop() => ForSdl("stop", base.OnStop);

    public override void OnWindowFocusChanged(bool hasFocus) => ForSdl("change of the focus", () => base.OnWindowFocusChanged(hasFocus));

    protected override void OnDestroy()
    {
        // Finding V124 of the codebase review of 2026-11-07 (TASK-0265): the line names a change of the configuration that
        // destroys the activity, so the next run of the emulator names the cause of a new create.
        Console.Error.WriteLine($"3DEngine: the activity is destroyed (a change of the configuration: {IsChangingConfigurations}, 0x{(int)ChangingConfigurations:x}).");
        ForSdl("destroy", base.OnDestroy);
    }

    // The surface of SDL calls the statics of SDLActivity directly and reads no flag, so the surface of a stale activity skips
    // the work of SDL. The engine of a stale session ends at its next frame (PhoneHost), so no session draws on this surface then.
    protected override SDLSurface? CreateSDLSurface(Context? context) => new ActivitySurface(context, this);

    private sealed class ActivitySurface : SDLSurface
    {
        private readonly MainActivity _activity;

        public ActivitySurface(Context? context, MainActivity activity)
            : base(context)
        {
            _activity = activity;
        }

        public override void SurfaceCreated(ISurfaceHolder? holder)
        {
            if (!_activity.LeavesSdl("new surface"))
                base.SurfaceCreated(holder);
        }

        public override void SurfaceChanged(ISurfaceHolder? holder, Format format, int width, int height)
        {
            if (!_activity.LeavesSdl("change of the surface"))
                base.SurfaceChanged(holder, format, width, height);
        }

        public override void SurfaceDestroyed(ISurfaceHolder? holder)
        {
            if (!_activity.LeavesSdl("lost surface"))
                base.SurfaceDestroyed(holder);
        }
    }

    // The extra "probe" runs the probe of the determinism hash before the session (ADR-0074 item 3). Phase R35 (TASK-0505):
    // the extra "measure" writes the frame times and the time of the upload of a large mesh to the log. ADR-0219 item 4
    // (phase R46, TASK-0528): the extra "picker" opens the picker of "Import STL..." after the first frame, as a tap does, so
    // that the test of the emulator can return from the picker.
    // Finding V141 of the codebase review of 2026-11-08 (TASK-0294, ADR-0079 item 5): when a main function returns,
    // SDLMain.run sets mSDLThread to null and finishes mSingleton, which is the newest activity, not the activity of this
    // main. In run 42433201851 the stale session of the first activity returned, SDL finished the second activity, its
    // destroy did not wait for the thread of its session, and the process crashed. So the main function of a stale
    // session waits and does not return. The cause is inferred (ADR-0079 item 5). Finding V143 of the codebase review of
    // 2026-11-08 (b) (TASK-0303): the check of the turn and the return are not one step, so a create between them can still
    // finish the new activity; the window is short, and no run showed it.
    protected override void Main()
    {
        PhoneHost.Run(Intent?.GetBooleanExtra("probe", false) ?? false, _turn, Intent?.GetBooleanExtra("measure", false) ?? false,
            Intent?.GetBooleanExtra("picker", false) ?? false);
        if (_turn != 0 && !SessionTurns.Phone.IsLast(_turn))
        {
            Console.Error.WriteLine("3DEngine: the main function of this stale session waits, so SDL keeps the newest activity.");
            Thread.Sleep(Timeout.Infinite);
        }
    }

    // ADR-0205 item 9: the column "_display_name" of the address, or null when the provider gives none or refuses the query.
    private static string? ShownName(string address)
    {
        try
        {
            using var cursor = Application.Context.ContentResolver?.Query(global::Android.Net.Uri.Parse(address)!, [global::Android.Provider.IOpenableColumns.DisplayName], null, null, null);
            return cursor is not null && cursor.MoveToFirst() ? cursor.GetString(0) : null;
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            Console.Error.WriteLine($"3DEngine: the name of {address} is not known: {ex.Message}");
            return null;
        }
    }
}
