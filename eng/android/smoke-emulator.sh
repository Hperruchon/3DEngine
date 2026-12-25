#!/usr/bin/env bash
# Phase R14f2 (ADR-0061 item 9, TASK-0229): the smoke test of the APK on the x86-64 emulator of the runner. It installs
# the APK, starts the program, and reads the log of Android for the lines of PhoneHost. The line of the start is the
# condition: it shows that .NET, the activity of SDL and the managed main ran. The line of the first frame is a fact
# of the report only, because the emulator draws Vulkan in software, and its version of Vulkan can be below the floor of
# the program (ADR-0061 item 3). The log of the program goes to the file of the report for a person to read.
# Each wait has a limit, and a failure gives the last lines of the emulator as annotations, which a person with no
# sign-in can read; the first run of the job waited 40 minutes for a device and showed nothing.
# Phase R14f3 (ADR-0074, TASK-0233): the program starts with the extra "probe" and writes the determinism hash and its
# lines; the script writes them to the hash file, in the form of the hash file of the desktop runners, and fails
# with no hash.
# ADR-0219 (phase R46, TASK-0528): after the first frame the script checks the life cycle. The program opens the picker of
# "Import STL..." (the extra "picker"), Back cancels it, the Home key and a new start follow, and a start with CLEAR_TASK
# destroys the activity and creates a new one. After each return the engine must draw document 1 again, in the same process.
# Usage: eng/android/smoke-emulator.sh <file.apk> <report file> <log of the emulator> <hash file>
set -euo pipefail

apk="$1"
report="$2"
emulator_log="${3:-}"
hash_file="${4:-}"
adb="$ANDROID_HOME/platform-tools/adb"

fail() {
  echo "::error title=Android smoke test::$1"
  if [ -n "$emulator_log" ] && [ -f "$emulator_log" ]; then
    tail -n 12 "$emulator_log" | while IFS= read -r line; do echo "::warning title=Emulator::${line:0:300}"; done
  fi
  # Finding T158 of the codebase review of 2026-11-06 (d) (TASK-0242): each call of adb has a limit.
  timeout 30 "$adb" devices -l | while IFS= read -r line; do echo "::warning title=adb devices::${line:0:300}"; done || true
  exit 1
}

timeout 300 "$adb" wait-for-device || fail "no device came in 300 seconds"
booted=0
for _ in $(seq 1 150); do
  if [ "$(timeout 30 "$adb" shell getprop sys.boot_completed 2>/dev/null | tr -d '\r' || true)" = "1" ]; then
    booted=1
    break
  fi
  sleep 4
done
[ "$booted" = 1 ] || fail "the emulator did not complete its boot in 600 seconds"
timeout 30 "$adb" shell getprop ro.build.version.release | tr -d '\r' | sed 's/^/Android /' || true

timeout 300 "$adb" install -r "$apk" || fail "the install of the APK did not end in 300 seconds"
# Finding V105 of the codebase review of 2026-11-06 (d) (TASK-0243): the boot flag comes before the launcher shows, and a
# start in that time gave a process that ended with the code 0 and no line. The start waits until the launcher is the
# resumed activity, for 120 seconds at most.
launcher=""
for _ in $(seq 1 60); do
  launcher=$(timeout 30 "$adb" shell dumpsys activity activities 2>/dev/null | tr -d '\r' | grep -iE "(mResumedActivity|topResumedActivity).*launcher" | head -1 || true)
  [ -n "$launcher" ] && break
  sleep 2
done
echo "::notice title=Launcher::${launcher:0:200}"
# P0.283: for the runs of the branch only. The last commit of the branch takes this call away.
ADB="$adb" bash "$(dirname "$0")/picker-loop.sh" 20 front stop || echo "::error title=Picker::a run of the loop was bad"
timeout 30 "$adb" logcat -c || true
# TASK-0235: the output of the start is a public annotation; until TASK-0235 it went to /dev/null, and a start that
# failed gave no cause.
# TASK-0239: GitHub keeps 10 annotations of each level for each step. The seven lines of the start took seven notices,
# and the line of the exception of the program was lost (run 42270121672), so the start is one notice.
start=$(timeout 60 "$adb" shell am start -W -n org.threedengine.phone/org.threedengine.phone.MainActivity --ez probe true --ez picker true 2>&1 \
  | tr -d '\r' | paste -sd '|' - || true)
