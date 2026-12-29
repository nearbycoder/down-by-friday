"""Ears for someone who has none: levels, clipping, DC, clicks at the ends, loop seams, harshness, key fit, and spectrogram sheets.
python check.py            table of everything that looks wrong
python check.py sheet out.png name name ..."""
import sys, glob
from dsp import *
def load(n): x, sr = sf.read(os.path.join(OUT, n + ".ogg"), always_2d=True); assert sr == SR; return x.T
def band(x, a, b):
    m = x.mean(axis=0); P = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR); return 10 * np.log10(P[(f >= a) & (f < b)].sum() / (P.sum() + 1e-20) + 1e-12)
def spec(x, w=900, h=220, fmax=14000, secs=None):
    m = x.mean(axis=0); n = 2048; hop = max(1, (len(m) - n) // w) if len(m) > n + w else max(1, len(m) // w); m = np.pad(m, (0, n)); F = np.array([np.abs(np.fft.rfft(m[i * hop:i * hop + n] * np.hanning(n))) for i in range(w) if i * hop + n <= len(m)]).T
    fr = np.geomspace(40, fmax, h)[::-1]; idx = np.clip((fr / SR * n), 0, n // 2 - 1); lo = idx.astype(int); g = (idx - lo)[:, None]; S = F[lo] * (1 - g) + F[lo + 1] * g; S = 20 * np.log10(S + 1e-6); S = np.clip((S + 45) / 85, 0, 1); S = np.pad(S, ((0, 0), (0, w - S.shape[1]))); return S
def sheet(out, names):
    from PIL import Image, ImageDraw
    cols = 3 if len(names) > 4 else 1; w = 460 if cols == 3 else 1300; rows = -(-len(names) // cols); H = 190; im = Image.new("RGB", (cols * (w + 8), rows * (H + 58)), (12, 12, 16)); d = ImageDraw.Draw(im)
    for i, n in enumerate(names):
        x = load(n); S = spec(x, w, H); c = np.stack([np.clip(S * 2.2 - .2, 0, 1), np.clip(S * 1.8 - .75, 0, 1), np.clip(.35 * S + np.clip(S * 3 - 2.2, 0, 1), 0, 1)], -1); X, Y = (i % cols) * (w + 8), (i // cols) * (H + 58); im.paste(Image.fromarray((c * 255).astype(np.uint8)), (X, Y + 14)); d.text((X + 3, Y), f"{n} {x.shape[1]/SR:.2f}s pk {20*np.log10(np.abs(x).max()+1e-9):.1f} pun {punch(x):.1f}", fill=(230, 230, 230))
        m = np.abs(x).max(axis=0); k = max(1, len(m) // w); e = m[:len(m) // k * k].reshape(-1, k).max(axis=1)[:w]
        for j, v in enumerate(e): d.line([(X + j, Y + H + 34 - v * 19), (X + j, Y + H + 34 + v * 19)], fill=(120, 200, 160))
    im.save(out)
if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "sheet": sheet(sys.argv[2], sys.argv[3:]); sys.exit()
    tot = 0; bad = 0; rows = []
    for p in sorted(glob.glob(OUT + "/*.ogg")):
        n = os.path.basename(p)[:-4]
        if len(sys.argv) > 1 and not n.startswith(sys.argv[1]): continue
        x = load(n); pk = 20 * np.log10(np.abs(x).max() + 1e-9); w = []; tot += os.path.getsize(p); lp_ = n.startswith(("loop_", "amb_"))
        if pk > -.8: w.append(f"hot {pk:.1f}")
        if abs(x.mean()) > .002: w.append(f"dc {x.mean():.4f}")
        if not np.isfinite(x).all(): w.append("nan")
        if not lp_ and not n.startswith("mus_"):
            if np.abs(x[:, 0]).max() > .02: w.append(f"start {np.abs(x[:, 0]).max():.3f}")
            if np.abs(x[:, -30:]).max() > .01: w.append(f"end {np.abs(x[:, -30:]).max():.3f}")
        if lp_:   # the tail must be the head again
            X = T(1.0 if n.startswith("amb_") else .5); a, b = x[:, :X], x[:, -X:]; r = 10 * np.log10(((a - b) ** 2).mean() / ((a ** 2).mean() + 1e-12)); 
            if r > -8: w.append(f"seam {r:.0f}dB")
        h = band(x, 2000, 5000)
        rows.append((n, x.shape[1] / SR, pk, punch(x), lufs(x), h, os.path.getsize(p)))
        if w: bad += 1; print("!!", n, *w)
    for r in rows:
        if len(sys.argv) > 1 or r[0].startswith(("mus", "sting", "amb", "loop")): print("%-24s %6.2fs pk %5.1f punch %6.1f lufs %6.1f 2-5k %6.1f  %d" % r)
    print(len(rows), "files,", tot / 1e6, "MB,", bad, "flagged")
