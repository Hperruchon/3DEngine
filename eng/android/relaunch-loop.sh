#!/usr/bin/env bash
# Finding V141 of the codebase review of 2026-11-08 (TASK-0621): the relaunch that crashed the phone in run 42433201851. A
# second start with NEW_TASK and CLEAR_TASK destroys the first activity while its session starts, so the session of the
# first activity becomes stale (ADR-0079 item 5). Each run starts the program, waits, starts it again, and then reads the
# process and the crash buffer of the log. A rotation does not give the relaunch: the activity is locked to portrait.
# Usage: eng/android/relaunch-loop.sh <runs> <delay in seconds>...   (the phone or the emulator on adb, the APK installed)
set -uo pipefail

adb="${ADB:-adb}"
package=org.threedengine.phone
runs="$1"; shift
failed=0
for delay in "$@"; do
  crashes=0; stale=0
  for i in $(seq 1 "$runs"); do
    "$adb" shell am force-stop "$package"
    "$adb" logcat -c -b all
    "$adb" shell am start -n "$package/.MainActivity" > /dev/null
    sleep "$delay"
    "$adb" shell am start -f 0x10008000 -n "$package/.MainActivity" > /dev/null
    sleep 4
    pid=$("$adb" shell pidof "$package" | tr -d '\r')
    lines=$("$adb" logcat -d -b crash | grep -c "$package\|Fatal signal")
    if [ "$("$adb" logcat -d | grep -c "stale session waits")" -gt 0 ]; then stale=$((stale + 1)); fi
    if [ -z "$pid" ] || [ "$lines" -gt 0 ]; then
      crashes=$((crashes + 1))
      echo "delay $delay, run $i: the process ended or crashed (pid '$pid', $lines lines in the crash buffer)"
      "$adb" logcat -d -b crash
    fi
  done
  echo "delay $delay: $runs runs, $crashes crashes, the stale session waited in $stale runs"
  [ "$crashes" -eq 0 ] || failed=1
done
exit "$failed"