echo "::notice title=am start::${start:0:600}"

started=0
drawn=0
for _ in $(seq 1 60); do
  sleep 2
  timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
  grep -q "3DEngine: the session of the phone starts" "$report" && started=1
  grep -q "3DEngine: the first frame is drawn" "$report" && drawn=1
  grep -q "3DEngine: the session of the phone ended" "$report" && break
  [ "$drawn" = 1 ] && break
done
# Finding T163 of the codebase review of 2026-11-06 (e) (TASK-0251): a native crash just after the first frame came after
# the last read of the log. The script reads the log one more time, 5 seconds after the first frame.
if [ "$drawn" = 1 ]; then
  sleep 5
  timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
fi

# ADR-0219 (TASK-0528): the life cycle, after the first frame only, because the engine draws document 1 after each return.
# P0.283 (TASK-1601): a failure also gives the activity in front and the life cycle of SDL. Without them, no line of run
# 51438539407 told if the activity had stopped. GitHub shows ten warnings of a step, so each of the two is one warning.
lifecycle_fail() {
  local front sdl
  front=$(timeout 30 "$adb" shell dumpsys activity activities 2>/dev/null | tr -d '\r' | grep -iE "(mResumedActivity|topResumedActivity)" | head -1 || true)
  echo "::warning title=In front::${front:0:200}"
  sdl=$(grep -E "3DEngineSmoke: step|SDL *: (on(Pause|Stop|Start|Resume|Destroy)|surface|onWindowFocusChanged)" "$report" | tail -n 20 \
    | sed -E 's/^[0-9-]+ //; s/ +[0-9]+ +[0-9]+ [VDIWE] / /' | cut -c1-80 | paste -sd '|' - || true)
  echo "::warning title=Life cycle of SDL::$sdl"
  grep "3DEngine:" "$report" | grep -v "3DEngine: determinism-line \|3DEngine: | " | tail -n 6 \
    | while IFS= read -r line; do echo "::warning title=Last lines::${line:0:300}"; done || true
  fail "$1"
}
# Finding T215 of the codebase review of 2026-12-06 (TASK-0604): a check took the n-th line of the whole log, so a line from
# before its step could pass it. Each step of the life cycle now writes a line to the log of Android first, and each check
# reads only the lines after the line of its step.
# step <name>: the line of the next step in the log.
step_no=0
step() {
  step_no=$((step_no + 1))
  timeout 30 "$adb" shell log -t 3DEngineSmoke "step $step_no $1" || true
}
# since_step: the lines of the report after the line of the last step; before the first step, the whole report. If the log
# lost the line of the step, the whole report with a warning, as before TASK-0604.
since_step() {
  if [ "$step_no" = 0 ]; then
    cat "$report"
  elif grep -q "3DEngineSmoke: step $step_no " "$report"; then
    awk -v m="3DEngineSmoke: step $step_no " 'f { print } index($0, m) { f = 1 }' "$report"
  else
    echo "::warning title=Life cycle::the log has no line of step $step_no, so the check reads the whole log" >&2
    cat "$report"
  fi
}
# step_has <text>: true if a line after the line of the last step holds the text. The lines go through a file, because with
# pipefail a "grep -q" that ends at its first match gives the writer of a pipe SIGPIPE, and the pipe then fails (the first run
# of TASK-0604, 50505350122, failed so on a line that the log held).
step_has() {
  since_step > "$report.step"
  grep -qF -- "$1" "$report.step"
}
# wait_draw <case>: 60 seconds at most for the first line "draws document" after the line of the last step, which must name
# document 1.
wait_draw() {
  local line=""
  for _ in $(seq 1 30); do
    sleep 2
    timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
    since_step > "$report.step" 2>/dev/null
    line=$(grep -m 1 "3DEngine: the engine draws document " "$report.step" || true)
    [ -n "$line" ] && break
  done
  [ -n "$line" ] || lifecycle_fail "$1: the engine drew no frame in 60 seconds"
  case "$line" in
    *"draws document 1.") echo "::notice title=Life cycle::$1: ${line:0:200}" ;;
    *) lifecycle_fail "$1: the engine draws another document: ${line:0:200}" ;;
  esac
}
# press_home: the Home key, and 30 seconds at most for the stop of the activity. SDL pauses at the stop, not at the pause, so
# the engine ends only then. In run 47719652034 the activity had no stop 3 seconds after the Home key, the same engine drew
# on, and the next check waited for an engine that did not come (TASK-0531).
press_home() {
  local before after
  timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
  before=$(grep -c "SDL *: onStop()" "$report" || true)
  timeout 30 "$adb" shell input keyevent KEYCODE_HOME || true
  for _ in $(seq 1 15); do
    sleep 2
    timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
    after=$(grep -c "SDL *: onStop()" "$report" || true)
    [ "$after" -gt "$before" ] && return 0
  done
  lifecycle_fail "the Home key did not stop the activity in 30 seconds"
}
# stopped_after <text>: true if the activity stopped after the first line with the text.
stopped_after() {
  awk -v m="$1" 'index($0, m) { f = 1 } f && /SDL *: onStop\(\)/ { n = 1 } END { exit !n }' "$report"
}
if [ "$drawn" = 1 ]; then
  component=org.threedengine.phone/org.threedengine.phone.MainActivity
  first_pid=$(timeout 30 "$adb" shell pidof org.threedengine.phone 2>/dev/null | tr -d '\r' || true)
  wait_draw "the start"
  # ADR-0221 item 1 (TASK-0531): the window takes the scale of the display, so its units are the points of Android.
  scale=$(grep -m 1 "The scale of the user interface is " "$report" || true)
  [ -n "$scale" ] || lifecycle_fail "the log gives no scale of the user interface"
  echo "::notice title=Scale::${scale:0:300}"
  case "$scale" in
    *"the scale of the display is 1 "*) ;;
    *"The scale of the user interface is 1,"*) lifecycle_fail "the scale of the user interface is 1 on a display with another scale" ;;
  esac
  # 1 The picker: the program opened it after its first frame, and Back cancels it.
  picker=""
  for _ in $(seq 1 15); do
    picker=$(timeout 30 "$adb" shell dumpsys activity activities 2>/dev/null | tr -d '\r' \
      | grep -iE "(mResumedActivity|topResumedActivity).*documentsui" | head -1 || true)
    [ -n "$picker" ] && break
    sleep 2
  done
  [ -n "$picker" ] || lifecycle_fail "the picker of Android did not open in 30 seconds"
  # P0.283 (TASK-1601): the picker is the activity in front seconds before its window takes the keys, and Android stops the
  # program only when that window is drawn. A Back in that time is lost: the picker stays, and no engine comes (run 51438539407).
  # So Back comes after the stop.
  stopped=0
  for _ in $(seq 1 15); do
    timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
    if stopped_after "3DEngine: the first frame is drawn."; then
      stopped=1
      break
    fi
    sleep 2
  done
  [ "$stopped" = 1 ] || lifecycle_fail "the picker did not stop the activity in 30 seconds"
  step "the picker"
  timeout 30 "$adb" shell input keyevent KEYCODE_BACK || true
  wait_draw "after the picker"
  # 2 The Home key, then a start with the intent of the first start, which brings its task to the front.
  step "the Home key"
  press_home
  timeout 60 "$adb" shell am start -n "$component" > /dev/null 2>&1 || true
  wait_draw "after the Home key"
  # 3 A destroy of the activity, and a new activity in the same process (R-0088). The program keeps the keyboard of Android
  # open, and the keyboard takes each Back key (runs 47706918490 and 47707800000; B4 of the review of the phone, row R14g),
  # and the setting "Don't keep activities" did not destroy the activity (run 47708799780). So the test starts the activity
  # with the flags NEW_TASK and CLEAR_TASK: Android destroys the activity and creates a new one in the same process.
  step "the destroy"
  timeout 60 "$adb" shell am start -n "$component" -f 0x10008000 > /dev/null 2>&1 || true
  kept=0
  for _ in $(seq 1 15); do
    sleep 2
    timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
    if step_has "3DEngine: the session keeps document 1 "; then
      kept=1
      break
    fi
  done
  [ "$kept" = 1 ] || lifecycle_fail "after the destroy of the activity the session did not keep its document in 30 seconds"
  wait_draw "after the destroy"
  # Finding D5 of the codebase review of 2026-12-06: a crash a few seconds after the last draw must fail the job, so the log
  # is read again after 5 seconds, before the checks below and the checks of a crash. ADR-0219 item 3 (runs 47711192286,
  # 47712817236 and 47712828799): Android stops and destroys the old activity after it creates the new one, and each callback
  # of the old activity must leave SDL.
  sleep 5
  timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
  step_has "3DEngine: the session takes document 1 " || lifecycle_fail "after the destroy the new session did not take document 1"
  # 4 A destroy of the activity in the background (ADR-0219 item 3). The Home key pauses SDL, and the session waits for a
  # resume with no time limit. The create of the new activity resumes SDL first, so the earlier session sees its stale turn.
  step "the destroy in the background"
  press_home
  timeout 60 "$adb" shell am start -n "$component" -f 0x10008000 > /dev/null 2>&1 || true
  wait_draw "after the destroy in the background"
  sleep 5
  timeout 30 "$adb" logcat -d > "$report" 2>&1 || true
  step_has "3DEngine: an earlier session waits in the background, so the create resumes SDL for it." \
    || lifecycle_fail "after the Home key the create did not resume the earlier session"
  grep -E "3DEngine: (a newer activity|an earlier session waits)" "$report" | head -n 12 | while IFS= read -r stale; do
    echo "::notice title=Life cycle::${stale:0:200}"
  done
  if grep -q "failed to create window" "$report"; then
    lifecycle_fail "a session could not make its window: $(grep -m 1 "failed to create window" "$report" | cut -c1-300)"
  fi
  last_pid=$(timeout 30 "$adb" shell pidof org.threedengine.phone 2>/dev/null | tr -d '\r' || true)
  if [ -z "$first_pid" ] || [ "$first_pid" != "$last_pid" ]; then
    lifecycle_fail "the process changed from '$first_pid' to '$last_pid', so the test proves nothing"
  fi
  echo "::notice title=Life cycle::the picker, the Home key and two destroys of the activity kept document 1 in process $first_pid"
