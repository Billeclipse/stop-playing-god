#!/usr/bin/env bash
# Runs every check from docs/plan.md section 6. Exits non-zero on the first failure.
# Godot output is scanned for "ERROR:" / "SCRIPT ERROR:" lines, which count as failures.
set -euo pipefail
cd "$(dirname "$0")/.."

# Godot binary: set GODOT to a full path (e.g. the *_console.exe on Windows) or leave it unset to use "godot" on PATH.
# An explicit GODOT that can't be run is an error (checked up front, before the slow dotnet steps). Only when GODOT
# is unset and godot isn't on PATH are the Godot checks skipped, and the run then ends with "PARTIAL", not a full pass.
if [ -n "${GODOT:-}" ]; then
  if ! command -v "$GODOT" >/dev/null 2>&1; then
    echo "GODOT is set to '$GODOT' but that can't be found or run. Fix the path or unset GODOT." >&2
    exit 1
  fi
  RUN_GODOT=1
elif command -v godot >/dev/null 2>&1; then
  GODOT=godot
  RUN_GODOT=1
else
  RUN_GODOT=0
fi

LOG_DIR="${TMPDIR:-/tmp}/spg-verify"
mkdir -p "$LOG_DIR"

step() { echo; echo "=== $* ==="; }

check_godot_log() {
  local log="$1"
  # ERROR: / SCRIPT ERROR: lines, FATAL conditions and "Leaked ..." object reports at shutdown all count as failures.
  if grep -iE "(^|[^A-Z_])(SCRIPT )?ERROR:|FATAL|leaked" "$log" >/dev/null; then
    echo "Godot reported errors ($(grep -ciE "ERROR:|FATAL|leaked" "$log") lines):"
    grep -iE "(SCRIPT )?ERROR:|FATAL|leaked" "$log" | head -40
    exit 1
  fi
}

step "dotnet build"
dotnet build StopPlayingGod.sln -nologo -v q

step "dotnet test"
dotnet test StopPlayingGod.sln -nologo -v q

step "SimRunner"
dotnet run --project tools/Spg.SimRunner -- --seed 42 --years 40 | tail -n 8

if [ "$RUN_GODOT" -eq 0 ]; then
  echo
  echo "PARTIAL: Godot checks skipped (GODOT is unset and godot is not on PATH). dotnet checks passed."
  exit 0
fi

step "godot --import"
"$GODOT" --headless --path godot --import >"$LOG_DIR/import.log" 2>&1 || { cat "$LOG_DIR/import.log"; exit 1; }
check_godot_log "$LOG_DIR/import.log"

step "dotnet build (Godot project)"
dotnet build godot/StopPlayingGod.Godot.csproj -nologo -v q

step "Godot SmokeTest"
# --resolution has no effect headless; the SmokeTest sets its window to 1280x720 itself.
set +e
"$GODOT" --headless --path godot --resolution 1280x720 res://Tests/SmokeTest.tscn --quit-after 1200 >"$LOG_DIR/smoke.log" 2>&1
code=$?
set -e
tail -n 25 "$LOG_DIR/smoke.log"
check_godot_log "$LOG_DIR/smoke.log"
grep -q "SMOKE TEST PASSED" "$LOG_DIR/smoke.log" || { echo "SMOKE TEST PASSED not printed"; exit 1; }
[ "$code" -eq 0 ] || { echo "Godot exited with $code"; exit 1; }

step "Godot long run (decades at max speed, then quit – no leaks allowed)"
set +e
"$GODOT" --headless --path godot --resolution 1280x720 --fixed-fps 30 res://Tests/LongRun.tscn >"$LOG_DIR/longrun.log" 2>&1
code=$?
set -e
grep -E "\[long\]|LONG RUN" "$LOG_DIR/longrun.log" || true
check_godot_log "$LOG_DIR/longrun.log"
grep -q "LONG RUN PASSED" "$LOG_DIR/longrun.log" || { echo "LONG RUN PASSED not printed"; tail -n 20 "$LOG_DIR/longrun.log"; exit 1; }
[ "$code" -eq 0 ] || { echo "Godot long run exited with $code"; exit 1; }

echo; echo "ALL CHECKS PASSED"
