#!/usr/bin/env python3
"""A small offline synth. Standard library only.

    python3 tools/synth.py demo OUT      renders every instrument and a three-layer loop into OUT

    from synth import *                  (put tools/ on sys.path)
    save('Sfx/coin1.wav', mix((bell(hz('E6'), .6), 0), (bell(hz('B6'), .8), .07)))
    t = Track(8 * 4 * beat, loop=True); t.add(pluck(hz('A3'), 1.5), at=0, vol=.6, pan=-.3); t.reverb(.25, 1.8); t.save('Music/farm_0.wav')

Every sound is a list of floats at 44.1 kHz, about -1 to 1. A looping Track wraps tails and reverb round to the start, so loops have no seam.
stems() renders the layers of one song side by side, all the same length to the sample, and levels them together."""
import math, os, random, struct, subprocess, sys, wave
from array import array
from functools import lru_cache
S = 44100
TAU = 2 * math.pi
_N = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def hz(n):
    """'A4' is 440. 'C#3', 'Bb2' work; numbers are midi notes."""
    if isinstance(n, (int, float)): return 440 * 2 ** ((n - 69) / 12)
    return 440 * 2 ** ((midi(n) - 69) / 12)


def midi(n):
    k = _N[n[0].upper()]; i = 1
    while n[i] in '#b': k += 1 if n[i] == '#' else -1; i += 1
    return k + 12 * (int(n[i:]) + 1)


