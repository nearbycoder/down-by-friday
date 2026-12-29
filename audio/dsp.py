"""Down by Friday: the small sound kit everything else is built from. All sound in the game is computed here, nothing is sampled."""
import os, numpy as np, scipy.signal as ss, soundfile as sf
from numba import njit

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game", "Assets", "Audio", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)
PI2 = 2 * np.pi

def T(s): return int(round(s * SR))
def rng(*k): return np.random.default_rng(abs(hash_(k)))
def hash_(k):
    h = 2166136261
    for c in repr(k).encode(): h = ((h ^ c) * 16777619) & 0xFFFFFFFF
    return h
def db(x): return 10 ** (x / 20)

# filters -------------------------------------------------------------------------------------------------
def lp(x, f, o=2): return ss.sosfilt(ss.butter(o, min(f, SR * .49), "low", fs=SR, output="sos"), x)
def hp(x, f, o=2): return ss.sosfilt(ss.butter(o, f, "high", fs=SR, output="sos"), x)
def bp(x, a, b, o=2): return ss.sosfilt(ss.butter(o, [a, min(b, SR * .49)], "band", fs=SR, output="sos"), x)
def peak(x, f, q, g):
    A = 10 ** (g / 40); w = PI2 * f / SR; al = np.sin(w) / (2 * q); c = np.cos(w)
    b = np.array([1 + al * A, -2 * c, 1 - al * A]); a = np.array([1 + al / A, -2 * c, 1 - al / A])
    return ss.lfilter(b / a[0], a / a[0], x)
def shelf(x, f, g, high=True):
    A = 10 ** (g / 40); w = PI2 * f / SR; al = np.sin(w) / 2 * np.sqrt(2); c = np.cos(w); s = 2 * np.sqrt(A) * al; k = 1 if high else -1
    b = [A * ((A + 1) + k * (A - 1) * c + s), -2 * k * A * ((A - 1) + k * (A + 1) * c), A * ((A + 1) + k * (A - 1) * c - s)]
    a = [(A + 1) - k * (A - 1) * c + s, 2 * k * ((A - 1) - k * (A + 1) * c), (A + 1) - k * (A - 1) * c - s]
    return ss.lfilter(np.array(b) / a[0], np.array(a) / a[0], x)

@njit(cache=True, fastmath=True)
def _svf(x, fc, q, mode):
    n = len(x); y = np.empty(n); l = 0.0; b = 0.0
    for i in range(n):
        g = np.tan(np.pi * min(fc[i], 20000.0) / 44100.0); k = 1.0 / q[i]
        a1 = 1.0 / (1.0 + g * (g + k)); v3 = x[i] - l; v1 = a1 * b + g * a1 * v3; v2 = l + g * a1 * b + g * g * a1 * v3
        b = 2 * v1 - b; l = 2 * v2 - l
        y[i] = v2 if mode == 0 else (v1 * k if mode == 1 else x[i] - k * v1 - v2)
    return y
def svf(x, fc, q=.7, mode="lp"):
    n = len(x); f = np.broadcast_to(np.asarray(fc, float), (n,)).copy(); r = np.broadcast_to(np.asarray(q, float), (n,)).copy()
    return _svf(np.asarray(x, float).copy(), f, r, {"lp": 0, "bp": 1, "hp": 2}[mode])

# generators ----------------------------------------------------------------------------------------------
def white(n, r): return r.standard_normal(n)
def pink(n, r):
    X = np.fft.rfft(r.standard_normal(n)); f = np.arange(len(X)); f[0] = 1
    y = np.fft.irfft(X / np.sqrt(f), n); return y / (y.std() + 1e-9)
def brown(n, r):
    X = np.fft.rfft(r.standard_normal(n)); f = np.arange(len(X)).astype(float); f[:3] = 3
    y = np.fft.irfft(X / f, n); return y / (y.std() + 1e-9)
