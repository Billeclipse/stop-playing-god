#!/usr/bin/env bash
# Runs tools/verify.sh ONCE in a fresh git worktree of a commit (default HEAD): no .godot/ folder, no bin/ or obj/,
# exactly what a new contributor or CI gets from a clone. Regression check for B01 (first import printed ERROR: lines
# because the project theme loaded before its textures were imported, D97). Uncommitted changes are not included.
# Usage: GODOT=/path/to/godot_console tools/verify-fresh.sh [commit]
set -euo pipefail
cd "$(dirname "$0")/.."

ref="${1:-HEAD}"
sha="$(git rev-parse --short "$ref^{commit}")"
dir="scratch/fresh-$sha"

cleanup() { git worktree remove --force "$dir" >/dev/null 2>&1 || true; }
trap cleanup EXIT

cleanup
mkdir -p scratch
git worktree add --detach "$dir" "$sha" >/dev/null
echo "Fresh worktree of $sha in $dir (no .godot/, bin/ or obj/)"
[ ! -e "$dir/godot/.godot" ] || { echo "worktree is not fresh: godot/.godot exists"; exit 1; }

# TMPDIR keeps verify.sh's logs apart from the main checkout's (and outside the worktree, which must stay clean).
mkdir -p "scratch/fresh-logs-$sha"
TMPDIR="$PWD/scratch/fresh-logs-$sha" bash "$dir/tools/verify.sh"

# The import and builds must leave a fresh checkout clean: a missing *.cs.uid or *.import line endings would show here
# (and make tools/release.sh refuse the tree, D105).
if [ -n "$(git -C "$dir" status --porcelain)" ]; then
  git -C "$dir" status --short | head -20
  echo "the fresh worktree is dirty after verify (commit the files Godot generated)"
  exit 1
fi
echo "FRESH CLONE VERIFY PASSED ($sha)"
