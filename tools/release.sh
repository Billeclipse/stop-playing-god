#!/usr/bin/env bash
# Builds the public release zips (Windows x64 and Linux x64) from a clean git worktree of an annotated tag, so every
# release is built from exactly the tagged source (QA B02, D106). Refuses a dirty tree, a commit that is not tagged, a
# tag whose name does not match the game's version, an import that leaves the tree dirty or prints ERROR: lines, and
# exported assemblies whose informational version does not carry the tag's commit. Each zip holds the game, README.txt,
# LICENSE.txt, CREDITS.txt and the engine and runtime notices (QA B09).
#
# Usage: GODOT=/path/to/Godot_v4.7.2-stable_mono_win64_console.exe tools/release.sh v0.2.1-preview [out-dir]
# Needs: Godot 4.7.2 .NET with its export templates, the .NET 8 SDK, python (zip), git. Writes only into the repo's
# ignored scratch/ (the worktree) and into out-dir (default C:/dev/spg-media/release-<version>, must not hold the zips).
set -euo pipefail
cd "$(dirname "$0")/.."
repo="$PWD"

fail() { echo "release: $*" >&2; exit 1; }

tag="${1:-}"
[ -n "$tag" ] || fail "usage: tools/release.sh <tag> [out-dir]"
[ -n "${GODOT:-}" ] && command -v "$GODOT" >/dev/null 2>&1 || fail "set GODOT to the Godot 4.7.2 .NET console binary"
git rev-parse -q --verify "refs/tags/$tag" >/dev/null || fail "'$tag' is not a tag (an untagged commit is never released)"
[ "$(git cat-file -t "refs/tags/$tag")" = tag ] || fail "'$tag' is a lightweight tag; release from an annotated tag"
[ -z "$(git status --porcelain)" ] || fail "the working tree is dirty; commit or stash first"
sha="$(git rev-list -n 1 "refs/tags/$tag")"
short="${sha:0:7}"

version="$(git show "$sha:src/Spg.Core/CoreInfo.cs" | sed -n 's/.*const string Version = "\([^"]*\)".*/\1/p')"
[ -n "$version" ] || fail "no CoreInfo.Version at $tag"
case "$tag" in "v$version" | "v$version"-*) ;; *) fail "tag '$tag' does not match the game's version $version" ;; esac
out="${2:-C:/dev/spg-media/release-$version}"
zip_win="$out/StopPlayingGod-$tag-windows-x64.zip"
zip_linux="$out/StopPlayingGod-$tag-linux-x64.zip"
[ ! -e "$zip_win" ] && [ ! -e "$zip_linux" ] || fail "$out already holds this release's zips; move them away first"

wt="$repo/scratch/release-$tag"
cleanup() { cd "$repo"; git worktree remove --force "$wt" >/dev/null 2>&1 || true; }
trap cleanup EXIT
cleanup
mkdir -p "$repo/scratch"
git worktree add --detach "$wt" "$sha" >/dev/null
cd "$wt"
echo "== $tag = $sha (version $version), worktree $wt"

check_clean() { [ -z "$(git status --porcelain)" ] || { git status --short | head -20; fail "worktree dirty $1"; }; }
check_log() { ! grep -iE "(^|[^A-Z_])(SCRIPT )?ERROR:|FATAL|leaked" "$1" >/dev/null || { grep -iE "ERROR:|FATAL|leaked" "$1" | head -20; fail "$2 printed errors"; }; }
logs="$wt/.release-logs"
mkdir -p "$logs"

check_clean "before Godot runs"
echo "== import"
"$GODOT" --headless --path godot --import >"$logs/import.log" 2>&1 || { cat "$logs/import.log"; fail "import failed"; }
check_log "$logs/import.log" "import"
check_clean "after the import (*.import line endings? D105)"

echo "== build (Debug, for the notices tool)"
dotnet build godot/StopPlayingGod.Godot.csproj -nologo -v q >"$logs/build.log" 2>&1 || { cat "$logs/build.log"; fail "build failed"; }

# On Windows the export can finish (savepack DONE) without the process exiting (D82): wait for its last step, then stop it.
export_preset() { # preset, output path, log
  "$GODOT" --headless --path godot --export-release "$1" "$2" >"$3" 2>&1 &
  local pid=$! waited=0
  while kill -0 "$pid" 2>/dev/null; do
    if grep -qE "savepack.*DONE|\[ DONE \].*savepack" "$3"; then sleep 5; kill "$pid" 2>/dev/null || true; break; fi
    [ "$waited" -lt 900 ] || { kill "$pid" 2>/dev/null || true; fail "export '$1' did not finish in 15 minutes"; }
    sleep 1; waited=$((waited + 1))
  done
  wait "$pid" 2>/dev/null || true
  grep -qE "savepack" "$3" || { tail -30 "$3"; fail "export '$1' did not reach savepack"; }
  check_log "$3" "export '$1'"
}

mkdir -p builds/windows builds/linux # Godot refuses an export path whose folder doesn't exist
echo "== export Windows"
export_preset "Windows Desktop" ../builds/windows/StopPlayingGod.exe "$logs/export-windows.log"
echo "== export Linux"
export_preset "Linux" ../builds/linux/StopPlayingGod.x86_64 "$logs/export-linux.log"
check_clean "after the exports"