else
  echo "::warning title=Life cycle::the program drew no first frame, so the test of the life cycle did not run"
fi

# TASK-0239: the lines of the program, with no line of the determinism hash, which the hash file holds. The lines of
# the stack of an exception go into errors below.
grep "3DEngine:" "$report" | grep -v "3DEngine: determinism-line \|3DEngine: | " | head -8 \
  | while IFS= read -r line; do echo "::notice title=Program::${line:0:300}"; done || true
grep -E "FATAL|AndroidRuntime" "$report" | tail -n 4 | while IFS= read -r line; do echo "::warning title=Android::${line:0:300}"; done || true
echo "started=$started drawn=$drawn"
if [ "$started" != 1 ]; then
  # TASK-0235: the lines of Android about the package, its process and the runtime of .NET, as public annotations.
  # Finding 1 of the review of Codex of v0.220 (TASK-0239): each command has a limit, so a device that does not answer
  # does not hold the job. Finding 2: the last lines of the filter, which are the lines before the exit, and not the
  # first 40, because GitHub shows 10 warnings only.
  timeout 30 "$adb" shell pm list packages org.threedengine.phone 2>&1 | tr -d '\r' | while IFS= read -r line; do echo "::warning title=Package::$line"; done || true
  echo "::warning title=Process::pid $(timeout 30 "$adb" shell pidof org.threedengine.phone 2>/dev/null | tr -d '\r' || true)"
  grep -iE "threedengine|monodroid|mono-rt|DOTNET|SDL|libc  |DEBUG   |ActivityManager: (Start|Process|Kill)" "$report" \
    | tail -n 3 | while IFS= read -r line; do echo "::warning title=Android log::${line:0:300}"; done || true
  fail "the program did not write its line of the start in 120 seconds"
