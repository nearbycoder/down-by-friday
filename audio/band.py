"""The Tanner's Row Works Band: every player is a few lines of additive or modal synthesis, with breath, hands and slightly loose timing."""
from dsp import *

NOTE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
def midi(s):
    p = NOTE[s[0]]; i = 1
    while i < len(s) and s[i] in "#b": p += 1 if s[i] == "#" else -1; i += 1
    return p + 12 * (int(s[i:]) + 1)
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)

@njit(cache=True, fastmath=True)
def _reed(n, f, fm, amp, bright, form):
    """Harmonics in lockstep; the louder it is blown the slower they fall away. That is most of what makes brass brass."""
    out = np.zeros(n); p = 0.0; K = len(form)
    for i in range(n):
        p += 2 * np.pi * f * fm[i] / 44100.0; c = 2 * np.cos(p); s0 = 0.0; s1 = np.sin(p); g = 1.0; y = 0.0; b = bright[i]
        for k in range(K): y += s1 * g * form[k]; g *= b; s2 = c * s1 - s0; s0 = s1; s1 = s2
        out[i] = y * amp[i]
    return out

# formants (Hz, width, gain), rolloff, brightness soft/loud, attack, release, vibrato cents, breath
WIND = {
    "cornet":    dict(F=[(1150, 650, 1.5), (2300, 800, .5)], cut=5200, b=(.47, .78), a=.030, r=.075, vib=9, br=.010, o=0),
    "muted":     dict(F=[(1750, 420, 3.2), (3000, 500, 1.2), (480, 200, -.45)], cut=5200, b=(.52, .78), a=.026, r=.07, vib=10, br=.012, o=0),
    "flugel":    dict(F=[(620, 420, 1.0)], cut=2400, b=(.38, .65), a=.042, r=.10, vib=8, br=.014, o=0),
    "horn":      dict(F=[(430, 260, 1.1)], cut=1900, b=(.42, .70), a=.048, r=.11, vib=3, br=.010, o=0),
    "euph":      dict(F=[(360, 240, .9), (850, 380, .35)], cut=1900, b=(.42, .70), a=.045, r=.10, vib=9, br=.010, o=0),
    "tuba":      dict(F=[(210, 150, .9), (430, 200, .4)], cut=950, b=(.44, .68), a=.042, r=.09, vib=0, br=.012, o=0),
}
_c = {}
def wind(name, m, dur, vel, r, slur=False, swell=0.0):
    p = WIND[name]; f = hz(m); rel = p["r"]; n = T(dur + rel * 4); t = np.arange(n) / SR; K = max(4, min(30, int(8500 / f))); k = np.arange(1, K + 1) * f
    form = np.ones(K)
    for F, W, g in p["F"]: form += g * np.exp(-((k - F) / W) ** 2)
    form = np.maximum(form, .05) / (1 + (k / p["cut"]) ** 4)
    a = p["a"] * (1.7 - .8 * vel) * (.75 if slur else 1); e = np.clip(t / a, 0, 1); e = e * e * (3 - 2 * e)
    if not slur: e *= 1 + .16 * np.exp(-((t - a) / .035) ** 2)                       # the front of the note speaks, then settles
    e *= .93 + .07 * np.exp(-t / .5) if swell == 0 else 1 + swell * np.sin(np.pi * np.clip(t / max(dur, .1), 0, 1))
    off = np.clip((t - dur) / rel, 0, 4); e *= np.exp(-off * 2.2) * np.clip((dur + rel * 4 - t) / .02, 0, 1)
    wob = lp(r.standard_normal(n), 7, 1); wob /= np.abs(wob).max() + 1e-9
    onset = np.clip((t - .28) / .35, 0, 1); cents = -(9 if slur else 22) * np.exp(-t / .028) + p["vib"] * onset * np.sin(PI2 * (5.1 + r.uniform(-.2, .3)) * t + r.uniform(0, 6)) + 3.5 * wob + r.normal(0, 2.2)
    b = p["b"][0] + (p["b"][1] - p["b"][0]) * np.clip(vel * e, 0, 1.15) ** 1.3 * (1 + .03 * wob); y = _reed(n, f, 2 ** (cents / 1200), e, np.clip(b, 0, .9), form)
    y /= np.sqrt((y[T(a):T(a) + max(400, T(min(dur, .5)))] ** 2).mean()) + 1e-9
    nz = bp(r.standard_normal(n), max(200, f), min(6000, f * 7), 1); y += nz / (nz.std() + 1e-9) * e * p["br"] * 1.6
    if not slur: m2 = min(n, T(.03)); y[:m2] += bp(r.standard_normal(m2), f * 1.2, f * 5, 1) * np.hanning(m2) * .16 * vel
    return y * vel ** 1.25 * .2

