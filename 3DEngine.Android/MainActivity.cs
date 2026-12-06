using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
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
        base.OnCreate(savedInstanceState);

        // ADR-0079 item 1 (TASK-0247): SDLActivity loaded SDL in base.OnCreate, so the hint can be set now; a later create of
        // the activity in this process then goes on, where SDL ended the process with the code 0 (run 42289169473).
        PhoneHost.AllowNewStart();
    }

    public override void OnConfigurationChanged(Configuration newConfig)
    {
        Console.Error.WriteLine($"3DEngine: the configuration of the activity changed: {newConfig}.");
        base.OnConfigurationChanged(newConfig);
    }

    protected override void OnDestroy()
    {
        // Finding V124 of the codebase review of 2026-11-07 (TASK-0265): the line names a change of the configuration that
        // destroys the activity, so the next run of the emulator names the cause of a new create.
        Console.Error.WriteLine($"3DEngine: the activity is destroyed (a change of the configuration: {IsChangingConfigurations}, 0x{(int)ChangingConfigurations:x}).");
        // ADR-0219 item 3 (phase R46, TASK-0528): with NEW_TASK and CLEAR_TASK, Android creates the new activity before it
        // destroys the old one. The onDestroy of SDL 3.5.0 then queues a destroy for the events of SDL, which the new session
        // reads at its window, and destroys the mutexes and the semaphore that the create of the new activity made. In run
        // 47711192286 the window of the new session failed with "Android activity has been destroyed". SDL belongs to the
        // newest activity, so the destroy of a stale activity skips that work: onDestroy of SDL does only the destroy of the
        // activity while mBrokenLibraries is true. The flag is static, and each method of SDLActivity that reads it runs on the
    // main thread of Android, as this one does.
        if (_turn != 0 && !SessionTurns.Phone.IsLast(_turn))
        {
            Console.Error.WriteLine("3DEngine: a newer activity holds SDL, so this destroy leaves the events of SDL.");
            var broken = MBrokenLibraries;
            MBrokenLibraries = true;
            try
            {
                base.OnDestroy();
            }
            finally
            {
                MBrokenLibraries = broken;
            }

            return;
        }

        base.OnDestroy();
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
}