fi
# P0.104 (TASK-0256): in runs 42308415060, 42310351172 and 42313242154 Android destroyed the activity about one second after
# its create and created it again, and no line said why. When the activity is destroyed, the lines of Android about a
# relaunch and a change of the configuration, and the lines of each session after its start, are warnings.
if grep -q "3DEngine: the activity is destroyed" "$report"; then
  grep -E "Config changes|configChanges|[Rr]elaunch|ActivityTaskManager: .*threedengine" "$report" | head -n 4 \
    | while IFS= read -r line; do echo "::warning title=Relaunch::${line:0:300}"; done || true
  grep "3DEngine:" "$report" | grep -v "3DEngine: determinism-line \|3DEngine: | " | tail -n 5 \
    | while IFS= read -r line; do echo "::warning title=Last lines::${line:0:300}"; done || true
fi
# Finding T149 of the codebase review of 2026-11-06 (c) (TASK-0231): PhoneHost writes the line "ended" only for an
# exception, and the line of the start comes before the session, the window and the engine. An exception after the start
# passed the job. Now the line "ended", or a fatal exception of the process of the program, fails it.
# TASK-0239: the failure gives the line "ended" itself, and the first lines of the stack as errors.
if ended=$(grep -m 1 "3DEngine: the session of the phone ended" "$report"); then
  grep "3DEngine: | " "$report" | head -8 | while IFS= read -r line; do echo "::error title=Stack::${line:0:300}"; done || true
  fail "${ended:0:400}"