def harmonium(m, dur, vel, r):
    f = hz(m); n = T(dur + .35); t = np.arange(n) / SR; K = max(5, min(26, int(6500 / f))); k = np.arange(1, K + 1) * f; form = (1 + .9 * np.exp(-((k - 700) / 420) ** 2) + .4 * np.exp(-((k - 1600) / 500) ** 2)) / (1 + (k / 2600) ** 3)
    e = np.clip(t / .13, 0, 1) ** 1.4 * np.clip((dur + .3 - t) / .3, 0, 1) ** 1.3 * (1 + .05 * np.sin(PI2 * .37 * t + r.uniform(0, 6))); o = 0
    for c, g, q in ((-2.6, .5, 1), (3.1, .5, 1), (1.0, .16, 2)): o = o + g * _reed(n, f * q, 2 ** ((c + 1.2 * np.sin(PI2 * .5 * t + c)) / 1200), e, np.full(n, .80 if q == 1 else .6), form)
    o /= o.std() + 1e-9; return (o + .02 * bp(r.standard_normal(n), 500, 3500, 1) * e) * vel * .16

@njit(cache=True, fastmath=True)
def _strings(n, f, a, d1, d2, mix, ph, glide, gt):
    out = np.zeros(n)
    for k in range(len(f)):
        if f[k] > 11000: continue
        g1 = a[k] * (1 - mix); g2 = a[k] * mix; r1 = np.exp(-1 / (d1[k] * 44100)); r2 = np.exp(-1 / (d2[k] * 44100)); p = ph[k]; w = 2 * np.pi * f[k] / 44100; gl = glide; gr = np.exp(-1 / (gt * 44100))
        for i in range(n):
            p += w * (1 + gl); gl *= gr; out[i] += np.sin(p) * (g1 + g2); g1 *= r1; g2 *= r2
            if g1 + g2 < 1e-6: break
    return out
def piano(m, dur, vel, r, old=1.0):
    """An upright that has lived in a damp hall: three strings slightly apart, felt gone hard, a warm box."""
    key = ("p", m, int(vel * 8), int(old * 10))
    if key not in _c:
        q = rng("piano", m); f = hz(m); n = T(min(5.0, 1.6 + 3.6 * (60 / max(m, 24)) ** 1.6)); K = max(3, min(26, int(8200 / f))); k = np.arange(1, K + 1); B = 2.6e-4 * 2 ** ((m - 60) / 12 * .9) + 7e-5; v = (int(vel * 8) + .5) / 8
        a = np.abs(np.sin(np.pi * k * .118)) ** .7 / k ** .75 * np.exp(-k * f / (900 + 2300 * v)); a[0] *= .55 if m < 45 else 1; d = np.clip(3.4 * (130 / f) ** .5, .25, 5) / (1 + (k * f / 1700) ** 1.05); fk = k * f * np.sqrt(1 + B * k * k); y = np.zeros(n); det = (-1.1, .2, 1.2) if m > 40 else (-.5, .6)
        for c in det: y += _strings(n, fk * 2 ** ((c * old + q.normal(0, .15)) / 1200), a, d * .35, d * 1.25, .42, q.uniform(0, .5, K), 0.0, .01)
        y /= np.abs(y).max() + 1e-9; h = min(n, T(.09)); y[:h] += modal(h, np.array([95, 182, 310, 520]) * q.uniform(.96, 1.04), [.10, .09, .06, .04], [.022, .018, .012, .008]) * v + lp(q.standard_normal(h), 1500) * ex(h, .004) * .05 * v
        y = peak(peak(y, 190, 1.0, 2.5), 2800, .8, -3.5); y[:T(.0012)] *= np.linspace(0, 1, T(.0012)); _c[key] = y
    y = _c[key]; n = min(len(y), T(dur + .30)); y = y[:n].copy(); e = np.ones(n); a = T(dur); 
    if n > a: e[a:] = np.exp(-np.arange(n - a) / (.085 * SR)) * np.linspace(1, 0, n - a) ** .3
    y *= e; y[-min(n, 200):] *= np.linspace(1, 0, min(n, 200)); return y * (.25 + .75 * vel) * vel * .62