win_data="builds/windows/data_StopPlayingGod.Godot_windows_x86_64"
linux_data="builds/linux/data_StopPlayingGod.Godot_linuxbsd_x86_64"
[ -f builds/windows/StopPlayingGod.exe ] && [ -d "$win_data" ] || fail "Windows export incomplete"
[ -f builds/linux/StopPlayingGod.x86_64 ] && [ -d "$linux_data" ] || fail "Linux export incomplete"

echo "== version check: informational version must be $version+$sha"
for data in "$win_data" "$linux_data"; do
  for dll in StopPlayingGod.Godot.dll Spg.Core.dll Spg.Playtest.dll; do
    found="$(grep -aoE "$version\+[0-9a-f]{40}" "$data/$dll" | head -1 || true)"
    [ "$found" = "$version+$sha" ] || fail "$data/$dll has informational version '${found:-none}', expected $version+$sha"
    echo "   ${data#builds/}/$dll  $found"
  done
done

echo "== notices"
notices="$wt/.release-notices"
mkdir -p "$notices"
"$GODOT" --headless --path godot res://Tests/Notices.tscn -- --out "$notices" >"$logs/notices.log" 2>&1 || { cat "$logs/notices.log"; fail "notices tool failed"; }
check_log "$logs/notices.log" "notices tool"
grep -q "Godot version: 4.7.2-stable" "$logs/notices.log" || fail "the notices did not come from Godot 4.7.2 ($(grep 'Godot version' "$logs/notices.log"))"
[ -s "$notices/GODOT-LICENSE.txt" ] && [ -s "$notices/GODOT-COPYRIGHT.txt" ] || fail "Godot notices missing"

runtime_notices() { # data folder, runtime id → path of that runtime pack's THIRD-PARTY-NOTICES.TXT
  local rt
  rt="$(grep -oE "runtimepack\.Microsoft\.NETCore\.App\.Runtime\.$2/[0-9.]+" "$1/StopPlayingGod.Godot.deps.json" | head -1 | cut -d/ -f2)"
  [ -n "$rt" ] || fail "no .NET runtime pack version in $1's deps.json"
  local pack="${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.netcore.app.runtime.$2/$rt"
  [ -f "$pack/THIRD-PARTY-NOTICES.TXT" ] || fail "missing $pack/THIRD-PARTY-NOTICES.TXT"
  echo "   .NET runtime $2 $rt" >&2
  echo "$pack/THIRD-PARTY-NOTICES.TXT"
}

credits() {
  printf 'STOP PLAYING GOD! – credits (%s)\n\n' "$tag"
  printf 'Prose is drawn in the Godot Engine'"'"'s built-in default font; its licence is in GODOT-COPYRIGHT.txt.\n\n'
  cat docs/credits.md
  for lic in godot/assets/*/License.txt; do
    printf '\n\n----- %s -----\n' "${lic#godot/assets/}"
    cat "$lic"
  done
}

stage() { # build folder, runtime id, stage folder
  local dir="$3/StopPlayingGod"
  mkdir -p "$dir"
  cp -R "$1"/. "$dir"/
  sed -e "s/@VERSION@/$tag/g" -e "s/@TAG@/$tag/g" -e "s/@COMMIT@/$short/g" tools/release/README.txt >"$dir/README.txt"
  cp LICENSE "$dir/LICENSE.txt"
  credits >"$dir/CREDITS.txt"
  cp "$notices/GODOT-LICENSE.txt" "$notices/GODOT-COPYRIGHT.txt" "$dir/"
  cp "$(runtime_notices "$(ls -d "$dir"/data_*)" "$2")" "$dir/DOTNET-THIRD-PARTY-NOTICES.txt"
  ! grep -q "@[A-Z]*@" "$dir/README.txt" || fail "README.txt placeholder left"
}

echo "== stage and zip"
rm -rf .release-stage
stage builds/windows win-x64 .release-stage/windows
stage builds/linux linux-x64 .release-stage/linux
mkdir -p "$out"
python -I "$wt/tools/release/make_zip.py" .release-stage/windows/StopPlayingGod "$zip_win"
python -I "$wt/tools/release/make_zip.py" .release-stage/linux/StopPlayingGod "$zip_linux" StopPlayingGod.x86_64

echo "== done"
for z in "$zip_win" "$zip_linux"; do
  python -I -c 'import sys,zipfile,os,hashlib
p=sys.argv[1]; z=zipfile.ZipFile(p)
top=[i for i in z.infolist() if "/data_" not in i.filename]
print(f"{os.path.basename(p)}: {os.path.getsize(p):,} bytes, {len(z.infolist())} files, sha256 {hashlib.sha256(open(p,"rb").read()).hexdigest()}")
for i in top: print(f"   {i.file_size:>12,}  {oct(i.external_attr>>16 & 0o777)}  {i.filename}")
print(f"   (+ {len(z.infolist())-len(top)} files under data_*/)")' "$z"
done
echo "RELEASE BUILT: $tag ($sha) → $out"