def scale(root, kind, step):
    """Midi note of a step of a scale, any octave: scale('D3', 'dorian', 9)."""
    s = {'major': (0, 2, 4, 5, 7, 9, 11), 'minor': (0, 2, 3, 5, 7, 8, 10), 'dorian': (0, 2, 3, 5, 7, 9, 10), 'lydian': (0, 2, 4, 6, 7, 9, 11), 'mixo': (0, 2, 4, 5, 7, 9, 10), 'penta': (0, 2, 4, 7, 9), 'minpenta': (0, 3, 5, 7, 10), 'harm': (0, 2, 3, 5, 7, 8, 11)}[kind]
    return midi(root) + 12 * (step // len(s)) + s[step % len(s)]


# ------------------------------------------------------------------ building blocks
def n(sec): return max(1, int(sec * S))


def env(sec, a=.005, d=.0, s=1.0, r=.05):
    """Attack, decay to s, hold, release. The release is inside the length, so nothing clicks."""
    N = n(sec); A = max(8, n(a)); R = min(N - 1, max(32, n(r))); D = n(d) if d else 0; out = [0.0] * N
    for i in range(N):
        v = i / A if i < A else 1 - (1 - s) * (i - A) / D if i < A + D else s
        k = (N - i) / R
        out[i] = v * k if k < 1 else v
    return out


def decay(sec, half=.2, a=.002):
    """Falls by half every `half` seconds, with a clean start and end."""
    N = n(sec); A = max(8, n(a)); k = .5 ** (1 / (half * S)); v = 1.0; out = [0.0] * N; R = min(N, 400)
    for i in range(N):
        out[i] = v * (i / A if i < A else 1); v *= k
    for i in range(R): out[N - 1 - i] *= i / R
    return out


@lru_cache(64)
def _table(shape, harm):
    T = 4096; t = [0.0] * T
    for h in range(1, harm + 1):
        a = {'saw': 1 / h, 'square': 1 / h if h % 2 else 0, 'tri': (1 if h % 4 == 1 else -1) / h / h if h % 2 else 0, 'soft': 1 / h ** 1.8, 'organ': (1, .7, .35, .5, 0, .2, 0, .25)[h - 1] if h <= 8 else 0, 'reed': (1 if h % 2 else .35) / h ** 1.2}[shape]
        if a:
            w = TAU * h / T
            for i in range(T): t[i] += a * math.sin(w * i)
    m = max(map(abs, t)); return [x / m for x in t]


def osc(f, sec, shape='sine', phase=0.0, bend=None, vib=0.0, vibhz=5.0, bright=1.0):
    """An oscillator without aliasing. bend(t) multiplies the pitch; vib is in semitones."""
    N = n(sec); T = 4096
    tab = _sine() if shape == 'sine' else _table(shape, max(1, min(64, int(S * .42 * bright / f))))
    p = phase * T; st = f * T / S
    if not bend and not vib: return [tab[int(p + st * i) & 4095] for i in range(N)]
    out = [0.0] * N; k = 1.0
    for i in range(N):
        if not i & 31:
            t = i / S; k = (bend(t) if bend else 1) * (2 ** (vib * min(1, t * 2.5) * math.sin(TAU * vibhz * t) / 12) if vib else 1)
        out[i] = tab[int(p) & 4095]; p += st * k
    return out


@lru_cache(1)
def _sine(): return [math.sin(TAU * i / 4096) for i in range(4096)]


def noise(sec, seed=1): r = random.Random(seed).random; return [r() * 2 - 1 for _ in range(n(sec))]


def lp(x, f, q=.7, f1=None): return svf(x, f, q, 'lp', f1)
def hp(x, f, q=.7, f1=None): return svf(x, f, q, 'hp', f1)
def bp(x, f, q=2, f1=None): return svf(x, f, q, 'bp', f1)


def svf(x, f0, q=.7, kind='lp', f1=None):
    """State variable filter. f1 makes it glide from f0 to f1."""
    a = b = 0.0; k = 1 / q; out = [0.0] * len(x); N = len(x); g = math.tan(math.pi * min(f0, S * .45) / S); c1 = 1 / (1 + g * (g + k))
    for i in range(N):
        if f1 and not i & 63: g = math.tan(math.pi * min(f0 * (f1 / f0) ** (i / N), S * .45) / S); c1 = 1 / (1 + g * (g + k))
        v0 = x[i]; v3 = v0 - b; v1 = c1 * (a + g * v3); v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b
        out[i] = v2 if kind == 'lp' else v1 * k if kind == 'bp' else v0 - k * v1 - v2
    return out


def mul(a, b): return [x * y for x, y in zip(a, b)] if not isinstance(b, (int, float)) else [x * b for x in a]


def mix(*parts):
    """mix((sound, at), (sound, at, volume), ...)"""
    N = max(n(p[1]) + len(p[0]) for p in parts); out = [0.0] * N
    for p in parts:
        o = n(p[1]) if p[1] > 0 else 0; g = p[2] if len(p) > 2 else 1
        for i, v in enumerate(p[0], o): out[i] += v * g
    return out


def drive(x, k=2.0): t = math.tanh; m = t(k); return [t(v * k) / m for v in x]
def norm(x, peak=.9): m = max(max(x), -min(x), 1e-9); return [v * peak / m for v in x]


def modes(f, parts, sec):
    """A struck object: parts are (ratio, loudness, half-life)."""
    N = n(sec); out = [0.0] * N
    for r, a, h in parts:
        w = TAU * f * r / S
        if f * r > S * .45: continue
        # A decaying sine by recursion, one multiply-add pair per sample.
        d = .5 ** (1 / (h * S)); c = 2 * d * math.cos(w); d2 = d * d; y1 = -a * math.sin(w) / d; y2 = -a * math.sin(2 * w) / d2
        for i in range(min(N, int(h * 11 * S))): y = c * y1 - d2 * y2; y2 = y1; y1 = y; out[i] += y
    R = min(N, 600)
    for i in range(24): out[min(i, N - 1)] *= i / 24
    for i in range(R): out[N - 1 - i] *= i / R
    return out


# ------------------------------------------------------------------ instruments
@lru_cache(512)
def pluck(f, sec=1.5, bright=.5, soft=.5, seed=3):
    """A plucked string (Karplus-Strong). soft 0 is a pick, 1 a thumb. Bright 0 to 1."""
    N = n(sec); p = S / f - .5; L = int(p); fr = p - L; r = random.Random(seed + int(f)); b = [r.random() * 2 - 1 for _ in range(L + 1)]
    for _ in range(1 + int(soft * 6)): b = [(b[i] + b[i - 1]) / 2 for i in range(L + 1)]
    m = sum(b) / len(b); b = [v - m for v in b]; damp = .5 ** (1 / (f * (.12 + 90 / f * .9 + bright * .4))); out = [0.0] * N; j = 0; last = 0.0; s = .5 + .45 * bright; L1 = L + 1
    for i in range(N):
        v = b[j]; k = j + 1 if j + 1 < L1 else 0; y = v + (b[k] - v) * (1 - fr); z = damp * (s * y + (1 - s) * last); last = y; b[j] = z; out[i] = v; j = k
    e = 700
    for i in range(min(e, N)): out[N - 1 - i] *= i / e
    return norm(out, .8)


@lru_cache(512)
def mallet(f, sec=1.2, hard=.4):
    """Marimba to glockenspiel, as hard goes from 0 to 1."""
    h = min(.5, 60 / f) + .06; x = modes(f, ((1, 1, h), (3.93, .22 + .3 * hard, h * .3), (9.2, .08 + .25 * hard, h * .12)), sec)
    return norm(mix((x, 0), (mul(lp(noise(.02, int(f)), 1500 + 5000 * hard), decay(.02, .004)), 0, .15 + .2 * hard)), .8)


@lru_cache(512)
def bell(f, sec=3.0, dark=.3):
    k = 1 - dark * .7; return norm(modes(f, ((.5, .25, sec * .22), (1, 1, sec * .16), (1.003, .4, sec * .16), (1.19, .4 * k, sec * .11), (1.56, .28 * k, sec * .09), (2.0, .5, sec * .08), (2.51, .3 * k, sec * .05), (2.66, .2 * k, sec * .05), (3.01, .3 * k, sec * .04), (4.17, .22 * k, sec * .025), (5.43, .15 * k, sec * .018)), sec), .8)


@lru_cache(256)
def pad(f, sec=4.0, bright=.4, a=.7, r=1.0, shape='saw', voices=4, seed=1):
    """Slow strings: detuned voices behind a filter that opens and closes."""
    q = random.Random(seed + int(f * 7)); x = [0.0] * n(sec)
    for v in range(voices):
        y = osc(f * 2 ** ((v - (voices - 1) / 2) * .10 / 12), sec, shape, q.random(), vib=.06, vibhz=3.5 + q.random() * 2, bright=.5)
        x = [i + j for i, j in zip(x, y)]
    return norm(mul(lp(x, 300 + 700 * bright + f * .6, .8, 500 + 2600 * bright + f), env(sec, a, 0, 1, r)), .7)


@lru_cache(256)
def bass(f, sec=.8, bright=.4, shape='saw'):
    x = [a * .6 + b for a, b in zip(osc(f, sec, shape, bright=.4), osc(f, sec))]; return norm(drive(mul(lp(x, 300 + 1800 * bright, .9, 120 + 300 * bright), env(sec, .006, .15, .7, .08)), 1.5), .8)


@lru_cache(256)
def keys(f, sec=1.6, bright=.4):
    """An electric piano: a sine whose edge fades."""
    N = n(sec); e = decay(sec, .35); w = TAU * f / S; w2 = w * 14; k = .8 + bright * 1.6; sn = math.sin; out = [0.0] * N
    for i in range(N): v = e[i]; out[i] = v * sn(w * i + k * v * sn(w * i) + .25 * bright * v ** 4 * sn(w2 * i))
    return norm(out, .8)


@lru_cache(256)
def lead(f, sec=.6, shape='reed', vib=.15, bright=.5): return norm(mul(lp(osc(f, sec, shape, vib=vib, bright=bright), 900 + 4000 * bright), env(sec, .03, .1, .8, .08)), .7)


@lru_cache(256)
def breath(f, sec=1.2, air=.25):
    """A flute, or an ocarina with more air."""
    e = env(sec, .07, .1, .85, .15); return norm(mix((mul(osc(f, sec, 'soft', vib=.18, bright=.3), e), 0), (mul(bp(noise(sec, int(f)), f * 2, 3), e), 0, air)), .7)


# ------------------------------------------------------------------ drums and effects
@lru_cache(32)
def kick(f=48, sec=.45, punch=.6): return norm(drive(mix((mul(osc(f, sec, bend=lambda t: 1 + 4 * punch * math.exp(-t * 38)), decay(sec, .09)), 0), (mul(noise(.01), decay(.01, .002)), 0, .25 * punch)), 1.6), .9)


@lru_cache(32)
def snare(sec=.3, tone=185, bright=.6): return norm(mix((mul(hp(noise(sec, 5), 900 + 1500 * bright), decay(sec, .05)), 0, .8), (modes(tone, ((1, 1, .05), (1.6, .6, .035)), sec), 0, .7)), .8)


@lru_cache(32)
def hat(sec=.08, open_=False): x = .35 if open_ else sec; return norm(mul(hp(noise(x, 8), 7000), decay(x, .09 if open_ else .018)), .6)


@lru_cache(32)
def shaker(sec=.09): return norm(mul(bp(noise(sec, 4), 5200, 1.2), env(sec, .03, 0, 1, .05)), .5)


@lru_cache(32)
def clap(sec=.3): b = mul(bp(noise(sec, 6), 1300, 1.1), decay(sec, .05)); return norm(mix((b[:n(.012)], 0), (b[:n(.012)], .012), (b, .025)), .8)


def burst(sec=.3, f0=4000, f1=400, q=1.0, seed=1): """A puff of noise: steam, dust, a splash."""; return norm(mul(bp(noise(sec, seed), f0, q, f1), decay(sec, sec / 5, .004)), .8)


def whoosh(sec=.6, lo=300, hi=2400, seed=2):
    a = bp(noise(sec, seed), lo, 1.4, hi); N = len(a); return norm([v * math.sin(math.pi * (i / N) ** .7) ** 2 for i, v in enumerate(a)], .7)


def impact(size=.5, stuff='stone', seed=1):
    """Something heavy lands. size 0 a pebble, 1 a building. stuff: stone, wood, metal, glass, snow, water."""
    s = .25 + size * 1.5; low = 150 * .28 ** size; r = random.Random(seed); body = mul(osc(low, s, bend=lambda t: 1 + 1.6 * math.exp(-t * 26)), decay(s, .05 + size * .18)); crack = mul(lp(noise(s, seed), 1200 + 5000 * (1 - size), .7, 200), decay(s, .02 + size * .10))
    m = {'stone': [(r.uniform(3, 14), .25, .012 + .03 * size) for _ in range(7)], 'wood': [(1.7, .7, .05), (2.9, .5, .035), (4.8, .35, .02), (7.1, .2, .015)], 'metal': [(r.uniform(3, 30), .3, .12 + .35 * size) for _ in range(12)], 'glass': [(r.uniform(18, 60), .25, .05 + r.random() * .1) for _ in range(16)], 'snow': [], 'water': []}[stuff]
    p = [(body, 0, .25 if stuff in ('glass', 'snow') else .9), (crack, 0, {'glass': .3, 'snow': .7, 'water': .8, 'metal': .3}.get(stuff, .55))]
    if m: p.append((norm(modes(low * (1 if stuff != 'wood' else 2), m, s), .8), .001, .6 if stuff in ('metal', 'glass') else .4))
    if stuff in ('stone', 'glass') and size > .3:   # what falls off afterwards
        for _ in range(int(6 + size * 16)): f = r.uniform(500, 2500) * (3 if stuff == 'glass' else 1); p.append((modes(f, ((1, 1, .012), (2.3, .5, .008)), .1), r.uniform(.05, s * .8), .16 * r.random()))
    if stuff == 'water': p += [(modes(r.uniform(400, 1400), ((1, 1, .02),), .12), r.uniform(.03, s * .7), .2 * r.random()) for _ in range(14)]
    return norm(drive(mix(*p), 1.4), .92)


def click(f=1800, sec=.05): return norm(mix((modes(f, ((1, 1, .006), (2.7, .4, .003)), sec), 0), (mul(noise(sec, 2), decay(sec, .002)), 0, .2)), .5)
def coin(f=1320): return norm(mix((modes(f, ((1, 1, .07), (2.76, .4, .04), (5.4, .2, .02)), .5), 0), (modes(f * 1.5, ((1, 1, .12), (2.76, .3, .05)), .7), .06)), .7)
def rise(f=220, sec=.5, by=2.0): return norm(mul(osc(f, sec, 'soft', bend=lambda t: by ** (t / sec), bright=.3), env(sec, .02, 0, 1, .15)), .7)


def wind(sec=8.0, f=420, seed=3, gust=.6):
    """A loop of weather. Also surf and fire: change f."""
    X = .8; x = noise(sec + X, seed); r = random.Random(seed); w = [(k, r.random() * TAU, r.random()) for k in (1, 2, 3, 5)]; T = sum(a for *_, a in w)
    def g(t): return .5 + .5 * sum(a * math.sin(TAU * k * t / sec + p) for k, p, a in w) / T
    y = bp(x, f, .8); z = bp(x, f * 2.7, 1.6); N = n(sec); out = [0.0] * N; c = n(X)
    for i in range(N + c):
        if not i & 63: e = 1 - gust + gust * g(i / S); e2 = e * e
        v = y[i] * e + z[i] * e2 * .5; k = min(1, i / c, (N + c - i) / c); out[i % N] += v * math.sin(k * math.pi / 2)
    return norm(out, .6)


# ------------------------------------------------------------------ mixing down
class Track:
    def __init__(self, sec, loop=False, tail=2.0):
        self.N = n(sec); self.loop = loop; m = self.N if loop else self.N + n(tail); self.L = array('d', bytes(8 * m)); self.R = array('d', bytes(8 * m))

    def add(self, x, at=0.0, vol=1.0, pan=0.0):
        """pan -1 left to 1 right. Past the end of a loop it carries on at the start."""
        a = math.cos((pan + 1) * math.pi / 4) * vol * 1.2; b = math.sin((pan + 1) * math.pi / 4) * vol * 1.2; o = int(round(at * S)); M = len(self.L); L = self.L; R = self.R; i = 0
        if not self.loop and o + len(x) > M: x = x[:max(0, M - o)]
        while i < len(x):
            p = (o + i) % M; k = min(len(x) - i, M - p); s = x[i:i + k]
            L[p:p + k] = array('d', [u + v * a for u, v in zip(L[p:p + k], s)]); R[p:p + k] = array('d', [u + v * b for u, v in zip(R[p:p + k], s)]); i += k
        return self

    def reverb(self, wet=.25, sec=1.8, dark=.4, pre=.015): self.L, self.R = reverb(self.L, self.R, wet, sec, dark, pre, self.loop); return self

    def echo(self, t, fb=.35, wet=.3):
        """Ping-pong delay."""
        for k in range(1, 6):
            g = wet * fb ** (k - 1); src = (self._dryL, self._dryR) if k > 1 else (array('d', self.L), array('d', self.R)); self._dryL, self._dryR = src; m = [(a + b) / 2 for a, b in zip(*src)]; self.add(m if self.loop else m[:self.N], t * k, g, .7 if k % 2 else -.7)
        return self

    def save(self, path, loud=-18.0, gain=None): return save(path, (self.L, self.R), loud, gain)


def reverb(L, R, wet=.25, sec=1.8, dark=.4, pre=.015, loop=False):
    """A feedback network of four delays behind two diffusers. For a loop it goes round twice, so that the tail is already there at the start."""
    M = len(L); D = [1493, 1789, 2137, 2579]; g = [10 ** (-3 * d / S / sec) for d in D]; b = [[0.0] * d for d in D]; ix = [0] * 4; lo = [0.0] * 4; ap = [[0.0] * 347, [0.0] * 521]; pa = [0, 0]; P = n(pre); pb = [0.0] * P; pi = 0; oL = array('d', L); oR = array('d', R); c = 1 - dark * .8; b0, b1, b2, b3 = b; i0 = i1 = i2 = i3 = 0; l0 = l1 = l2 = l3 = 0.0; a0, a1 = ap; j0 = j1 = 0; g0, g1, g2, g3 = g; w = wet * .9; first = max(0, M - int(sec * 1.2 * S)) if loop else 0
    for turn in ((0, 1) if loop else (1,)):
        for i in range(first if turn == 0 else 0, M):
            x = pb[pi]; pb[pi] = (L[i] + R[i]) * .35; pi = pi + 1 if pi + 1 < P else 0
            v = a0[j0]; y = v - .6 * x; a0[j0] = x + .6 * y; j0 = j0 + 1 if j0 < 346 else 0; v = a1[j1]; x = v - .6 * y; a1[j1] = y + .6 * x; j1 = j1 + 1 if j1 < 520 else 0
            p = b0[i0]; q = b1[i1]; r = b2[i2]; s = b3[i3]; l0 += (p - l0) * c; l1 += (q - l1) * c; l2 += (r - l2) * c; l3 += (s - l3) * c; h = (l0 + l1 + l2 + l3) * .5
            b0[i0] = x + (l0 - h) * g0; b1[i1] = x + (l1 - h) * g1; b2[i2] = x + (l2 - h) * g2; b3[i3] = x + (l3 - h) * g3
            i0 = i0 + 1 if i0 < 1492 else 0; i1 = i1 + 1 if i1 < 1788 else 0; i2 = i2 + 1 if i2 < 2136 else 0; i3 = i3 + 1 if i3 < 2578 else 0
            if turn: oL[i] += (p + r) * w; oR[i] += (q + s) * w
    return oL, oR


def loudness(*ch):
    """RMS in dB of the parts that are not quiet. Close enough to LUFS to match sounds with each other."""
    B = 4410; e = [sum(sum(v * v for v in c[i:i + B]) for c in ch) / len(ch) / B for i in range(0, max(1, len(ch[0]) - B + 1), B)] or [sum(v * v for v in ch[0]) / len(ch[0])]; t = max(e) * .03; e = [x for x in e if x > t] or [1e-9]; return 10 * math.log10(sum(e) / len(e) + 1e-12)


def save(path, x, loud=-18.0, gain=None):
    """Mono list or (left, right). loud is the target loudness; a soft ceiling keeps peaks under -1 dB. .ogg needs ffmpeg. Returns the gain it used."""
    ch = x if isinstance(x, tuple) else (x,); g = gain if gain is not None else 10 ** ((loud - loudness(*ch)) / 20); os.makedirs(os.path.dirname(path) or '.', exist_ok=True)
    def lim(v): a = abs(v); return v if a < .7 else math.copysign(.7 + .19 * math.tanh((a - .7) / .19), v)
    r = random.Random(1).random; ch = [[int(max(-32767, min(32767, lim(v * g) * 32767 + r() - r()))) for v in c] for c in ch]; w = path if path.endswith('.wav') else path + '.tmp.wav'; f = wave.open(w, 'wb'); f.setnchannels(len(ch)); f.setsampwidth(2); f.setframerate(S); f.writeframes(array('h', ch[0] if len(ch) == 1 else [v for p in zip(*ch) for v in p]).tobytes()); f.close()
    if w != path: subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', w, '-c:a', 'libvorbis', '-q:a', '5', path], check=True); os.remove(w)
    return g


def _one(a): f, i = a; t = f(); return i, t.L, t.R


def stems(name, layers, loud=-18.0):
    """layers is a list of functions, each returning a Track of the same length. Writes name_0.wav, name_1.wav ... with one shared gain, so the full mix has the loudness you asked for."""
    import multiprocessing as mp
    with mp.get_context('fork').Pool(min(len(layers), max(2, (os.cpu_count() or 4) // 4))) as p: r = sorted(p.map(_one, [(f, i) for i, f in enumerate(layers)], 1))
    assert len({len(x[1]) for x in r}) == 1, 'layers differ in length'; al = [sum(v) for v in zip(*[x[1] for x in r])]; ar = [sum(v) for v in zip(*[x[2] for x in r])]; g = 10 ** ((loud - loudness(al, ar)) / 20); pk = max(max(al), -min(al), max(ar), -min(ar)) * g; g *= min(1, 1.1 / pk)
    for i, l, q in r: save(f'{name}_{i}.wav', (l, q), gain=g)
    save(f'{name}_mix.wav', (al, ar), gain=g); print(f'{name}: {len(r)} layers, {len(al) / S:.2f} s, peak {20 * math.log10(max(1e-9, pk * min(1, 1.1 / pk))):.1f} dB')


# ------------------------------------------------------------------ a worked example
B = 60 / 92; BARS = 8; CH = [('D3', (0, 2, 4)), ('B2', (0, 2, 4)), ('G2', (0, 2, 4)), ('A2', (0, 2, 4))]; ROOT = (0, -2, -4, -3)


def _pads():
    t = Track(BARS * 4 * B, True)
    for b in range(BARS):
        for k in (0, 2, 4, 6): t.add(pad(hz(scale('D3', 'major', ROOT[b % 4] + k)), 4 * B + 1.2, .35, .8, 1.2), b * 4 * B, .22, (k - 3) / 5)
        t.add(bass(hz(scale('D2', 'major', ROOT[b % 4])), 3 * B, .2), b * 4 * B, .35)
    return t.reverb(.3, 2.4)


def _tune():
    t = Track(BARS * 4 * B, True); r = random.Random(4); P = (0, 4, 7, 9, 7, 4, 2, 4)
    for i in range(BARS * 8):
        if r.random() < .82: t.add(pluck(hz(scale('D4', 'major', ROOT[i // 8 % 4] + P[i % 8])), 1.6, .5), i * B / 2 + r.uniform(0, .012), .34 * (1.2 if i % 4 == 0 else .85), .35 * math.sin(i))
    return t.echo(B * .75, .4, .2).reverb(.22, 1.8)


def _band():
    t = Track(BARS * 4 * B, True); r = random.Random(7)
    for i in range(BARS * 16):
        s = i * B / 4 + (.02 if i % 2 else 0)
        if i % 16 in (0, 7, 10): t.add(kick(), s, .55)
        if i % 8 == 4: t.add(clap(), s, .28)
        t.add(shaker(), s, .16 * (1 if i % 4 == 2 else .55), .3)
    for i, k in enumerate((9, 11, 12, 11, 9, 7, 8, 9)): t.add(mallet(hz(scale('D4', 'major', k)), 1.4, .5), i * 4 * B, .4, -.2); t.add(bell(hz(scale('D5', 'major', k - 7)), 3), i * 4 * B + 2.5 * B, .14, .4)
    return t.reverb(.18, 1.6)


def demo(out):
    s = {'pluck': lambda: pluck(hz('A3'), 1.6), 'mallet': lambda: mallet(hz('A4')), 'bell': lambda: bell(hz('A4')), 'pad': lambda: pad(hz('A3'), 3), 'bass': lambda: bass(hz('A1')), 'keys': lambda: keys(hz('A3')), 'lead': lambda: lead(hz('A4')), 'breath': lambda: breath(hz('A4')), 'kick': kick, 'snare': snare, 'hat': hat, 'clap': clap, 'burst': burst, 'whoosh': whoosh, 'click': click, 'coin': coin, 'rise': rise, 'wind': wind}
    for k, f in s.items(): save(f'{out}/{k}.wav', f(), -20)
    for k in ('stone', 'wood', 'metal', 'glass', 'snow', 'water'):
        for i, z in enumerate((.15, .5, .95), 1): save(f'{out}/hit_{k}{i}.wav', impact(z, k, i), -18)
    stems(f'{out}/demo', [_pads, _tune, _band])


if __name__ == '__main__':
    if len(sys.argv) > 2 and sys.argv[1] == 'demo': demo(sys.argv[2])
    else: print(__doc__)