def bass(m, dur, vel, r):
    f = hz(m); n = T(min(2.6, dur + .22)); K = min(16, int(2400 / f)); k = np.arange(1, K + 1); a = np.abs(np.sin(np.pi * k * .22)) / k ** 1.05 * np.exp(-k * f / (420 + 520 * vel)); d = np.clip(1.25 * (55 / f) ** .4, .3, 2) / (1 + (k - 1) * .33)
    y = _strings(n, k * f * np.sqrt(1 + 1.2e-4 * k * k), a, d * .4, d * 1.1, .6, r.uniform(0, .4, K), .010 * vel, .03); y = peak(peak(y, 105, 1.2, 3), 210, 1.4, 2.5); y /= np.abs(y).max() + 1e-9
    h = T(.05); y[:h] += bp(r.standard_normal(h), 120, 1100, 1) * ex(h, .007) * .22 * vel; y[:T(.003)] *= np.linspace(0, 1, T(.003)); e = np.ones(n); a = T(dur); e[a:] = np.exp(-np.arange(n - a) / (.05 * SR)) if n > a else 1; y = y * e; y[-300:] *= np.linspace(1, 0, 300); return y * vel * .55
def glock(m, dur, vel, r): f = hz(m); return modal(T(1.6), f * np.array([1, 2.756, 5.404]), np.array([.8, .22, .07]) * vel, [.42, .16, .06], r) * .30
def drum(kind, vel, r):
    if kind == "kick": n = T(.4); return (thump(n, 105, 52, .016, .11, drive=1.4) + .04 * lp(r.standard_normal(n), 900) * ex(n, .006)) * vel * .6
    if kind == "tap": n = T(.22); return (hp(lp(r.standard_normal(n), 6000), 900) * ex(n, .024) * .30 + modal(n, [196, 322, 455], [.22, .15, .08], [.05, .035, .02], r)) * vel * .5
    if kind == "swish": n = T(.42); t = np.arange(n) / n; return bp(r.standard_normal(n), 1300, 6200, 1) * np.sin(np.pi * t ** .7) ** 1.6 * vel * .085
    if kind == "hat": n = T(.09); return hp(r.standard_normal(n), 5200) * ex(n, .014) * vel * .07
    if kind == "snare": n = T(.25); return (bp(r.standard_normal(n), 900, 6500, 1) * ex(n, .045) * .38 + modal(n, [188, 331], [.35, .2], [.05, .03], r)) * vel * .45
    if kind == "bassdrum": n = T(1.0); return (thump(n, 74, 43, .03, .28, drive=1.5) + .06 * lp(r.standard_normal(n), 500) * ex(n, .02)) * vel * .75
    if kind == "cymbal": n = T(2.4); t = np.arange(n) / SR; return hp(r.standard_normal(n), 2600) * np.minimum(1, t / .01) * np.exp(-t / .55) * vel * .10
    if kind == "swell": n = T(1.7); t = np.arange(n) / n; return hp(lp(r.standard_normal(n), 8000), 2200) * t ** 2.6 * np.clip((1 - t) / .02, 0, 1) * vel * .10
    if kind == "wood": n = T(.12); return modal(n, [880, 1420, 2280], [.6, .3, .1], [.018, .012, .006], r) * vel * .26
    if kind == "anvil": n = T(1.2); f = 740 * r.uniform(.992, 1.008); return modal(n, f * np.array([1, 1.51, 2.27, 2.94, 3.61]), [.4, .4, .25, .16, .08], [.22, .26, .16, .1, .05], r) * vel * .20
    if kind == "clank": n = T(.5); f = 246 * r.uniform(.98, 1.02); return (modal(n, f * np.array([1, 1.62, 2.44, 3.8]), [.5, .4, .25, .1], [.09, .07, .05, .03], r) + thump(n, 120, 60, .01, .04) * .3) * vel * .34
    if kind == "steam": n = T(.5); t = np.arange(n) / n; return bp(r.standard_normal(n), 1700, 7000, 1) * np.exp(-t * 6) * np.minimum(1, t * 30) * vel * .10
    if kind == "tri": n = T(1.4); return modal(n, np.array([2210, 3870, 5630, 7240]), [.3, .3, .2, .1], [.4, .35, .25, .15], r) * vel * .09
    raise KeyError(kind)

