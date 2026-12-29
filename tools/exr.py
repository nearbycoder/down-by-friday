#!/usr/bin/env python3
"""exr.py <in.exr> <out.f32>: red, green, blue as 32-bit floats, one pixel after the other. For an ImageMagick without EXR (Homebrew's); ffmpeg reads the file, values stay as they are, above 1 too."""
import subprocess, sys
from array import array
import struct
src, out = sys.argv[1:3]
w, h, fmt = subprocess.run(['ffprobe', '-v', 'error', '-select_streams', 'v:0', '-show_entries', 'stream=width,height,pix_fmt', '-of', 'default=nw=1:nk=1', src], check=True, capture_output=True, text=True).stdout.split()
n = int(w) * int(h); size = 2 if 'f16' in fmt else 4 if 'f32' in fmt else 0
if not size or not fmt.startswith(('gbr', 'gray')): sys.exit(f'exr.py: {src} has the layout {fmt}')
raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', src, '-frames:v', '1', '-pix_fmt', fmt, '-f', 'rawvideo', '-'], check=True, capture_output=True).stdout
plane = lambda i: struct.unpack_from(f'<{n}{"e" if size == 2 else "f"}', raw, i * n * size)
g, b, r = (plane(0), plane(1), plane(2)) if fmt.startswith('gbr') else (plane(0),) * 3
o = array('f', bytes(n * 12)); o[0::3] = array('f', r); o[1::3] = array('f', g); o[2::3] = array('f', b); open(out, 'wb').write(o.tobytes())
