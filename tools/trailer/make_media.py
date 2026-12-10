"""Records the showcase trailer and cuts it into clips, MP4s and the README GIF (D96).

Standard library only; needs Godot (.NET, console build) and ffmpeg/ffprobe on PATH or given. Usage, from the repo root:
    python -I tools/trailer/make_media.py --godot "C:/Program Files/Godot/Godot_v4.7.2-stable_mono_win64_console.exe"
        [--out C:/dev/spg-media] [--seed 13] [--skip-record] [--skip-clips] [--skip-gif] [--skip-gif-record]

Steps:
 1. Records res://Tests/Trailer.tscn with Movie Maker (--write-movie, --fixed-fps 60) into <out>/trailer-raw.avi and
    its log. Movie Maker sizes the movie from the project settings, not --resolution, so a temporary godot/override.cfg
    asks for a 1920x1080 window for the recording and is removed afterwards (project.godot is not touched).
 2. Cuts one clip per "TRAILER BEAT nn name start end" line (MJPEG: every frame is a key frame, so the cut is exact
    with stream copy) into <out>/nn-name.avi, and encodes trailer.mp4 and nn-name.mp4 (H.264, CRF 18, yuv420p, no audio).
 3. Records the GIF moment again on its own (--only <beat> --hold <x> --pace <y>: the same run, a longer and slower
    still hold, reported by a TRAILER HOLD line) and turns the middle of that hold into docs/media/showcase.gif: 960 px wide (area downscale), 15 fps, ffmpeg palettegen +
    paletteuse, under 5 MB.
"""
import argparse
import os
import re
import subprocess
import sys

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GODOT_DIR = os.path.join(REPO, 'godot')
OVERRIDE = os.path.join(GODOT_DIR, 'override.cfg')
BEAT = re.compile(r'^TRAILER BEAT (\d\d) (\S+) (\d+) (\d+)')
FPS = 60


def record(godot, movie, log, extra):
    """One Movie Maker run of the trailer scene; returns the TRAILER BEAT lines as (number, name, start, end)."""
    if os.path.exists(OVERRIDE):
        sys.exit(f'{OVERRIDE} already exists – not overwriting it')
    with open(OVERRIDE, 'w', encoding='utf-8') as f:
        f.write('[display]\n\nwindow/size/window_width_override=1920\nwindow/size/window_height_override=1080\n')
    try:
        args = [godot, '--path', GODOT_DIR, '--resolution', '1920x1080', '--fixed-fps', str(FPS), '--write-movie', movie,
                'res://Tests/Trailer.tscn', '--', '--no-playtest-log', '--no-archive'] + extra
        with open(log, 'w', encoding='utf-8') as out:
            code = subprocess.call(args, stdout=out, stderr=subprocess.STDOUT)
    finally:
        os.remove(OVERRIDE)
    text = open(log, encoding='utf-8', errors='replace').read()
    bad = [line for line in text.splitlines() if re.search(r'(^|[^A-Z_])(SCRIPT )?ERROR:|FATAL|leaked|MISMATCH', line)]
    if code != 0 or 'TRAILER DONE' not in text or bad:
        sys.exit(f'recording failed (exit {code}); see {log}:\n' + '\n'.join(bad[:20]))
    return beats(text)


def beats(text):
    seen = {}
    for line in text.splitlines():
        m = BEAT.match(line)
        if m:
            seen[m.group(1)] = (m.group(1), m.group(2), int(m.group(3)), int(m.group(4)))
    return [seen[k] for k in sorted(seen)]


def ffmpeg(*args):
    subprocess.check_call(['ffmpeg', '-v', 'error', '-y'] + list(args))


def mp4(src, dst):
    ffmpeg('-i', src, '-an', '-c:v', 'libx264', '-preset', 'slow', '-crf', '18', '-pix_fmt', 'yuv420p',
           '-movflags', '+faststart', dst)


def clips(out, raw, found):
    mp4(raw, os.path.join(out, 'trailer.mp4'))
    for number, name, start, end in found:
        avi = os.path.join(out, f'{number}-{name}.avi')
        ffmpeg('-ss', f'{start / FPS:.4f}', '-i', raw, '-frames:v', str(end - start), '-an', '-c:v', 'copy', avi)
        mp4(avi, avi[:-4] + '.mp4')
        print(f'{number}-{name}: frames {start}-{end}, {(end - start) / FPS:.1f} s')


def gif(godot, out, beat, hold, pace, seconds, skip):
    movie = os.path.join(out, f'gif-source-beat{beat}.avi')
    log = movie[:-4] + '.log'
    if not skip:
        record(godot, movie, log, ['--only', str(beat), '--hold', str(hold), '--pace', str(pace)])
    text = open(log, encoding='utf-8').read()
    name = beats(text)[0][1]
    held = re.search(r'^TRAILER HOLD \d\d (\d+) (\d+)', text, re.M)
    if not held:
        sys.exit(f'no TRAILER HOLD line in {log}')
    # The GIF is the middle of the beat's still hold (fixed camera, so the loop only jumps in time, not in place).
    middle = (int(held.group(1)) + int(held.group(2))) / 2 / FPS
    target = os.path.join(REPO, 'docs', 'media', 'showcase.gif')
    os.makedirs(os.path.dirname(target), exist_ok=True)
    chain = 'fps=15,scale=960:-1:flags=area'
    palette = os.path.join(out, 'gif-palette.png')
    ffmpeg('-ss', f'{middle - seconds / 2:.3f}', '-t', str(seconds), '-i', movie, '-vf', f'{chain},palettegen=max_colors=128:stats_mode=diff', palette)
    ffmpeg('-ss', f'{middle - seconds / 2:.3f}', '-t', str(seconds), '-i', movie, '-i', palette, '-lavfi',
           f'{chain}[x];[x][1:v]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle', '-loop', '0', target)
    size = os.path.getsize(target)
    print(f'GIF: beat {beat} ({name}), {seconds} s from {middle - seconds / 2:.2f} s, {size / 1e6:.2f} MB -> {target}')
    if size >= 5_000_000:
        sys.exit('GIF is 5 MB or more')


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--godot', required=True)
    parser.add_argument('--out', default='C:/dev/spg-media')
    parser.add_argument('--seed', default=None)
    parser.add_argument('--skip-record', action='store_true', help='reuse trailer-raw.avi and its log')
    parser.add_argument('--skip-gif', action='store_true')
    parser.add_argument('--gif-beat', type=int, default=7)
    parser.add_argument('--gif-hold', type=float, default=2.4)
    parser.add_argument('--gif-pace', type=float, default=0.5)
    parser.add_argument('--skip-gif-record', action='store_true', help='reuse the GIF source recording')
    parser.add_argument('--skip-clips', action='store_true', help='only the GIF')
    parser.add_argument('--gif-seconds', type=float, default=7)
    a = parser.parse_args()
    os.makedirs(a.out, exist_ok=True)
    raw = os.path.join(a.out, 'trailer-raw.avi')
    log = os.path.join(a.out, 'trailer-raw.log')
    extra = ['--seed', a.seed] if a.seed else []
    if a.skip_clips:
        found = []
    else:
        found = beats(open(log, encoding='utf-8').read()) if a.skip_record else record(a.godot, raw, log, extra)
    if not a.skip_clips:
        if len(found) != 9:
            sys.exit(f'expected 9 beats, found {len(found)}')
        clips(a.out, raw, found)
    if not a.skip_gif:
        gif(a.godot, a.out, a.gif_beat, a.gif_hold, a.gif_pace, a.gif_seconds, a.skip_record or a.skip_gif_record)


if __name__ == '__main__':
    main()