# harmony --------------------------------------------------------------------------------------------------
QUAL = {"": [0, 4, 7], "m": [0, 3, 7], "7": [0, 4, 7, 10], "m7": [0, 3, 7, 10], "maj7": [0, 4, 7, 11], "6": [0, 4, 7, 9], "m6": [0, 3, 7, 9], "dim": [0, 3, 6], "m7b5": [0, 3, 6, 10], "dim7": [0, 3, 6, 9], "7sus": [0, 5, 7, 10], "sus": [0, 5, 7], "add9": [0, 4, 7, 14], "m9": [0, 3, 7, 10, 14], "9": [0, 4, 7, 10, 14], "maj9": [0, 4, 7, 11, 14], "7b9": [0, 4, 7, 10, 13], "5": [0, 7]}
def chord(s, tr=0):
    """-> (bass pitch class, root pitch class, pitch classes)"""
    b = None
    if "/" in s: s, b = s.split("/")
    i = 2 if len(s) > 1 and s[1] in "#b" else 1; root = (midi(s[:i] + "0") + tr) % 12; q = QUAL[s[i:]]; return ((midi(b + "0") + tr) % 12 if b else root, root, [(root + x) % 12 for x in q])
def voicelead(chords, k=3, lo=55, hi=74, start=None):
    """Smoothest path through the chords for k voices: small steps, no parallel fifths or octaves, no crossing, third always there."""
    from itertools import product
    prev = start; out = []
    for (b, root, pcs) in chords:
        need = [pcs[1]] + ([pcs[3]] if len(pcs) > 3 and k > 2 else []); opts = [m for m in range(lo, hi + 1) if m % 12 in pcs]; best = None
        def rec(v):
            if len(v) == k: yield v; return
            for m in opts:
                if (not v or 2 < m - v[-1] <= 12): yield from rec(v + [m])
        for v in rec([]):
            p = [m % 12 for m in v]
            if any(x not in p for x in need): continue
            c = abs(np.mean(v) - (lo + hi) / 2) * .25 + (0 if len(set(p)) == min(k, len(set(pcs))) else 2.5)
            if prev:
                c += sum(abs(x - y) + (3 if abs(x - y) > 5 else 0) for x, y in zip(v, prev))
                for i in range(k):
                    for j in range(i): c += 9 if (v[i] - v[j]) % 12 in (0, 7) and (prev[i] - prev[j]) % 12 == (v[i] - v[j]) % 12 and v[i] != prev[i] else 0
            if best is None or c < best[0]: best = (c, v)
        prev = best[1]; out.append(prev)
    return out
def bassline(chords, lo=33, hi=48):
    o = []; p = (lo + hi) // 2
    for (b, _, _) in chords: c = [m for m in range(lo, hi + 1) if m % 12 == b]; p = min(c, key=lambda m: abs(m - p) + .1 * abs(m - (lo + hi) / 2)); o.append(p)
    return o
def below(m, pcs, scale, lo=3, hi=9):
    """The second cornet: a chord note a third to a sixth under the tune, else the nearest in the scale."""
    c = [x for x in range(m - hi, m - lo + 1) if x % 12 in pcs]; return max(c, key=lambda x: -abs((m - x) - 4)) if c else max(x for x in range(m - hi, m - lo + 1) if x % 12 in scale)

class Stem:
    """One stereo stem: notes go in dry by section of the hall, the hall goes on at the end."""
    def __init__(s, L, seed, tail=3.0): s.L = L; s.n = T(L); s.N = s.n + T(tail); s.dry = np.zeros((2, s.N)); s.send = np.zeros((2, s.N)); s.r = rng("stem", seed)
    def put(s, x, at, pan=.5, g=1.0, wet=.3):
        at = max(0.0, at); l = np.cos(pan * np.pi / 2) * 1.2 * g; r = np.sin(pan * np.pi / 2) * 1.2 * g; i = T(at)
        for c, a in ((0, l), (1, r)): add(s.dry[c], x, i, a); add(s.send[c], x, i + T(.0006 * c), a * wet)
    def out(s, kind="hall", hpf=30):
        w = np.array([ss.fftconvolve(s.send[c], ir(kind, c + 1))[:s.N] + .35 * ss.fftconvolve(s.send[1 - c], ir(kind, 4 + c))[:s.N] for c in range(2)]); w = np.array([hp(c, 140) for c in w]); y = s.dry + w
        y = np.array([hp(c, hpf) for c in y]); e = np.ones(s.N); m = T(.8); e[-m:] = .5 + .5 * np.cos(np.pi * np.arange(m) / m); return y * e
