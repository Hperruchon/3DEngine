#!/usr/bin/env bash
# Row P0.283 (TASK-1601): why the smoke test failed one time with "after the picker: the engine drew no frame in 60 seconds"
# (run 51438539407, attempt 1). Each run starts the program, which opens the picker of Android after its first frame, and Back
# cancels the picker.
#   front  Back comes when the picker is the activity in front.
#   stop   Back comes after the stop of the activity of the program.
# The result of a run is one of these:
#   new    a new engine draws document 1.
#   lost   the picker is still in front 20 seconds after Back, and a second Back gives the new engine: Android lost the first key.
#   same   the activity had no stop, and it is in front again with its first engine.
#   bad    each other result.
# The exit code is 1 for a "bad", and for a "lost" or a "same" in the mode "stop".
# Usage: eng/android/picker-loop.sh <runs> <front|stop>...   (the phone or the emulator on adb, the APK installed)
set -uo pipefail

adb="${ADB:-adb}"
package=org.threedengine.phone
log="${TMPDIR:-/tmp}/picker-loop.txt"
runs="$1"; shift
failed=0

shot() { timeout 30 "$adb" logcat -d 2>/dev/null | tr -d '\r' > "$log"; }
# until_text <seconds> <extended expression>: true when a line of the log has the text in that time.
until_text() {
  local end=$((SECONDS + $1))
  while [ "$SECONDS" -lt "$end" ]; do
    shot
    grep -qE "$2" "$log" && return 0
    sleep 0.3
  done
  return 1
}
# in_front <text>: true when the activity in front has the text.
in_front() { timeout 30 "$adb" shell dumpsys activity activities 2>/dev/null | grep -iE "(mResumedActivity|topResumedActivity)" | grep -i "$1" > "$log.front"; }
until_picker() {
  local end=$((SECONDS + 30))
  while [ "$SECONDS" -lt "$end" ]; do in_front documentsui && return 0; done
  return 1
}
# The picker is an activity in the task of the program, so a picker that stays would come back at the next start.
end_all() {
  local name
  for name in "$package" com.google.android.documentsui com.android.documentsui; do timeout 30 "$adb" shell am force-stop "$name"; done
}
# back <mark>: the mark and Back in one call, then the window with the focus.
back() { timeout 30 "$adb" shell "log -t PickerLoop '$1'; input keyevent KEYCODE_BACK; log -t PickerLoop \"\$(dumpsys window | grep -m 1 mCurrentFocus)\""; }
# until_engine <seconds> <mark>: true when an engine draws document 1 after the line of the mark.
until_engine() {
  local end=$((SECONDS + $1))
  while [ "$SECONDS" -lt "$end" ]; do
    sleep 1; shot
    awk -v m="$2" 'index($0, m) { f = 1 } f && /3DEngine: the engine draws document 1\./ { n = 1 } END { exit !n }' "$log" && return 0
  done
  return 1
}

for mode in "$@"; do
  new=0; lost=0; same=0; bad=0; early=0; story=""; example=""
  for i in $(seq 1 "$runs"); do
    result=bad; note=""; mark="Back $mode $i."
    end_all
    if ! timeout 30 "$adb" logcat -c -b all; then note="the log was not cleared"
    elif ! timeout 60 "$adb" shell am start -n "$package/.MainActivity" --ez picker true > /dev/null; then note="no start"
    elif ! until_text 60 "3DEngine: the picker of Android opens for the test"; then note="no first frame"
    elif ! until_picker; then note="no picker"
    elif [ "$mode" = stop ] && ! until_text 30 "SDL *: onStop\(\)"; then note="no stop"
    else
      back "$mark"
      if until_engine 20 "$mark"; then result=new
      elif in_front documentsui; then
        back "Second $mark"
        if until_engine 20 "Second $mark"; then result=lost; else note="a second Back did not help"; fi
      elif in_front "$package" && ! grep -qE "SDL *: onStop\(\)" "$log"; then result=same
      fi
      awk -v m="$mark" 'index($0, m) { exit } /SDL *: onStop\(\)/ { n = 1 } END { exit !n }' "$log" || early=$((early + 1))
      [ "$result" = new ] || [ -n "$example" ] || example=$(grep -E "PickerLoop|InputDispatcher.*(rop|ocus)|SDL *: (on(Pause|Stop|Resume)|surface)|3DEngine: the (picker|engine|surface|program)" "$log" \
        | sed -E 's/^[0-9-]+ //; s/ +[0-9]+ +[0-9]+ [VDIWE] / /' | cut -c1-150 | tail -n 24 | paste -sd '~' - | sed 's/~/ ~ /g')
    fi
    case "$result" in new) new=$((new + 1)) ;; lost) lost=$((lost + 1)) ;; same) same=$((same + 1)) ;; *) bad=$((bad + 1)) ;; esac
    [ "$result" = new ] || story="$story $i:$result${note:+ ($note)}"
    echo "$mode, run $i: $result${note:+, $note}"
  done
  echo "::notice title=Picker $mode::$runs runs: $new new engine, $lost lost key, $same same engine, $bad bad. Back came before the stop in $early runs.$story"
  [ -z "$example" ] || echo "::notice title=Picker $mode, the lines of one run with no new engine::$example"
  if [ "$bad" -gt 0 ] || { [ "$mode" = stop ] && [ "$((lost + same))" -gt 0 ]; }; then failed=1; fi
done
end_all
exit "$failed"