fi
# ADR-0079 (TASK-0247): the activity sets the hint that lets it start again in its process; a refusal of the hint is a
# failure, because a new start of the activity then ends the process with the code 0 and no line.
if grep -q "3DEngine: a new start of the activity ends the process" "$report"; then
  fail "the activity could not set the hint of a new start (ADR-0079)"
fi
if grep -A 3 "FATAL EXCEPTION" "$report" | grep -q "Process: org.threedengine.phone"; then
  fail "the process of the program ended with a fatal exception; see the lines of Android"
fi
# Finding T153 of the codebase review of 2026-11-06 (d) (TASK-0242): a native crash writes "Fatal signal" and a tombstone
# of DEBUG, and no FATAL EXCEPTION, so it passed the job.
# Finding T163 of the codebase review of 2026-11-06 (e) (TASK-0251): the line of libc names the main thread, the last 15
# characters of the package, so two of the three patterns did not match it. The patterns are the lines of
# native-crash.ere, which NativeCrashPatternTests proves with the forms of the lines that Android writes.
if signal=$(grep -m 1 -E -f <(tr -d '\r' < "$(dirname "$0")/native-crash.ere") "$report"); then
  # Finding V141 of the codebase review of 2026-11-08 (TASK-0294): run 42433201851 gave the line Cmdline only, and the log
  # of the job needs the rights of an administrator. From the first line of the crash, the lines of the tombstone that
  # match tombstone-lines.ere (the thread, the signal, the abort message and the first frames) are errors; with the line
  # of fail, 9 of the 10 errors that GitHub keeps for a step.
  first=$(grep -n -m 1 -E -f <(tr -d '\r' < "$(dirname "$0")/native-crash.ere") "$report" | cut -d: -f1)
  tail -n +"$first" "$report" | grep -E -f <(tr -d '\r' < "$(dirname "$0")/tombstone-lines.ere") | head -n 8 \
    | while IFS= read -r line; do echo "::error title=Tombstone::${line:0:300}"; done || true
  fail "the process of the program ended with a native crash: ${signal:0:300}"
fi
if [ -n "$hash_file" ]; then
  hash=$(grep -o "3DEngine: determinism [0-9a-f]\{64\}" "$report" | head -1 | cut -d' ' -f3 || true)
  [ -n "$hash" ] || fail "the program wrote no determinism hash"
  mkdir -p "$(dirname "$hash_file")"
  # Finding T157 of the codebase review of 2026-11-06 (d) (TASK-0242): with no line of the probe, grep gave 1 and the
  # shell left with no reason.
  grep -q "3DEngine: determinism-line " "$report" || fail "the program wrote the hash and no line of the probe"
  { echo "$hash"; grep -o "3DEngine: determinism-line .*" "$report" | sed 's/^3DEngine: determinism-line //' | tr -d '\r'; } > "$hash_file"
  echo "::notice title=Determinism::android-x64 gives $hash"
fi
if [ "$drawn" != 1 ]; then
  echo "::warning title=Android smoke test::the program started and drew no first frame on the emulator; see the report"
fi