def pnoise(n, r, lo, hi, slope=0.0):
    """Noise that repeats exactly every n samples: the honest way to make a seamless loop."""
    X = np.fft.rfft(r.standard_normal(n)); f = np.fft.rfftfreq(n, 1 / SR); f[0] = 1
    m = 1 / (1 + (lo / f) ** 4) / (1 + (f / hi) ** 4) * (f / 1000.0) ** slope
    y = np.fft.irfft(X * m, n); return y / (y.std() + 1e-9)
def pslow(n, r, hz):
    """Slow periodic wander, about -1..1."""
    k = max(2, int(hz * n / SR) + 1); X = np.zeros(n // 2 + 1, complex); X[1:k + 1] = r.standard_normal(k) + 1j * r.standard_normal(k)
    y = np.fft.irfft(X, n); return y / (np.abs(y).max() + 1e-9)
def ex(n, d): return np.exp(-np.arange(n) / (d * SR))
def env(n, pts):
    t, v = zip(*pts); return np.interp(np.arange(n) / SR, t, v)
def fade(x, a=.002, b=.01):
    x = np.array(x, float); na, nb = min(T(a), x.shape[-1] // 3), min(T(b), int(x.shape[-1] * .4))
    w = np.ones(x.shape[-1])
    if na: w[:na] = .5 - .5 * np.cos(np.pi * np.arange(na) / na)
    if nb: w[-nb:] *= .5 + .5 * np.cos(np.pi * np.arange(nb) / nb)
    return x * w
def add(buf, x, at, g=1.0):
    i = T(at) if isinstance(at, float) else int(at)
    if i < 0: x = x[..., -i:]; i = 0
    m = min(x.shape[-1], buf.shape[-1] - i)
    if m > 0: buf[..., i:i + m] += x[..., :m] * g
    return buf

@njit(cache=True, fastmath=True)
def _modal(out, f, a, d, ph, i0):
    n = len(out)
    for m in range(len(f)):
        if f[m] > 19000 or f[m] < 15: continue
        w = 2 * np.pi * f[m] / 44100.0; r = np.exp(-1.0 / (d[m] * 44100.0)); c = 2 * r * np.cos(w)
        y1 = a[m] * np.sin(ph[m]); y2 = a[m] * np.sin(ph[m] - w) / r
        e = min(n, i0 + int(d[m] * 44100 * 9))
        for i in range(i0, e):
            y = c * y1 - r * r * y2; y2 = y1; y1 = y; out[i] += y
def modal(n, f, a, d, r=None):
    out = np.zeros(n); f = np.atleast_1d(np.asarray(f, float)); a = np.broadcast_to(np.asarray(a, float), f.shape).copy(); d = np.broadcast_to(np.asarray(d, float), f.shape).copy()
    ph = np.zeros(len(f)) if r is None else r.uniform(-.4, .4, len(f))
    _modal(out, f, a, d, ph, 0); return out
def resonate(x, f, a, d, L=None):
    """Excite a bank of modes with a signal (rubbed wood, groaning steel)."""
    n = len(x) if L is None else L; ir = modal(min(n, T(float(np.max(d)) * 7)), f, a, d); return ss.fftconvolve(x, ir)[:n]

@njit(cache=True, fastmath=True)
def _grains(out, t, amp, size, fl, fh, dl, dh, nm, na, nd, nc, seed):
    np.random.seed(seed); n = len(out)
    for g in range(len(t)):
        i0 = int(t[g] * 44100)
        if i0 >= n or i0 < 0: continue
        sz = size[g]; base = fl * (fh / fl) ** np.random.random() / sz
        for m in range(nm):
            f = base if m == 0 else base * (1 + m * (.55 + .8 * np.random.random()))
            dd = (dl + (dh - dl) * np.random.random()) * sz / (1 + .5 * m); a = amp[g] * (.35 + .65 * np.random.random()) / (1 + .5 * m)
            if f > 15000: continue
            w = 2 * np.pi * f / 44100.0; r = np.exp(-1.0 / (dd * 44100)); c = 2 * r * np.cos(w); y1 = 0.0; y2 = -a * np.sin(w)
            e = min(n, i0 + int(dd * 44100 * 7))
            for i in range(i0, e):
                y = c * y1 - r * r * y2; y2 = y1; y1 = y; out[i] += y
        l = 0.0; h = 0.0; r = np.exp(-1.0 / (nd * sz * 44100)); en = amp[g] * na; k = 1 - np.exp(-2 * np.pi * nc / sz / 44100)
        for i in range(i0, min(n, i0 + int(nd * sz * 44100 * 7))):
            l += k * (np.random.normal() - l); h += .06 * (l - h); out[i] += en * (l - h); en *= r

# what small pieces of each material sound like: mode range, decays, modes, noise share, noise decay, noise cutoff
GR = {
    "brick":    (520, 2300, .004, .016, 3, 1.0, .006, 3800),
    "plaster":  (240, 1100, .003, .010, 2, 1.5, .012, 2400),
    "timber":   (210, 1250, .014, .046, 3, .5, .004, 3000),
    "concrete": (260, 1500, .004, .014, 3, 1.5, .009, 3000),
    "steel":    (420, 3600, .05, .38, 5, .3, .003, 6000),
    "glass":    (2100, 7600, .018, .11, 4, .35, .0025, 9000),
    "tile":     (1050, 4200, .008, .042, 4, .6, .004, 6000),
    "stone":    (340, 1700, .005, .020, 3, 1.1, .008, 3200),
    "grit":     (900, 3800, .001, .004, 2, 2.2, .003, 5200),
}
def grains(n, mat, t, amp, size, r):
    out = np.zeros(n); t = np.asarray(t, float)
    if len(t): _grains(out, t, np.asarray(amp, float), np.asarray(size, float), *[float(v) if i != 4 else int(v) for i, v in enumerate(GR[mat])], int(r.integers(1 << 30)))
    return out
def debris(n, mat, r, rate=60, tau=.35, start=.03, big=1.0, bounce=.35, spread=3.0):
    """Falling bits: thick at first, thinning out, the odd large piece, some of which bounce."""
    t, a, s = [], [], []; x = start; end = n / SR
    while x < end:
        k = rate * np.exp(-(x - start) / tau)
        if k < .4: break
        x += r.exponential(1 / k); A = r.random() ** spread * .9 + .06; A *= np.exp(-(x - start) / (tau * 2.6)); S = (.7 + 1.1 * A * r.random()) * big
        t.append(x); a.append(A); s.append(S)
        if r.random() < bounce:
            dt = r.uniform(.05, .16); y = x; B = A
            for _ in range(int(r.integers(2, 5))): y += dt; dt *= .58; B *= .5; t.append(y); a.append(B); s.append(S)
    return grains(n, mat, t, a, s, r)
def crackle(n, r, dens, d=.0015):
    """Fracture: a storm of tiny sharp releases. dens is per second, may be an array."""
    p = np.broadcast_to(np.asarray(dens, float), (n,)) / SR; x = (r.random(n) < p) * r.standard_normal(n) * r.random(n) ** 2
    return ss.fftconvolve(x, white(T(.02), r) * ex(T(.02), d))[:n]
def thump(n, f0, f1, drop, dec, r=None, drive=1.6):
    t = np.arange(n) / SR; f = f1 + (f0 - f1) * np.exp(-t / drop); y = np.sin(PI2 * np.cumsum(f) / SR) * np.exp(-t / dec)
    y[:T(.0015)] *= np.linspace(0, 1, T(.0015)); return np.tanh(y * drive) / np.tanh(drive)

# rooms ---------------------------------------------------------------------------------------------------
_ir = {}
def ir(kind, seed=0):
    k = (kind, seed)
    if k in _ir: return _ir[k]
    r = rng("ir", kind, seed)
    # (seconds low, seconds high, length, predelay, early reflections, brightness)
    p = {"street": (.75, .28, 1.3, .012, [(.017, .5), (.031, .38), (.052, .3), (.083, .2), (.131, .12)], 3200), "big": (2.0, .5, 2.8, .02, [(.028, .5), (.061, .42), (.11, .35), (.19, .26), (.31, .16)], 2400),
         "hall": (1.9, .95, 2.6, .024, [(.013, .3), (.021, .26), (.034, .24), (.047, .18), (.066, .12)], 5200), "room": (.5, .3, .7, .006, [(.006, .4), (.011, .3), (.017, .28), (.026, .2)], 5000),
         "far": (3.2, .5, 4.0, .05, [(.12, .4), (.24, .3)], 1600)}[kind]
    n = T(p[2]); w = r.standard_normal(n); t = np.arange(n) / SR; out = np.zeros(n)
    edges = [60, 250, 700, 1800, 4500, 12000]
    for i in range(5):
        rt = p[0] + (p[1] - p[0]) * i / 4; g = 1.0 / (1 + (np.sqrt(edges[i] * edges[i + 1]) / p[5]) ** 1.5)
        out += bp(w, edges[i], edges[i + 1], 1) * np.exp(-6.9 * t / rt) * g
    out[:T(p[3])] = 0; b = T(.012); out[T(p[3]):T(p[3]) + b] *= np.linspace(0, 1, b)
    out /= np.sqrt((out ** 2).sum()) + 1e-9
    for (d, g) in p[4]: out[T(d * r.uniform(.93, 1.07))] += g * r.choice([-1, 1])
    _ir[k] = out; return out
def verb(x, kind="street", wet=.3, tail=None):
    """Mono in, mono out."""
    x = fade(x, 0, .02); h = ir(kind); n = len(x) + T(tail if tail is not None else len(h) / SR); y = ss.fftconvolve(x, h)[:n]; y = np.pad(y, (0, max(0, n - len(y)))) * wet; y[:len(x)] += x; return y
def verb2(x, kind="hall", wet=.3, tail=None):
    """Mono or stereo in, stereo out."""
    x = fade(np.atleast_2d(x), 0, .02); L, R = (x[0], x[0]) if len(x) == 1 else (x[0], x[1]); n = x.shape[-1] + T(tail if tail is not None else len(ir(kind)) / SR); o = np.zeros((2, n))
    for c, s in enumerate((L, R)):
        y = ss.fftconvolve(s, ir(kind, c + 1))[:n]; o[c, :len(y)] += y * wet; o[c, :len(s)] += s
    return o

# finishing -----------------------------------------------------------------------------------------------
def soft(x, d=1.5): return np.tanh(x * d) / np.tanh(d)
def trim(x, floor=-45, keep=.05):
    m = np.abs(x).max(axis=0) if x.ndim == 2 else np.abs(x); k = np.nonzero(m > m.max() * db(floor))[0]
    return x if len(k) == 0 else x[..., :min(x.shape[-1], k[-1] + T(keep))]
def kw(x):
    """K-weighting (BS.1770), near enough at 44.1 kHz."""
    return hp(shelf(x, 1500, 4.0), 38)
def lufs(x):
    x = np.atleast_2d(x); y = np.array([kw(c) for c in x]); b = T(.4); h = T(.1)
    if y.shape[-1] < b: y = np.pad(y, ((0, 0), (0, b - y.shape[-1])))
    P = np.array([(y[:, i:i + b] ** 2).mean(axis=1).sum() for i in range(0, y.shape[-1] - b + 1, h)]) + 1e-12; L = -.691 + 10 * np.log10(P)
    g = P[L > -70]; g = g if len(g) else P; rel = -.691 + 10 * np.log10(g.mean()) - 10; g2 = g[-.691 + 10 * np.log10(g) > rel]; return -.691 + 10 * np.log10(g2.mean())
def punch(x):
    """Loudest 100 ms, K-weighted, dB: how loud a short effect feels."""
    x = np.atleast_2d(x); y = np.array([kw(c) for c in x]); b = min(T(.1), y.shape[-1]); c = np.cumsum((y ** 2).sum(axis=0) / len(y)); return 10 * np.log10(((c[b - 1:] - np.concatenate([[0], c[:-b]])) / b).max() + 1e-12)
def limit(x, ceil=.708, rel=.06):
    m = np.abs(x).max(axis=0) if x.ndim == 2 else np.abs(x); g = np.minimum(1, ceil / (m + 1e-9)); la = T(.003)
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    g = minimum_filter1d(g, 2 * la + 1)
    k = np.exp(-1 / (rel * SR)); g = _rel(g, k); g = uniform_filter1d(g, la); y = x * g
    return np.clip(y, -ceil, ceil)
@njit(cache=True)
def _rel(g, k):
    o = g.copy(); s = 1.0
    for i in range(len(g)):
        s = g[i] if g[i] < s else 1 - (1 - s) * k if (1 - (1 - s) * k) < g[i] else g[i]; o[i] = s
    return o
def dc(x): return hp(x, 22, 2)

def save(name, x, q=.0, target=None, ceil=-3.0, tail_fade=.06, head_fade=.0008, tr=True):
    """target: punch loudness in dB the effect is brought to; the limiter keeps the peak at ceil."""
    x = np.asarray(x, float); x = np.stack([dc(c) for c in x]) if x.ndim == 2 else dc(x)
    if tr: x = trim(x)
    x = fade(x, head_fade, tail_fade); x = x / (np.abs(x).max() + 1e-9) * db(ceil)
    if target is not None:
        for _ in range(3):
            x = x * db(np.clip(target - punch(x), -30, 7)); x = limit(x, db(ceil))
        x = fade(x, head_fade, .004)
    abr(name, x, 60 if x.ndim == 2 else 40) if x.size > 1.6 * SR else write(name, x, q); return x
def saveloop(name, x, X=.5, q=.0, target=-20.0, ceil=-4.0):
    """x is one exact period. The file is one period plus X seconds of the next, so the player can cross over at leisure."""
    x = np.asarray(x, float); x = x - x.mean(axis=-1, keepdims=True); y = np.concatenate([x, x, x[..., :T(X)]], axis=-1); n = x.shape[-1]
    f = lambda c: hp(c, 25); y = np.stack([f(c) for c in y]) if y.ndim == 2 else f(y); y = y[..., n:]
    y = y * db(target - lufs(y)); m = np.abs(y).max()
    if m > db(ceil): y = np.tanh(y / db(ceil) * .9) / np.tanh(.9) * db(ceil) if m < db(ceil) * 1.6 else limit(np.concatenate([y, y], -1), db(ceil))[..., :y.shape[-1]]
    abr(name, y, 48) if name.startswith("amb_") else write(name, y, q); return y
def wrap(x, n):
    """Fold everything after n back onto the start: makes any ringing pattern periodic."""
    x = np.asarray(x, float); o = np.zeros(x.shape[:-1] + (n,))
    for i in range(0, x.shape[-1], n): s = x[..., i:i + n]; o[..., :s.shape[-1]] += s
    return o
def write(name, x, q):
    p = os.path.join(OUT, name + ".ogg"); t = p + ".tmp"
    d = x.T if x.ndim == 2 else x; d = np.asarray(d, np.float32)
    with sf.SoundFile(t, "w", SR, d.shape[1] if d.ndim == 2 else 1, format="OGG", subtype="VORBIS", compression_level=1 - q) as f:
        for i in range(0, len(d), 8192): f.write(d[i:i + 8192])   # libsndfile falls over on very long single writes
    os.replace(t, p)

def abr(name, x, kbps):
    """Long files go through ffmpeg at an average bitrate."""
    import subprocess
    d = (x.T if x.ndim == 2 else x[:, None]).astype("<f4"); p = os.path.join(OUT, name + ".ogg"); t = os.path.join(OUT, "..", "..", "..", "..", "..", "scratch", "audio", name + ".tmp.ogg")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", str(d.shape[1]), "-i", "-", "-c:a", "libvorbis", "-b:a", f"{kbps}k", t], input=d.tobytes(), check=True); os.replace(t, p)
