"""Zips a release folder deterministically-ish and keeps the Linux binary executable.

Usage: python -I make_zip.py <folder> <zip> [executable-name ...]
       python -I make_zip.py --list <zip>   (size, sha256 and every file outside data_*/ with its mode)
The zip holds <folder>'s name as its single top-level directory. Files named as executables get mode 0755 inside
the zip (Git Bash on Windows has no `zip`, and PowerShell's Compress-Archive drops the executable bit).
"""
import hashlib
import os
import sys
import zipfile


def listing(path: str) -> int:
    with open(path, "rb") as f:
        digest = hashlib.sha256(f.read()).hexdigest()
    with zipfile.ZipFile(path) as z:
        infos = z.infolist()
    top = [i for i in infos if "/data_" not in i.filename]
    print(f"{os.path.basename(path)}: {os.path.getsize(path):,} bytes, {len(infos)} files, sha256 {digest}")
    for i in top:
        print(f"   {i.file_size:>12,}  {oct(i.external_attr >> 16 & 0o777)}  {i.filename}")
    print(f"   (+ {len(infos) - len(top)} files under data_*/)")
    return 0


def main() -> int:
    if sys.argv[1] == "--list":
        return listing(sys.argv[2])
    folder, target, *executables = sys.argv[1:]
    root = os.path.basename(os.path.normpath(folder))
    if os.path.exists(target):
        print(f"refusing to overwrite {target}", file=sys.stderr)
        return 1
    with zipfile.ZipFile(target, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for base, dirs, files in os.walk(folder):
            dirs.sort()
            for name in sorted(files):
                path = os.path.join(base, name)
                arc = os.path.join(root, os.path.relpath(path, folder)).replace(os.sep, "/")
                info = zipfile.ZipInfo.from_file(path, arc)
                mode = 0o755 if name in executables else 0o644
                info.external_attr = (0o100000 | mode) << 16
                info.compress_type = zipfile.ZIP_DEFLATED
                with open(path, "rb") as f:
                    z.writestr(info, f.read(), compresslevel=9)
    return 0


if __name__ == "__main__":
    sys.exit(main())
