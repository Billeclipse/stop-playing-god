"""Zips a release folder deterministically-ish and keeps the Linux binary executable.

Usage: python -I make_zip.py <folder> <zip> [executable-name ...]
The zip holds <folder>'s name as its single top-level directory. Files named as executables get mode 0755 inside
the zip (Git Bash on Windows has no `zip`, and PowerShell's Compress-Archive drops the executable bit).
"""
import os
import sys
import zipfile


def main() -> int:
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
