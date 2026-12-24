#!/usr/bin/env bash
# Row P0.283 (TASK-1601): why the smoke test failed one time with "after the picker: the engine drew no frame in 60 seconds"
# (run 51438539407, attempt 1). Each run starts the program, which opens the picker of Android after its first frame, and Back
# cancels the picker. SDL pauses at the stop of the activity, not at its pause, so only a stop ends the engine.
#   front  Back comes when the picker is the activity in front. The activity can have no stop then.
#   stop   Back comes after the stop of the activity.
# The result of a run is one of these:
#   new    a new engine draws document 1.
#   same   the activity had no stop, no new engine came, and the first engine still gives new frames to the screen.
#   bad    each other result. The exit code is then 1.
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
# until_front <seconds>: true when the picker is the activity in front in that time.
until_front() {
  local end=$((SECONDS + $1))
  while [ "$SECONDS" -lt "$end" ]; do
    timeout 30 "$adb" shell dumpsys activity activities 2>/dev/null | grep -iE "(mResumedActivity|topResumedActivity).*documentsui" > "$log.front" && return 0
  done
  return 1
}
# last_frame: the time of the last frame of the program on the screen, in nanoseconds, or 0. A frame that is not complete has the
# largest number of 64 bits.
last_frame() {
  local layer newest=0 time
  while IFS= read -r layer; do
    time=$(timeout 30 "$adb" shell "dumpsys SurfaceFlinger --latency '$layer'" < /dev/null 2>/dev/null | tr -d '\r' \
      | awk 'NF == 3 && $2 != "9223372036854775807" { t = $2 } END { print (t == "" ? "0" : t) }')
    [ "${time:-0}" -gt "$newest" ] && newest="$time"
  done < <(timeout 30 "$adb" shell dumpsys SurfaceFlinger --list 2>/dev/null | tr -d '\r' | grep "SurfaceView.*$package" \
    | sed -E 's/^RequestedLayerState\{(.*) parentId=.*$/\1/')
  echo "$newest"
}
# after_back <extended expression>: the first line with the text after the line of Back.
after_back() { awk '/PickerLoop: Back/ { f = 1; next } f' "$log" | grep -m 1 -E "$1"; }

for mode in "$@"; do
  new=0; same=0; bad=0; early=0; story=""; example=""
  for i in $(seq 1 "$runs"); do
    result=bad; note=""
    timeout 30 "$adb" shell am force-stop "$package"
    timeout 30 "$adb" logcat -c -b all
    timeout 60 "$adb" shell am start -n "$package/.MainActivity" --ez picker true > /dev/null
    if ! until_text 90 "3DEngine: the picker of Android opens for the test"; then note="no first frame"
    elif ! until_front 30; then note="no picker"
    elif [ "$mode" = stop ] && ! until_text 30 "SDL *: onStop\(\)"; then note="no stop"
    else
      timeout 30 "$adb" shell "log -t PickerLoop 'PickerLoop: Back'; input keyevent KEYCODE_BACK"
      for _ in $(seq 1 20); do
        sleep 1; shot
        if [ -n "$(after_back "3DEngine: the engine draws document 1\.")" ]; then result=new; break; fi
      done
      stops=$(grep -cE "SDL *: onStop\(\)" "$log")
      awk '/PickerLoop: Back/ { exit } /SDL *: onStop\(\)/ { n = 1 } END { exit !n }' "$log" || early=$((early + 1))
      if [ "$result" = bad ]; then
        first=$(last_frame); sleep 2; second=$(last_frame)
        note="stops $stops, last frame $first then $second"
        if [ "$stops" = 0 ] && [ "$second" -gt "$first" ]; then result=same; fi
        [ -n "$example" ] || example=$(grep -E "PickerLoop: Back|SDL *: (on(Pause|Stop|Resume|WindowFocusChanged)|surface|nativePause|nativeResume)|3DEngine: (the (picker|engine|surface|window has|program)|a new)" "$log" \
          | grep -v "the window is" | sed -E 's/^[0-9-]+ //; s/ +[0-9]+ +[0-9]+ [VDIWE] / /' | cut -c1-110 | tail -n 24 | paste -sd '~' - | sed 's/~/ ~ /g')
      fi
    fi
    case "$result" in new) new=$((new + 1)) ;; same) same=$((same + 1)) ;; *) bad=$((bad + 1)); failed=1 ;; esac
    story="$story $i:$result${note:+ ($note)}"
    echo "$mode, run $i: $result${note:+, $note}"
  done
  echo "::notice title=Picker $mode::$runs runs: $new new engine, $same same engine, $bad bad. Back came before the stop in $early runs.$story"
  [ -z "$example" ] || echo "::notice title=Picker $mode, the lines of one run with no new engine::$example"
done
exit "$failed"
