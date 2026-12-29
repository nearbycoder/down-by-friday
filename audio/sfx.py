"""Every effect in the game. Run: python sfx.py [name-prefix ...]   Files: <name>_<1..n>.ogg, loops: loop_<name>.ogg, places: amb_<name>.ogg"""
import sys, time
from multiprocessing import Pool
from dsp import *

JOBS = {}
def job(name, n=1):
    def d(f): JOBS[name] = (f, n); return f
    return d
def norm(x): return x / (np.abs(x).max() + 1e-9)
MATS = ["brick", "plaster", "timber", "concrete", "steel", "glass", "tile", "stone"]

# ---- the ball meets the wall ------------------------------------------------------------------------------
def ball_iron(n, r, g=1.0):
    """The ball itself: a dull cast-iron 'tonk' and its shackle rattling after."""
    f = np.array([212, 388, 655, 1010, 1420, 2070]) * r.uniform(.96, 1.05); y = modal(n, f, np.array([.5, .7, .5, .3, .2, .1]) * g, [.11, .075, .055, .04, .03, .02], r)
    for k in range(int(r.integers(2, 4))): add(y, grains(T(.25), "steel", [0.0], [.12 * g], [r.uniform(.8, 1.2)], r), float(r.uniform(.05, .24)))
    return y
HIT = {  # low thump level, start and end pitch, decay; crunch band, crunch decay, crunch level; debris rate, tau, size
    "brick": (1.0, 135, 52, .13, 350, 3200, .055, 1.0, 75, .30, 1.15), "plaster": (.65, 120, 62, .08, 180, 2100, .075, 1.1, 60, .28, 1.0),
    "timber": (.8, 150, 66, .11, 260, 2600, .035, .75, 24, .26, 1.1), "concrete": (1.25, 110, 38, .19, 160, 2600, .06, 1.0, 55, .34, 1.35),
    "steel": (.9, 130, 48, .13, 500, 4200, .018, .5, 7, .3, 1.2), "glass": (.5, 140, 70, .06, 1800, 9500, .03, .9, 95, .30, 1.0),
    "tile": (.55, 135, 68, .07, 900, 6500, .03, .8, 70, .30, 1.0), "stone": (1.15, 118, 44, .17, 240, 2900, .05, .95, 48, .32, 1.35)}
def body(mat, n, r):
    u = r.uniform(.93, 1.08)
    if mat == "timber":
        f = np.array([118, 197, 312, 455, 690, 980, 1370]) * u; y = modal(n, f, [.7, .9, .75, .6, .4, .28, .16], [.10, .085, .065, .05, .035, .025, .018], r)
        for k in range(int(r.integers(3, 7))): add(y, crackle(T(.03), r, 2500, .0012) * ex(T(.03), .006), float(.004 + r.exponential(.03)), r.uniform(.3, .8))   # splinters
        return y
    if mat == "steel":
        f = np.array([96, 171, 263, 402, 561, 744, 1003, 1390, 1822, 2480, 3310, 4120]) * u * r.uniform(.985, 1.015, 12)
        y = modal(n, f, np.array([.5, .7, .8, .7, .6, .5, .42, .3, .22, .14, .09, .05]), np.array([.5, .62, .55, .5, .42, .36, .3, .24, .18, .13, .09, .06]) * r.uniform(.8, 1.2, 12), r)
        return y + modal(n, f * 1.0065, .3 * np.array([.5, .7, .8, .7, .6, .5, .42, .3, .22, .14, .09, .05]), .4, r)
    if mat in ("brick", "stone", "concrete"):
        s = {"brick": 1.25, "stone": 1.0, "concrete": .78}[mat]; f = np.array([165, 287, 431, 640, 905, 1340]) * s * u
        return modal(n, f, [.8, .8, .6, .45, .3, .16], np.array([.045, .035, .026, .018, .012, .008]), r)
    if mat == "plaster": return modal(n, np.array([140, 233, 371, 540]) * u, [.6, .6, .4, .3], [.04, .03, .02, .012], r)
    if mat == "tile": return grains(n, "tile", .001 + r.exponential(.012, 14), r.uniform(.2, .8, 14), r.uniform(.8, 1.5, 14), r)
    return grains(n, "glass", .001 + r.exponential(.018, 26), r.uniform(.15, .7, 26), r.uniform(.8, 1.7, 26), r)
def crunch(n, r, a, b, d, dens=2600):
    w = crackle(n, r, dens * np.exp(-np.arange(n) / (d * 1.4 * SR)) + 20, .0018); w = w / (np.abs(w).max() + 1e-9)
    v = white(n, r) * ex(n, d * .55) * .28; return bp(w + v, a, b, 1)
def hit(mat, i):
    r = rng("hit", mat, i); L, f0, f1, dec, a, b, cd, cl, rate, tau, big = HIT[mat]; n = T(1.5 if mat != "steel" else 2.2)
    click = np.zeros(n); k = T(.0035); click[:k] = bp(white(k, r), 900, 7500, 1) * ex(k, .0009)
    y = thump(n, f0 * r.uniform(.94, 1.08), f1 * r.uniform(.93, 1.07), .022, dec) * L + click * .95
    y += norm(body(mat, n, r)) * (.85 if mat != "steel" else .8) + norm(crunch(n, r, a, b, cd)) * cl * .8 + ball_iron(n, r, .22 if mat != "steel" else .34)
    y = soft(norm(y) * 1.15, 1.35); y += norm(debris(n, mat, r, rate * 1.1, tau, .045, big)) * .30 + norm(debris(n, "grit", r, 220, .22, .02)) * .10
    y = verb(y, "street", .17, .5)
    save(f"hit_{mat}_{i}", y, target=PUNCH.get("hit_" + mat, -11.5))

PUNCH = {"hit_glass": -14, "hit_tile": -13.5, "hit_plaster": -13, "hit_steel": -12}
for m in MATS: JOBS["hit_" + m] = ((lambda i, m=m: hit(m, i)), 4)

# ---- a block shatters: no ball, all fracture -----------------------------------------------------------------
BRK = {"brick": (.55, 420, 3600, .06, 120, .26, 1.0), "plaster": (.35, 200, 2300, .09, 95, .24, .95), "timber": (.4, 350, 3400, .05, 30, .24, 1.0), "concrete": (.8, 190, 3000, .075, 85, .33, 1.3),
       "steel": (.5, 500, 4500, .02, 12, .34, 1.0), "glass": (.12, 2200, 11000, .05, 210, .33, .95), "tile": (.2, 1000, 7000, .045, 140, .28, .95), "stone": (.7, 260, 3200, .06, 75, .30, 1.25)}
def brk(mat, i):
    r = rng("break", mat, i); L, a, b, cd, rate, tau, big = BRK[mat]; n = T(1.3 if mat not in ("steel", "glass") else 1.9)
    y = thump(n, 150 * r.uniform(.9, 1.1), 70 * r.uniform(.9, 1.1), .018, .07) * L + norm(crunch(n, r, a, b, cd, 3800)) * .9
    y += norm(body(mat, n, r)) * (.55 if mat not in ("glass", "tile") else .9)
    if mat == "timber":
        for k in range(int(r.integers(5, 10))):   # the long tearing crack
            c = crackle(T(.05), r, 3000, .001) * ex(T(.05), .008); add(y, norm(c) * r.uniform(.3, .9), float(r.uniform(.0, .16)))
            add(y, modal(T(.2), r.uniform(280, 1300) * np.array([1, 1.62, 2.4]), [.4, .25, .15], [.03, .02, .012], r), float(r.uniform(.0, .18)), .5)
    if mat == "steel": y += norm(modal(n, r.uniform(300, 420) * np.array([1, 1.51, 2.27, 2.94, 3.9, 5.3, 6.8]), [.6, .7, .5, .45, .3, .2, .1], [.5, .42, .34, .28, .2, .13, .08], r)) * .6
    y = soft(norm(y) * 1.2, 1.3) * .8 + norm(debris(n, mat, r, rate, tau, .012, big)) * (.5 if mat != "glass" else .75) + norm(debris(n, "grit", r, 260, .2, .01)) * (.13 if mat not in ("glass", "steel") else .03)
    save(f"break_{mat}_{i}", verb(y, "street", .13, .4), target=-15 if mat in ("glass", "tile", "plaster") else -14)
for m in MATS: JOBS["break_" + m] = ((lambda i, m=m: brk(m, i)), 4)

# ---- rubble on the move: loops ---------------------------------------------------------------------------------
def pdebris(n, mat, r, rate, big, pw=2.6):
    k = int(rate * n / SR); t = np.sort(r.uniform(0, n / SR, k)); a = r.random(k) ** pw * .9 + .05; return wrap(grains(n + T(1.2), mat, t, a, (.7 + 1.0 * a) * big, r), n)
@job("loop_debris_small")
def _(i): r = rng("ds"); n = T(3.5); saveloop("loop_debris_small", norm(pdebris(n, "brick", r, 60, .85)) + .4 * norm(pdebris(n, "tile", r, 14, 1)) + .35 * norm(pdebris(n, "grit", r, 260, 1)), target=-25)
@job("loop_debris_medium")
def _(i):
    r = rng("dm"); n = T(4.0); w = pnoise(n, r, 90, 900, -.3) * (1 + .5 * pslow(n, r, 3)); saveloop("loop_debris_medium", norm(pdebris(n, "brick", r, 110, 1.3)) + .5 * norm(pdebris(n, "concrete", r, 40, 1.6)) + .3 * norm(pdebris(n, "timber", r, 9, 1.2)) + .4 * norm(pdebris(n, "grit", r, 500, 1)) + .055 * w, target=-22)
@job("loop_debris_large")
def _(i):
    r = rng("dl"); n = T(5.0); w = pnoise(n, r, 30, 260, -.4) * (1 + .6 * pslow(n, r, 3)); v = pnoise(n, r, 200, 1800, -.6) * (1 + .5 * pslow(n, r, 5))
    saveloop("loop_debris_large", norm(pdebris(n, "concrete", r, 90, 2.2)) + .6 * norm(pdebris(n, "brick", r, 90, 1.7)) + .5 * norm(pdebris(n, "stone", r, 25, 2.8)) + .35 * norm(pdebris(n, "grit", r, 600, 1.2)) + .16 * w + .07 * v, target=-19)

# ---- the fall ---------------------------------------------------------------------------------------------------
def collapse(size, i):
    r = rng("collapse", size, i); D = {"small": 1.7, "medium": 3.4, "huge": 6.2}[size]; n = T(D); t = np.arange(n) / SR; k = {"small": 0, "medium": 1, "huge": 2}[size]
    out = []
    dens = [70, 120, 170][k]; tau = [.4, .95, 1.8][k]; rise = [.05, .34, .85][k]
    shape = (.12 + .88 * np.minimum(1, t / rise) ** 1.8) * np.exp(-np.maximum(0, t - rise) / tau) * np.minimum(1, t / .01)
    sub = np.zeros(n); add(sub, thump(n, [95, 72, 58][k], [48, 34, 27][k], [.05, .12, .2][k], [.22, .6, 1.25][k], drive=2.2), float(rise * .8)); add(sub, thump(n, 88, 44, .03, .12), 0.0, .35)
    if k: # the ground goes on answering
        for d, g in zip(rise * .8 + np.array([.22, .5, .85, 1.3, 1.9])[:2 + k], [.7, .55, .5, .35, .25]): add(sub, thump(n, 66 * r.uniform(.85, 1.1), 31 * r.uniform(.9, 1.1), .09, .35 + .2 * k, drive=2), float(d * r.uniform(.8, 1.2)), g)
    rum = svf(brown(n, r), 90 + 420 * shape, .8) * shape
    for c in range(2 if k else 1):
        q = np.random.default_rng(r.integers(1 << 30)); roar = svf(white(n, q), 300 + 2300 * shape ** .8, .6) * shape * (1 + .45 * norm(lp(white(n, q), 9)))
        big = []; am = []; x = .0
        while x < D * .8:
            x += q.exponential(1 / (dens * .28 * (np.interp(x, t, shape) + .03))); big.append(x); am.append((q.random() ** 1.6 * .9 + .1) * np.interp(x, t, shape) ** .7)
        am = np.array(am); blocks = grains(n, "concrete", big, am, 1.2 + (1.2 + k * .8) * q.random(len(am)), q) + .8 * grains(n, "brick", np.array(big) + .013, am, 1.0 + 1.0 * q.random(len(am)), q)
        for _ in range(3 + 4 * k):   # whole lumps of wall
            x = float(q.uniform(0, rise + tau * 1.1)); add(blocks, (thump(T(.5), q.uniform(100, 170), q.uniform(45, 75), .02, .1) + .7 * norm(crunch(T(.5), q, 200, 2600, .06))) * np.interp(x, t, shape) ** .6, x, 1.1)
        bits = debris(n, "brick", q, dens * 1.5, tau * 1.15, rise * .5, 1.0) + .5 * debris(n, "timber", q, 16 + 8 * k, tau, .02, 1.2) + .5 * debris(n, "grit", q, 700, tau * 1.2, .05) + (.4 * debris(n, "glass", q, 30, tau * .7, .05) if i % 2 else 0)
        y = norm(sub) * 1.0 + norm(rum) * [.4, .7, .85][k] + norm(roar) * [.3, .42, .5][k] + norm(blocks) * .85 + norm(bits) * .4
        out.append(soft(norm(y) * [1.5, 1.8, 2.0][k], 1.2))
    y = np.array(out) if k else out[0]
    y = verb2(y, "big" if k == 2 else "street", [.2, .26, .3][k], [.6, 1.2, 2.2][k]) if k else verb(y, "street", .22, .7)
    save(f"collapse_{size}_{i}", y, target=[-11.5, -10, -9.5][k], tail_fade=[.2, .6, 1.2][k])
for s, c in (("small", 4), ("medium", 3), ("huge", 3)): JOBS["collapse_" + s] = ((lambda i, s=s: collapse(s, i)), c)

# ---- the held breath before it goes ----------------------------------------------------------------------------------
def stickslip(n, r, rate, rough=.35):
    """Two surfaces grabbing and letting go. rate: releases per second over time."""
    x = np.zeros(n); p = 0.0; i = 0; g = 1.0
    while i < n:
        g = .72 * g + .28 * (r.lognormal(0, .5)); x[i] += g; i += max(6, int(SR / max(4.0, rate[i]) * r.lognormal(0, rough * .5)))
    return x
@job("creak_timber", 6)
def _(i):
    r = rng("creak", i); D = r.uniform(.9, 1.9); n = T(D); t = np.arange(n) / n
    kind = i % 3; w = np.interp(t, np.linspace(0, 1, 6), r.uniform(.6, 1.5, 6))
    base = [26, 62, 105][kind] * r.uniform(.85, 1.2); rate = base * w * (1.7 - 1.0 * t if i % 2 else .7 + 1.1 * t)
    e = np.interp(t, [0, .12, .4, .7, .92, 1], [.15, .6, 1, .75, .9, 0]) * (1 + .5 * norm(lp(white(n, r), 7)))
    x = ss.fftconvolve(stickslip(n, r, rate, .4 if kind == 0 else .22), white(T(.004), r) * ex(T(.004), .0007))[:n] * e
    f0 = r.uniform(170, 260); f = f0 * np.array([1, 1.58, 2.31, 3.4, 4.72, 6.3, 8.9]) * r.uniform(.96, 1.04, 7)
    y = resonate(x, f, [.9, 1, .85, .7, .5, .3, .16], [.05, .042, .034, .024, .018, .012, .008]) + bp(x, 700, 4200, 1) * .3
    y = norm(y)
    for k in range(int(r.integers(2, 5))):   # fibres letting go
        at = float(r.uniform(.25, .95) * D); c = norm(crackle(T(.04), r, 2600, .001) * ex(T(.04), .007)) + modal(T(.04), f[2:6] * 1.3, [.6, .5, .4, .3], [.012, .01, .008, .006]); add(y, c, at, r.uniform(.35, .9))
    y += norm(debris(n, "grit", r, 60, .8, .3)) * .07
    save(f"creak_timber_{i}", verb(soft(y, 1.4), "street", .22, .6), target=-14.5, head_fade=.004)
@job("groan_steel", 5)
def _(i):
    r = rng("groan", i); D = r.uniform(1.8, 3.2); n = T(D); t = np.arange(n) / n; u = r.uniform(.8, 1.2)
    bend = np.interp(t, [0, .3, .65, 1], [1, r.uniform(.9, 1.12), r.uniform(.8, 1.0), r.uniform(.68, .85)]); f0 = r.uniform(58, 92)
    ph = np.cumsum(f0 * bend * (1 + .012 * norm(lp(white(n, r), 6)))) / SR
    e = np.interp(t, [0, .15, .45, .7, 1], [0, .55, 1, .8, 0]) * (1 + .35 * norm(lp(white(n, r), 5)))
    x = (ss.sawtooth(PI2 * ph, .15) * .6 + ss.sawtooth(PI2 * ph * 1.498, .12) * .3) * e; x = np.tanh(x * (1 + 2.2 * e)) + stickslip(n, r, 38 * bend * u, .5) * e * .9
    f = np.array([83, 131, 197, 274, 371, 507, 688, 931, 1270, 1705, 2300, 3050]) * u * r.uniform(.96, 1.04, 12)
    y = resonate(x, f, [.6, .9, 1, .95, .85, .7, .5, .38, .26, .16, .09, .05], np.linspace(.45, .1, 12))
    # the metal bends, so its notes do too
    m = np.arange(n) + 60 * np.sin(PI2 * t * r.uniform(1.2, 2.5) + r.uniform(0, 6)) * SR / 10000; y = np.interp(m, np.arange(n), y)
    y = norm(y) + (.35 * norm(add(np.zeros(n), body("steel", T(1.0), r), float(D * r.uniform(.5, .75)))) if i % 2 else 0)
    save(f"groan_steel_{i}", verb(soft(y, 1.6), "big", .32, 1.4), target=-13.5, head_fade=.02, tail_fade=.2)
@job("crack_concrete", 6)
def _(i):
    """Masonry thinking it over: ticks that hurry, one honest crack, a groan inside the wall, grit running down."""
    r = rng("crack", i); D = r.uniform(1.1, 2.0); n = T(D); y = np.zeros(n); main = r.uniform(.28, .5) * D
    t = 0.0; gap = r.uniform(.12, .2)
    while t < main - .02:
        t += gap * r.uniform(.6, 1.3); gap *= .8; gap = max(gap, .012); c = norm(crackle(T(.02), r, 3000, .0008) * ex(T(.02), .003)); add(y, c + modal(T(.02), r.uniform(900, 2300) * np.array([1, 1.7]), .5, .004), t, .12 + .3 * t / main * r.random())
        if t > main: break
    q = T(.6); c = np.zeros(q)
    for k in range(int(r.integers(3, 6))): add(c, norm(crackle(T(.06), r, 4200, .0012) * ex(T(.06), .009)), float(abs(r.normal(0, .02))), r.uniform(.5, 1))
    c += modal(q, np.array([143, 236, 371, 598, 890, 1480]) * r.uniform(.88, 1.12), [.8, .9, .7, .6, .4, .25], [.07, .055, .04, .025, .015, .008], r) + thump(q, 120, 47, .02, .15) * .9
    add(y, norm(c), float(main), 1.0)
    e = np.interp(np.arange(n) / SR, [0, main, main + .25, D], [0, .3, 1, 0]); x = stickslip(n, r, 24 + 30 * e, .5) * e
    y += norm(resonate(x, np.array([72, 118, 176, 262, 390, 610]) * r.uniform(.9, 1.1), [1, 1, .8, .6, .35, .2], [.12, .1, .08, .05, .03, .015])) * .38
    y += norm(debris(n, "grit", r, 190, .55, float(main + .04))) * .16 + norm(debris(n, "brick", r, 14, .5, float(main + .1), .8)) * .13
    save(f"crack_concrete_{i}", verb(soft(y, 1.5), "street", .25, .8), target=-13)
@job("tick_stress", 5)
def _(i):
    r = rng("tick", i); n = T(.25); y = norm(crackle(n, r, 3500 * ex(n, .008), .0009)) + .6 * norm(modal(n, r.uniform(380, 900) * np.array([1, 1.63, 2.6]), [1, .6, .4], [.02, .014, .008])); save(f"tick_stress_{i}", verb(y, "street", .2, .3), target=-19)

# ---- weight arriving ----------------------------------------------------------------------------------------------------
@job("thud", 5)
def _(i):
    r = rng("thud", i); n = T(.9); y = thump(n, 120 * r.uniform(.85, 1.15), 46 * r.uniform(.9, 1.1), .02, .12) + .5 * norm(crunch(n, r, 120, 1500, .05)) + .4 * norm(body("stone", n, r)) + .22 * norm(debris(n, "brick", r, 45, .2, .03, 1.2)); save(f"thud_{i}", verb(soft(norm(y) * 1.3), "street", .16, .4), target=-13)
@job("thud_heavy", 4)
def _(i):
    r = rng("thudh", i); n = T(1.8); y = thump(n, 92 * r.uniform(.9, 1.1), 31 * r.uniform(.92, 1.08), .035, .34, drive=2.4) * 1.2 + .55 * norm(crunch(n, r, 90, 1300, .09)) + .4 * norm(body("concrete", n, r)) + .3 * norm(debris(n, "concrete", r, 60, .4, .05, 1.8)) + .14 * norm(debris(n, "grit", r, 300, .4, .05)); save(f"thud_heavy_{i}", verb(soft(norm(y) * 1.5), "street", .22, .9), target=-9.5)

# ---- the chain ---------------------------------------------------------------------------------------------------------------
def link(r, g=1.0, size=1.0):
    n = T(.5); f = r.uniform(640, 980) / size * np.array([1, 1.83, 2.71, 3.62, 5.2, 7.1]) * r.uniform(.97, 1.03, 6); return modal(n, f, np.array([.6, .8, .7, .5, .3, .15]) * g, np.array([.07, .06, .05, .035, .02, .012]) * size * r.uniform(.7, 1.4), r) + np.pad(bp(white(T(.004), r), 1500, 8000, 1) * ex(T(.004), .001) * .3 * g, (0, n - T(.004)))
@job("chain_clink", 6)
def _(i):
    r = rng("clink", i); n = T(.8); y = np.zeros(n); t = 0.0
    for k in range(int(r.integers(2, 6))): add(y, link(r, r.uniform(.3, 1), r.uniform(1.1, 1.7)), t); t += float(r.uniform(.02, .09))
    save(f"chain_clink_{i}", verb(y, "street", .14, .3), target=-18)
@job("chain_taut", 4)
def _(i):
    r = rng("taut", i); n = T(1.3); y = thump(n, 160, 74, .015, .07) * .9; t = 0.0
    for k in range(9): add(y, link(r, .9 * .8 ** k, r.uniform(1.3, 2.0)), t); t += float(r.uniform(.006, .022))
    f = r.uniform(118, 150) * np.array([1, 2.02, 3.05, 4.1, 5.2, 6.4]); y += modal(n, f, [.5, .4, .3, .22, .14, .08], [.35, .28, .22, .15, .1, .06], r) * .7   # boom and pennant lines hum
    save(f"chain_taut_{i}", verb(soft(y, 1.4), "street", .18, .5), target=-14.5)
@job("loop_chain_run")
def _(i):
    r = rng("run"); n = T(3.0); k = 54; o = np.zeros(n + T(1))
    for j in range(k): add(o, link(r, (1.0 if j % 2 else .7) * r.uniform(.7, 1.1), 1.5 if j % 2 else 1.8), float((j + r.normal(0, .06)) * 3.0 / k)); add(o, thump(T(.05), 210, 120, .01, .012), float(j * 3.0 / k), .25)
    y = norm(wrap(o, n)) + .05 * pnoise(n, r, 300, 2500, -.4) + .12 * norm(resonate(np.tile(np.r_[1, np.zeros(T(3.0) // k - 1)], k + 1)[:n], [230, 410, 660], [1, .7, .4], [.03, .02, .015])); saveloop("loop_chain_run", y, target=-23)
@job("loop_whoosh")
def _(i):
    """A tonne and a bit of iron going past. Pitched and turned up by speed."""
    r = rng("whoosh"); n = T(4.0); a = pnoise(n, r, 95, 420, -.5) * (1 + .25 * pslow(n, r, 5)); b = pnoise(n, r, 420, 1500, -1.0) * (1 + .4 * pslow(n, r, 7)); c = pnoise(n, r, 40, 110, 0) * (1 + .3 * pslow(n, r, 3)); saveloop("loop_whoosh", a + .3 * b + .55 * c, target=-20)
@job("swoosh", 4)
def _(i):
    r = rng("swoosh", i); n = T(.75); t = np.arange(n) / n; p = .45; e = np.exp(-((t - p) / .16) ** 2); y = svf(pink(n, r), 180 + 900 * np.exp(-((t - p + .04) / .2) ** 2), 1.6, "bp") * e + .5 * lp(brown(n, r), 160) * e; save(f"swoosh_{i}", y, target=-19, head_fade=.02, tail_fade=.08)

# ---- the engine ----------------------------------------------------------------------------------------------------------------
def engine(rpm, cycles, r, load):
    fire = rpm / 60 * 3; n = int(round(cycles * 6 / fire * SR)); per = n / (cycles * 6); o = np.zeros(n + T(1)); cyl = r.uniform(.75, 1.2, 6)
    for k in range(cycles * 6):
        at = int(k * per + r.normal(0, .0006 if load else .0011) * SR); g = cyl[k % 6] * r.uniform(.88, 1.1); m = T(.09)
        b = modal(m, np.array([62, 94, 141, 218, 330]) * (1.12 if load else 1), np.array([.9, 1, .7, .45, .3]) * g, [.03, .028, .02, .014, .009], r)
        knock = bp(white(T(.02), r), 900, 3800, 1) * ex(T(.02), .0022 if load else .0030) * g * (.55 if load else .42); add(b, knock, 0); add(b, modal(T(.05), np.array([1130, 1720, 2540]) * r.uniform(.97, 1.03), .09 * g, [.008, .006, .004], r), T(.002)); add(o, b, max(0, at))
        if load: add(o, bp(white(T(.03), r), 120, 900, 1) * ex(T(.03), .009) * g, max(0, at), .5)
    y = norm(wrap(o, n)); y += .035 * pnoise(n, r, 500, 3500, -.5) * (1 + .3 * pslow(n, r, 6)); t = np.arange(n) / n
    for h, g in ((round(n / SR * (330 if load else 148)), .03), (round(n / SR * (495 if load else 222)), .018)): y += g * np.sin(PI2 * h * t + .5 * np.sin(PI2 * round(n / SR * 7) * t))   # fan and pump
    if load: y += .02 * np.sin(PI2 * round(n / SR * 1870) * t + 1.5 * np.sin(PI2 * 3 * t)); y += .10 * pnoise(n, r, 60, 380, -.3)
    # the exhaust stack: short echo, periodic
    d = T(.0042); y = y + .45 * np.roll(y, d) + .2 * np.roll(y, 2 * d); return np.tanh(norm(y) * (2.0 if load else 1.5))
@job("loop_engine_idle")
def _(i): y = engine(620, 18, rng("idle"), False); saveloop("loop_engine_idle", y, target=-22)
@job("loop_engine_load")
def _(i): y = engine(1240, 36, rng("load"), True); saveloop("loop_engine_load", y, target=-20)
@job("engine_start")
def _(i):
    r = rng("start"); n = T(3.2); y = np.zeros(n); t = 0.0
    while t < 1.15: add(y, bp(white(T(.12), r), 200, 1800, 1) * np.hanning(T(.12)) * .5 + modal(T(.12), [86, 172, 410], [.7, .5, .3], .03), t); t += .135 * r.uniform(.93, 1.07)
    k = 0; gap = .1
    while t < 3.1: g = min(1.2, .5 + k * .08) * r.uniform(.8, 1.15); add(y, modal(T(.1), [62, 94, 141, 218], np.array([.9, 1, .7, .45]) * g, [.035, .03, .02, .014]) + np.pad(bp(white(T(.02), r), 700, 3500, 1) * ex(T(.02), .003) * .4, (0, T(.1) - T(.02))), t); gap = max(.022 if t < 2.1 else .031, gap * .86); t += gap * r.uniform(.94, 1.06); k += 1
    y *= env(n, [(0, .7), (1.2, 1), (2.6, .8), (3.2, 0)]); save("engine_start_1", verb(soft(norm(y) * 1.5), "street", .15, .3), target=-15, tail_fade=.5)
@job("loop_tracks")
def _(i):
    r = rng("tracks"); L = 2.6; n = T(L); o = np.zeros(n + T(1)); k = 20
    for j in range(k):
        at = max(0.0, float((j + r.normal(0, .07)) * L / k)); add(o, grains(T(.5), "steel", [0.0], [r.uniform(.6, 1)], [r.uniform(1.6, 2.3)], r) * .5 + thump(T(.5), 140, 70, .012, .03) * .8 + .25 * norm(crunch(T(.5), r, 300, 2600, .02)), at)
        if j % 3 == 0: add(o, link(r, .5, 1.5), at + .03)
    sq = np.zeros(n); y = norm(wrap(o, n)) + .11 * pnoise(n, r, 200, 1600, -.6) * (1 + .5 * pslow(n, r, 8)) + .3 * norm(pdebris(n, "grit", r, 180, 1.3)); saveloop("loop_tracks", y, target=-21)

# ---- the tools ------------------------------------------------------------------------------------------------------------------------
@job("slip", 3)
def _(i):
    r = rng("slip", i); n = T(1.1); y = norm(link(r, 1, 1.9))[:T(.5)] * .8; y = np.pad(y, (0, n - len(y))) + thump(n, 190, 90, .012, .05) * .7
    t = .05; g = .05
    while t < .8: add(y, link(r, .4 * np.exp(-t * 1.8), r.uniform(1.3, 1.8)), t); t += g * r.uniform(.8, 1.2); g = max(.016, g * .9)
    w = np.arange(n) / n; y += norm(svf(pink(n, r), 300 + 1500 * w, 1.2, "bp") * np.sin(np.pi * w) ** 1.5) * .35; save(f"slip_{i}", verb(y, "street", .15, .4), target=-15)
@job("catch", 3)
def _(i):
    r = rng("catch", i); n = T(1.2); y = thump(n, 150, 60, .02, .11) + .5 * norm(body("steel", n, r)) * ex(n, .16); 
    for k in range(7): add(y, link(r, .7 * .8 ** k, 1.7), float(k * .017 + r.uniform(0, .008)))
    save(f"catch_{i}", verb(soft(y), "street", .16, .4), target=-13.5)
@job("loop_reel")
def _(i):
    r = rng("reel"); L = 2.4; n = T(L); o = np.zeros(n + T(1)); k = 48
    for j in range(k): add(o, grains(T(.2), "steel", [0.0], [.9], [r.uniform(1.0, 1.15)], r) * (.9 if j % 4 else 1.4) + np.pad(bp(white(T(.006), r), 1200, 6000, 1) * ex(T(.006), .001) * .5, (0, T(.2) - T(.006))), float(j * L / k))
    t = np.arange(n) / n; w = sum(np.sin(PI2 * round(L * f) * t + .6 * np.sin(PI2 * 5 * t)) * g for f, g in ((176, .5), (352, .3), (528, .15), (704, .08))); saveloop("loop_reel", norm(wrap(o, n)) + .22 * w + .04 * pnoise(n, r, 300, 2500, -.5), target=-23)
@job("thumper", 3)
def _(i):
    r = rng("thumper", i); n = T(1.6); y = np.zeros(n); h = bp(white(T(.16), r), 700, 5000, 1) * np.linspace(0, 1, T(.16)) ** 2; add(y, h, 0.0, .22); at = .16
    add(y, thump(T(1.4), 84, 29, .03, .3, drive=2.6) * 1.3 + .5 * norm(crunch(T(1.4), r, 80, 1500, .06)) + .5 * norm(body("steel", T(1.4), r)) * ex(T(1.4), .09), at); add(y, norm(debris(T(1.3), "grit", r, 300, .3, .03)) * .2 + norm(debris(T(1.3), "brick", r, 30, .3, .08)) * .15, at); add(y, bp(white(T(.5), r), 1500, 8000, 1) * ex(T(.5), .12), at + .03, .07)
    save(f"thumper_{i}", verb(soft(norm(y) * 1.5), "street", .24, .8), target=-9.5)
@job("loop_fuse")
def _(i):
    r = rng("fuse"); n = T(3.0); w = pnoise(n, r, 2600, 9000, -.4) * (1 + .5 * pslow(n, r, 14)); c = np.zeros(n + T(.1)); k = r.uniform(0, 3, 260)
    for a in k: add(c, bp(white(T(.004), r), 2000, 9000, 1) * ex(T(.004), .0008) * r.random() ** 2, float(a))
    saveloop("loop_fuse", q=.3, x=w * .16 + norm(wrap(c, n)) * .8 + .05 * pnoise(n, r, 300, 1200, -.5), target=-26)
@job("dynamite", 3)
def _(i):
    r = rng("dyn", i); n = T(4.2); t = np.arange(n) / SR; y = np.zeros(n); k = T(.02); y[:k] += white(k, r) * ex(k, .004) * 1.2
    y += thump(n, 130, 26, .05, .5, drive=3.2) * 1.4 + norm(svf(white(n, r), 160 + 5200 * np.exp(-t / .09), .6) * np.exp(-t / .26)) * 1.1 + norm(lp(brown(n, r), 140) * np.exp(-t / .9)) * .6
    for d, g in ((.21, .25), (.47, .18), (.8, .12)): add(y, lp(y[:T(1.0)], 900) * 1, float(d * r.uniform(.9, 1.1)), g)
    y = soft(norm(y) * 2.4, 1.2) + norm(debris(n, "concrete", r, 90, .9, .25, 1.6)) * .22 + norm(debris(n, "grit", r, 420, .9, .2)) * .12; save(f"dynamite_{i}", verb2(y, "big", .28, 1.8), target=-8, tail_fade=.8)

# ---- unusual balls -----------------------------------------------------------------------------------------------------------------------
def bellring(f0, D, r, g=1.0):
    ra = np.array([.5, 1, 1.19, 1.506, 2.0, 2.52, 2.66, 3.01, 4.16, 5.43, 6.8, 8.2]); am = np.array([.55, .75, .6, .35, .9, .3, .25, .42, .26, .16, .1, .06]); de = D * np.array([1, .62, .5, .34, .3, .2, .18, .15, .1, .07, .05, .035]) / 3.2; n = T(D)
    return (modal(n, f0 * ra, am, de, r) + modal(n, f0 * ra * (1 + r.normal(0, .0011, 12)) + .5, am * .7, de, r)) * g
@job("bell", 4)
def _(i):
    r = rng("bell", i); f = [196, 196, 220, 174.6][i - 1]; D = 6.5; y = norm(bellring(f, D, r)); n = len(y); y[:T(.006)] += bp(white(T(.006), r), 1000, 7000, 1) * ex(T(.006), .0015) * .5; y += np.pad(thump(T(.4), 130, 65, .015, .07), (0, n - T(.4))) * .5
    save(f"bell_{i}", verb2(y, "street", .2, .5), target=-13, tail_fade=1.5)
def pianostr(f, D, r, vel=.8, bright=1.0, B=.0005):
    n = T(D); K = min(28, int(11000 / f)); k = np.arange(1, K + 1); y = np.zeros(n)
    a = np.abs(np.sin(np.pi * k * .121)) ** .8 / k ** (1.15 - .25 * vel) * np.exp(-k * f / (2600 * bright + 1800 * vel)); d = np.clip(5.5 * (110 / f) ** .55, .35, 7) / (1 + (k * f / 1900) ** 1.1)
    fk = k * f * np.sqrt(1 + B * k * k)
    for c in (-1.0, .15, 1.1): y += modal(n, fk * 2 ** (c * .9 / 1200) , a / 3, d * (1 if c != .15 else .45), r)
    return y
@job("piano_note", 12)
def _(i):
    """Twelve strings of a piano with roof slates, bolts and dust on them. E minor pentatonic with the odd wrong one, low to high."""
    r = rng("prep", i); f = 440 * 2 ** (([40, 43, 45, 47, 50, 52, 55, 57, 59, 62, 64, 67][i - 1] - 69) / 12) * 2 ** (r.normal(0, 14) / 1200); D = 2.6; y = norm(pianostr(f, D, r, .9)); n = len(y); k = i % 4
    if k == 1: y += norm(modal(n, f * np.array([2.76, 5.4, 8.9]), [.6, .4, .2], [.35, .2, .1])) * .4                         # a bolt between the strings
    if k == 2: y = y * ex(n, .35) + norm(modal(n, f * np.array([1, 1.5, 2.1]), 1, .06)) * .4                                       # felt and plaster
    if k == 3: z = np.tanh(y * 9) * np.abs(y); y = y + bp(z, 1200, 6000, 1) * .5                                                    # buzzes on a slate
    y[:T(.03)] += lp(white(T(.03), r), 900) * ex(T(.03), .006) * .5; save(f"piano_note_{i}", verb(y, "room", .25, .3), target=-16, tail_fade=.5)
@job("piano_smash", 3)
def _(i):
    r = rng("smash", i); n = T(3.6); y = np.zeros(n)
    for k in range(17): m = int(r.integers(28, 88)); add(y, norm(pianostr(440 * 2 ** ((m - 69) / 12) * 2 ** (r.normal(0, 22) / 1200), 3.0, r, 1.0)), float(r.exponential(.035)), r.uniform(.25, .8) * (1.3 if m < 48 else 1))
    y = norm(y) + .8 * thump(n, 130, 52, .02, .14) + .7 * norm(body("timber", n, r)) + .45 * norm(crunch(n, r, 300, 3000, .06)) + .28 * norm(debris(n, "timber", r, 26, .4, .06, 1.2))
    for k in range(5): add(y, norm(pianostr(440 * 2 ** ((int(r.integers(55, 90)) - 69) / 12), 1.6, r, .5)), float(r.uniform(.3, 1.3)), r.uniform(.06, .16))
    save(f"piano_smash_{i}", verb(soft(y, 1.3), "street", .2, .6), target=-11.5, tail_fade=.7)
@job("loop_furnace")
def _(i):
    r = rng("furnace"); n = T(4.5); w = pnoise(n, r, 45, 240, -.5) * (1 + .5 * pslow(n, r, 9)); v = pnoise(n, r, 240, 1300, -.9) * (1 + .6 * pslow(n, r, 12)); c = np.zeros(n + T(.1))
    for a in r.uniform(0, 4.5, 42): add(c, bp(white(T(.01), r), 700, 5000, 1) * ex(T(.01), .0016) * r.random() ** 2, float(a))
    saveloop("loop_furnace", w + .45 * v + norm(wrap(c, n)) * 1.1, target=-22)
@job("loop_magnet")
def _(i):
    n = T(2.0); t = np.arange(n) / SR; r = rng("mag"); y = sum(g * np.sin(PI2 * f * t + p) for f, g, p in ((50, .5, 0), (100, 1, .3), (200, .5, 1), (300, .32, 2), (400, .2, .6), (600, .12, 1.7), (900, .05, .2), (1300, .025, .9))); y = y * (1 + .12 * np.sin(PI2 * 2 * t) + .1 * np.sin(PI2 * 7 * t)); y = np.tanh(y * .9) + .05 * pnoise(n, r, 1500, 6000, -.4) * np.abs(np.sin(PI2 * 50 * t)); saveloop("loop_magnet", y, target=-25)
@job("magnet_clank", 4)
def _(i):
    r = rng("mclank", i); n = T(1.2); y = thump(n, 180, 85, .012, .05) * .7 + norm(body("steel", n, r)) * ex(n, .2); add(y, grains(T(.6), "steel", [0.0, .03, .07, .1], [.5, .3, .2, .1], [1.2] * 4, r), .02); save(f"magnet_clank_{i}", verb(soft(y), "street", .15, .4), target=-14)

# ---- Barbara --------------------------------------------------------------------------------------------------------------------------------
def honk1(r, D, f0, rise, mood):
    n = T(D); t = np.arange(n) / n; f = f0 * np.interp(t, [0, .12, .5, 1], [.78, 1.0 + rise * .5, 1.0 + rise, .80]) * (1 + .01 * norm(lp(white(n, r), 30))); ph = np.cumsum(f) / SR
    # a syrinx: narrow pulses, with the period doubling when she means it
    sub = np.interp(t, [0, .3, .7, 1], [.1, .15, .5, .7]) * mood; p = ph % 1; pulse = np.exp(-((p - .3) / .085) ** 2) - .75 * np.exp(-((p - .55) / .13) ** 2); x = pulse * (1 + sub * np.where(np.floor(ph) % 2 == 0, .5, -.5)) + .05 * white(n, r) * (.5 + pulse)
    q = np.interp(t, [0, .15, .6, 1], [.72, 1.12, 1.0, .78]); y = 0
    for F, B, g in ((980, 5.5, 1.0), (1650, 7, .75), (2750, 8, .42), (3900, 8, .16), (460, 3, .4)): y = y + svf(x, F * q, B, "bp") * g
    return norm(np.tanh(norm(y) * 1.7) * np.interp(t, [0, .04, .2, .75, 1], [0, .8, 1, .8, 0]))
@job("honk", 8)
def _(i):
    r = rng("honk", i); f = r.uniform(345, 430); y = np.zeros(T(1.6)); P = {1: [(0, .26, .12)], 2: [(0, .14, .05), (.19, .30, .16)], 3: [(0, .36, .2)], 4: [(0, .13, .1), (.17, .13, .1), (.34, .25, .15)], 5: [(0, .2, -.1)], 6: [(0, .11, .2), (.3, .34, .1)], 7: [(0, .5, .05)], 8: [(0, .1, 0), (.13, .1, .05), (.26, .1, .1), (.39, .1, .15), (.52, .3, .2)]}[i]
    for (a, d, s) in P: add(y, honk1(r, d * r.uniform(.92, 1.08), f * r.uniform(.95, 1.05), s, 1.0 if i in (3, 7) else .5), float(a), r.uniform(.8, 1))
    save(f"honk_{i}", verb(y, "street", .16, .4), target=-14.5, head_fade=.003)
def flap(r, D=.16, g=1.0, hi=1.0): n = T(D); t = np.arange(n) / n; return (svf(pink(n, r), (260 + 1500 * np.sin(np.pi * t) ** 2) * hi, 1.1, "bp") * np.sin(np.pi * t ** .7) ** 2 + .35 * lp(white(n, r), 160 * hi) * np.sin(np.pi * t) ** 3) * g
@job("wings", 3)
def _(i):
    r = rng("wings", i); y = np.zeros(T(1.9)); t = 0.0; k = 0
    while t < 1.5: add(y, flap(r, .15, r.uniform(.7, 1) * min(1, .5 + k * .2) * (1 - t / 2)), t); t += .135 * r.uniform(.9, 1.1); k += 1
    save(f"wings_{i}", y, target=-19, tail_fade=.15)
@job("pigeons", 3)
def _(i):
    r = rng("pigeons", i); y = np.zeros((2, T(3.2)))
    for b in range(9):   # each with its own clap and whistle
        t = float(r.exponential(.18)); s = r.uniform(.075, .1); pan = r.uniform(0, 1); g = r.uniform(.4, 1); tau = r.uniform(.5, 1.1); t0 = t
        while t < 2.9:
            a = g * np.exp(-(t - t0) / tau)
            if a < .02: break
            z = flap(r, .07, a, 1.7); z[:T(.003)] += bp(white(T(.003), r), 900, 5000, 1) * .5 * a; add(y[0], z, t, 1 - pan); add(y[1], z, t, pan); t += s * r.uniform(.92, 1.08)
    save(f"pigeons_{i}", verb2(y, "street", .2, .4), target=-18, tail_fade=.4)

# ---- odds and ends --------------------------------------------------------------------------------------------------------------------------
@job("loop_jet")
def _(i):
    r = rng("jet"); n = T(3.5); y = pnoise(n, r, 350, 3800, -.35) * (1 + .15 * pslow(n, r, 20)) + .8 * pnoise(n, r, 70, 420, -.3) * (1 + .3 * pslow(n, r, 6)); c = np.zeros(n + T(.2))
    for a in r.uniform(0, 3.5, 300): f = r.uniform(500, 2400); m = T(.03); add(c, np.sin(PI2 * np.cumsum(f * np.linspace(1, 1.5, m)) / SR) * ex(m, .006) * r.random() ** 2, float(a))
    saveloop("loop_jet", y * .5 + norm(wrap(c, n)) * .6, target=-23)
@job("pipe_burst", 2)
def _(i):
    r = rng("burst", i); n = T(2.0); t = np.arange(n) / SR; y = .8 * norm(body("steel", n, r)) * ex(n, .15) + thump(n, 170, 80, .02, .08) + norm(svf(white(n, r), 900 + 3500 * np.exp(-t / .25), .7) * np.interp(t, [0, .03, .3, 2], [0, 1, .5, .18])) * .7; save(f"pipe_burst_{i}", verb(soft(y), "street", .15, .4), target=-14, tail_fade=.8)
@job("kettle")
def _(i):
    r = rng("kettle"); n = T(4.2); t = np.arange(n) / SR; f = np.interp(t, [0, 1.4, 2.4, 3.6, 4.2], [900, 1500, 2050, 2120, 1500]); f = f * (1 + .006 * np.sin(PI2 * 11 * t)); a = np.interp(t, [0, .9, 2.4, 3.5, 4.2], [0, .12, 1, .9, 0]); ph = PI2 * np.cumsum(f) / SR; y = (np.sin(ph) + .22 * np.sin(2 * ph + .4) + .3 * np.sin(ph * 1.012 + 1)) * a * .5 + svf(white(n, r), f, 6, "bp") * a * .3 + lp(white(n, r), 700) * np.interp(t, [0, 1, 3, 4.2], [.35, .5, .3, 0]) * (1 + .6 * norm(lp(white(n, r), 14))) * .5
    save("kettle_1", verb(y, "room", .2, .3), target=-21, head_fade=.3, tail_fade=.4)
@job("radio_click", 3)
def _(i):
    r = rng("rclick", i); n = T(.16); y = modal(n, np.array([1450, 2300, 3700]) * r.uniform(.9, 1.1), [.8, .5, .3], [.006, .004, .003]); add(y, modal(T(.1), np.array([1000, 1900]), [.6, .3], [.005, .003]), .045); add(y, bp(white(T(.09), r), 500, 3000, 1) * ex(T(.09), .03), .05, .16); save(f"radio_click_{i}", y, target=-22)
@job("radio_blip", 5)
def _(i):
    """Maureen comes through: squelch, a shape of a voice too far from the set to make out, squelch."""
    r = rng("rblip", i); D = r.uniform(.35, .75); n = T(D); t = np.arange(n) / n; y = bp(white(n, r), 700, 2600, 1) * .2 * np.interp(t, [0, .05, .15, .85, .92, 1], [0, 1, .3, .3, 1, 0]); f0 = np.interp(t, np.linspace(0, 1, 5), r.uniform(170, 250, 5)); x = ss.sawtooth(PI2 * np.cumsum(f0) / SR)
    syl = np.maximum(0, np.sin(PI2 * t * D * 4.6 + r.uniform(0, 3))) ** .6 * np.interp(t, [0, .15, .2, .8, .88, 1], [0, 0, 1, 1, 0, 0]); F1 = np.interp(t, np.linspace(0, 1, 6), r.uniform(420, 850, 6)); F2 = np.interp(t, np.linspace(0, 1, 6), r.uniform(1100, 2100, 6)); v = svf(x, F1, 6, "bp") + .8 * svf(x, F2, 8, "bp"); y += np.tanh(norm(v) * 3) * syl * .4
    y = bp(np.round(y * 40) / 40, 450, 2700, 2); save(f"radio_blip_{i}", y, target=-23, head_fade=.004, tail_fade=.02)
@job("coin", 5)
def _(i):
    r = rng("coin", i); n = T(.4); f = 1980 * r.uniform(.97, 1.03); y = modal(n, f * np.array([1, 1.63, 2.41, 3.2]), [.8, .6, .4, .2], [.055, .045, .03, .02], r); add(y, grains(T(.3), "brick", [0.0], [.5], [.8], r), 0.0); add(y, modal(T(.3), f * 1.06 * np.array([1, 1.63, 2.41]), [.4, .3, .2], [.05, .035, .02], r), float(r.uniform(.035, .06))); save(f"coin_{i}", y, target=-21)
@job("rubble_tick", 4)
def _(i): r = rng("rtick", i); n = T(.22); y = grains(n, "brick", [0.0, .03, .055], [1, .4, .2], [1.0, .9, .8], r) + .4 * modal(n, 620 * r.uniform(.95, 1.05) * np.array([1, 2.7]), [.6, .3], [.025, .012]); save(f"rubble_tick_{i}", y, target=-20)
@job("purchase", 3)
def _(i):
    r = rng("buy", i); n = T(1.2); y = np.zeros(n); t = 0.0
    for k in range(6 + i): add(y, grains(T(.2), "steel", [0.0], [.8], [r.uniform(.85, .95)], r) * .5 + np.pad(bp(white(T(.005), r), 1500, 7000, 1) * ex(T(.005), .001), (0, T(.2) - T(.005))) * .5, t, .45 + .07 * k); t += .055 * (.93 ** k)
    add(y, thump(T(.8), 140, 58, .018, .12) * 1.1 + .55 * norm(body("steel", T(.8), r)) * ex(T(.8), .14) + .3 * norm(body("timber", T(.8), r)), t + .05); save(f"purchase_{i}", verb(soft(y, 1.3), "room", .2, .3), target=-14.5)
@job("stamp", 3)
def _(i): r = rng("stamp", i); n = T(.5); y = thump(n, 170, 72, .012, .06) + .7 * norm(modal(n, np.array([210, 340, 560, 830]) * r.uniform(.95, 1.05), [.8, .7, .4, .2], [.04, .03, .018, .01])) + .4 * norm(bp(white(n, r), 700, 4000, 1) * ex(n, .006)); add(y, bp(white(T(.05), r), 1200, 4500, 1) * np.hanning(T(.05)), .13, .08); save(f"stamp_{i}", verb(soft(y), "room", .22, .25), target=-14.5)
@job("paper", 4)
def _(i):
    r = rng("paper", i); D = r.uniform(.28, .5); n = T(D); t = np.arange(n) / n; e = np.sin(np.pi * t ** .8) ** 1.2 * (1 + .6 * norm(lp(white(n, r), 35))); y = svf(white(n, r), 1700 + 1800 * t + 500 * norm(lp(white(n, r), 12)), .8, "bp") * e + norm(crackle(n, r, 500 * e + 5, .0007)) * .35 * e; save(f"paper_{i}", hp(y, 500), target=-24, head_fade=.01, tail_fade=.05)
@job("button", 3)
def _(i): r = rng("button", i); n = T(.13); y = modal(n, np.array([310, 720, 1350, 2300]) * r.uniform(.96, 1.04), [.7, .6, .35, .15], [.016, .011, .007, .004]) + .25 * np.pad(bp(white(T(.003), r), 900, 5000, 1), (0, n - T(.003))); save(f"button_{i}", y, target=-22)
@job("toggle", 2)
def _(i): r = rng("toggle", i); n = T(.25); y = np.zeros(n); add(y, modal(T(.2), np.array([520, 1240, 2500]) * (1.15 if i == 1 else .9), [.7, .6, .3], [.02, .013, .007]), .0); add(y, modal(T(.18), np.array([390, 900, 1900]) * (1.3 if i == 1 else .8), [.7, .4, .2], [.022, .012, .006]), .055); save(f"toggle_{i}", y, target=-20)
@job("spark", 4)
def _(i): r = rng("spark", i); n = T(.55); y = norm(grains(n, "steel", [0.0, .012], [1, .5], [.7, .6], r)) * .6 + norm(bp(white(n, r), 2500, 9000, 1) * ex(n, .035) * (1 + norm(lp(white(n, r), 60)))) * .5; save(f"spark_{i}", verb(y, "street", .12, .3), target=-18)
@job("prop_break", 4)
def _(i):
    r = rng("prop", i); n = T(1.2); y = .6 * thump(n, 160, 80, .015, .06) + norm(body("timber", n, r)) * .8 + .5 * norm(crunch(n, r, 400, 3500, .05)) + .4 * norm(debris(n, "timber", r, 40, .25, .02)) + .25 * norm(debris(n, "tile" if i % 2 else "steel", r, 14, .3, .04)); add(y, modal(T(.8), r.uniform(700, 1100) * np.array([1, 1.51, 2.2, 3.1]), [.3, .3, .2, .1], [.12, .09, .06, .03], r), float(r.uniform(.05, .15)), .4); save(f"prop_break_{i}", verb(soft(y), "street", .14, .3), target=-15)

@job("whistle")
def _(i):
    """Knocking-off time: the works steam whistle, two notes that never quite agreed."""
    r = rng("whistle"); D = 2.6; n = T(D); t = np.arange(n) / SR; e = np.interp(t, [0, .10, .3, 1.7, 2.0, 2.6], [0, .5, 1, .95, .35, 0]); g = np.interp(t, [0, .25, 1.7, 2.3], [.94, 1, 1, .88]); y = 0
    for f, a in ((392, 1), (494, .8), (587, .55)):
        p = PI2 * np.cumsum(f * g * (1 + .004 * norm(lp(white(n, r), 9)))) / SR; y = y + a * (np.sin(p) + .28 * np.sin(2 * p + .3) + .12 * np.sin(3 * p))
    y = np.tanh(y * .6) * e + bp(white(n, r), 700, 5200, 1) * e * .05 * (1 + 2 * np.exp(-t / .15)); save("whistle_1", lp(verb(y * .7, "far", .9, 1.6), 3800), target=-19, head_fade=.01, tail_fade=.8)

# ---- places ----------------------------------------------------------------------------------------------------------------------------------------
def bed(n, r, lo, hi, sl, sway=.3, hz=.4): return np.array([pnoise(n, r, lo, hi, sl), pnoise(n, r, lo, hi, sl)]) * (1 + sway * pslow(n, r, hz))
def put(o, x, at, pan, g): add(o[0], x, float(at), g * np.cos(pan * np.pi / 2)); add(o[1], x, float(at), g * np.sin(pan * np.pi / 2))
def far(x, wet=.8, kind="street", cut=5000): return lp(verb(x, kind, wet), cut)
def amb(name, o, n, target=-27, q=0.0): saveloop(name, wrap(o, n), X=1.0, q=q, target=target, ceil=-5)
def chirp(f, d, a=1.0, h=.15): n = T(d); p = PI2 * np.cumsum(np.interp(np.arange(n) / n, np.linspace(0, 1, len(f)), f)) / SR; return (np.sin(p) + h * np.sin(2 * p)) * np.sin(np.pi * np.linspace(0, 1, n) ** .8) ** 1.2 * a
@job("amb_allotment")
def _(i):
    r = rng("allot"); L = 18; n = T(L); o = np.zeros((2, n + T(3))); o[:, :n] += bed(n, r, 180, 1100, -.9, .5) * .05 + bed(n, r, 1500, 5000, -.8, .6, .7) * .012
    for (t0, pan, u) in ((1.2, .25, 1.0), (10.3, .3, .97)):   # a wood pigeon: coo COO coo, coo coo
        for (t, d, f, a) in ((0, .28, 470, .6), (.42, .62, 505, 1), (1.12, .5, 480, .8), (1.85, .26, 470, .6), (2.2, .4, 455, .55)): m = T(d); v = chirp(np.array([f * .93, f, f * .97]) * u, d, a, .08); v *= 1 + .35 * np.sin(PI2 * 26 * np.arange(m) / SR); put(o, far(v, .7, "street", 1500), t0 + t, pan, .16)
    for b in range(5):   # a robin on a fork handle
        t = [3.6, 7.4, 8.9, 13.6, 16.2][b]; p = r.uniform(.6, .9); x = 0
        for k in range(int(r.integers(6, 12))): f = r.uniform(2700, 5200); d = r.uniform(.04, .13); put(o, far(chirp(f * np.array([1, r.uniform(.8, 1.25), r.uniform(.85, 1.2)]), d), .5, "street", 8000), t + x, p, .045 * r.uniform(.5, 1)); x += d * r.uniform(1.0, 1.7)
    for b in range(16): t = r.uniform(0, L); p = r.uniform(0, .5); [put(o, far(chirp(np.array([3300, 4600, 3500]) * r.uniform(.92, 1.08), .06, 1, .3), .5, "street", 8000), t + k * .19 * r.uniform(.9, 1.1), p, .028) for k in range(int(r.integers(1, 4)))]
    m = T(3.0); t = np.arange(m) / SR; bee = np.tanh(2 * ss.sawtooth(PI2 * np.cumsum(172 + 14 * np.sin(PI2 * .7 * t) + 6 * np.sin(PI2 * 3.1 * t)) / SR)) * np.sin(np.pi * t / 3) ** 2; put(o, lp(bee, 1400), 5.2, .5, .018); amb("amb_allotment", o, n, -29)
@job("amb_street")
def _(i):
    r = rng("street"); L = 16; n = T(L); o = np.zeros((2, n + T(4))); o[:, :n] += bed(n, r, 60, 500, -.8, .25) * .06
    for k in range(150): t = r.uniform(0, L); f = r.uniform(700, 2600); m = T(.05); x = np.sin(PI2 * np.cumsum(f * np.linspace(.85, 1.35, m)) / SR) * ex(m, .009); put(o, x, t, r.random(), .05 * r.random() ** 2)      # gutters dripping
    for (t0, p) in ((2.0, .2), (9.8, .85)): m = T(5.0); w = np.arange(m) / m; put(o, svf(pink(m, r), 500 + 900 * np.sin(np.pi * w) ** 2, .6, "bp") * np.sin(np.pi * w) ** 2.2, t0, p, .11)   # a car on wet setts
    for k in range(3): put(o, far(norm(grains(T(.5), "steel", [0.0], [1], [1.6], r)), 1.2, "big", 1800), [4.1, 8.7, 13.4][k], r.random(), .035)
    for k in range(3): x = np.zeros(T(.5)); [add(x, honk1(r, .11, 430, .1, .8), z) for z in (0.0, .2)]; put(o, far(x, 1.4, "far", 1100), [6.4, 7.2, 12.9][k] , .7, .02)   # a dog, streets away
    m = T(4); t = np.arange(m) / SR; put(o, far((np.sin(PI2 * 311 * t) + .7 * np.sin(PI2 * 392 * t) + .3 * np.sin(PI2 * 622 * t)) * np.interp(t, [0, .06, .9, 1.1, 4], [0, 1, 1, 0, 0]), 1.6, "far", 900), 11.2, .1, .012); amb("amb_street", o, n, -30)
def gull(r, f=1000, d=.32): n = T(d); t = np.arange(n) / n; fr = f * np.interp(t, [0, .15, .5, 1], [.8, 1.25, 1.1, .72]) * (1 + .008 * norm(lp(white(n, r), 50))); p = PI2 * np.cumsum(fr) / SR; x = sum(np.sin(k * p) * g for k, g in ((1, .7), (2, 1), (3, .65), (4, .35), (5, .15))); return norm(np.tanh(x * .9) * np.interp(t, [0, .08, .6, 1], [0, 1, .7, 0]))
@job("amb_seaside")
def _(i):
    r = rng("sea"); L = 20; n = T(L); o = np.zeros((2, n + T(4))); t = np.arange(n) / SR
    for c in range(2):
        for (at, w, g) in ((.18, 2.6, 1), (.52, 2.1, .8), (.83, 2.4, .9)):
            x = ((t - at * L - c * .12 + L / 2) % L) - L / 2; e = np.where(x < 0, np.exp(-(x / w) ** 2), np.exp(-x / (w * .95))); o[c, :n] += pnoise(n, r, 160, 900, -.5) * e * .13 * g + pnoise(n, r, 900, 5200, -.7) * np.roll(e, T(.45)) ** 1.7 * .10 * g
        o[c, :n] += pnoise(n, r, 60, 500, -.6) * .05
    for (t0, k, p, g) in ((1.5, 5, .2, .05), (7.6, 2, .8, .035), (12.2, 7, .65, .045), (17.3, 1, .4, .04)):
        x = 0; f = r.uniform(820, 1050)
        for j in range(k): put(o, far(gull(r, f * (1 + .04 * np.sin(j)), .5 if j == 0 else .24), .9, "far", 4200), t0 + x, p, g); x += (.6 if j == 0 else .3) * r.uniform(.93, 1.07)
    for k in range(4): put(o, far(modal(T(.8), np.array([1240, 1870, 2950]) * r.uniform(.98, 1.02), [.6, .4, .2], [.25, .18, .1]), .5), r.uniform(0, L), .9, .012)   # rigging against a mast
    amb("amb_seaside", o, n, -27)
@job("amb_power")
def _(i):
    r = rng("power"); L = 16; n = T(L); t = np.arange(n) / SR; o = np.zeros((2, n + T(4)))
    for c in range(2): o[c, :n] += sum(g * np.sin(PI2 * f * t + r.uniform(0, 6)) for f, g in ((50, .5), (100, 1), (150, .16), (200, .4), (300, .2), (400, .09), (600, .04))) * (1 + .15 * np.sin(PI2 * t * 2 / L + c)) * .05
    o[:, :n] += bed(n, r, 40, 260, -.4, .3) * .07 + bed(n, r, 900, 4200, -.7, .7, .5) * .010
    for k in range(4): put(o, far(norm(body("steel", T(1.4), r)), 1.6, "far", 1300), [2.2, 6.9, 9.1, 13.7][k], r.random(), .05)
    m = T(3.4); w = np.arange(m) / m; put(o, far(bp(white(m, r), 900, 5000, 1) * np.interp(w, [0, .06, .5, 1], [0, 1, .5, 0]), .8, "far", 4000), 10.0, .75, .022)
    for k in range(32): put(o, thump(T(.3), 62, 48, .02, .09), k * .5, .5, .035)
    amb("amb_power", o, n, -29)
@job("amb_city")
def _(i):
    r = rng("city"); L = 18; n = T(L); o = np.zeros((2, n + T(5))); o[:, :n] += bed(n, r, 45, 340, -.6, .3) * .085 + bed(n, r, 1100, 7500, -.55, .15, 1) * .030
    for c in range(2):
        k = 1500; tt = r.uniform(0, L, k); a = r.random(k) ** 4; x = np.zeros(n + T(5)); w = grains(n + T(5), "grit", tt, a, r.uniform(.6, 1.2, k), r); o[c] += norm(w) * .10
    for (t0, p) in ((1.0, .1), (6.2, .9), (12.0, .35)): m = T(5.5); w = np.arange(m) / m; put(o, svf(pink(m, r), 420 + 1300 * np.sin(np.pi * w) ** 2, .6, "bp") * np.sin(np.pi * w) ** 2, t0, p, .10)
    m = T(6); t = np.arange(m) / SR; f = 560 + 190 * np.sin(PI2 * t / 3 - 1.57); put(o, far(np.sin(PI2 * np.cumsum(f) / SR) * np.sin(np.pi * t / 6) ** 2, 1.5, "far", 1300), 4.6, .8, .010); m = T(.6); t = np.arange(m) / SR; put(o, far((np.sin(PI2 * 370 * t) + np.sin(PI2 * 440 * t) + .4 * np.sin(PI2 * 1110 * t)) * np.sin(np.pi * t / .6) ** .5, 1.5, "far", 1500), 14.6, .2, .016); amb("amb_city", o, n, -28)
@job("amb_yard")
def _(i):
    r = rng("yard"); L = 20; n = T(L); o = np.zeros((2, n + T(5))); o[:, :n] += bed(n, r, 90, 600, -.9, .4) * .045
    for (f, p, rate, g) in ((4350, .15, 1.25, .020), (4720, .82, .8, .013), (3980, .5, .5, .009)):
        x = np.zeros(n + T(1)); c = int(L * rate)
        for k in range(c):
            for j in range(4): m = T(.016); z = np.sin(PI2 * f * np.arange(m) / SR) * np.hanning(m); add(x, z, float(k / rate + j * .031))
        o[0, :len(x)] += x * g * (1 - p); o[1, :len(x)] += x * g * p
    m = T(8); t = np.arange(m) / SR; e = np.sin(np.pi * t / 8) ** 1.6; tr = lp(pink(m, r), 380) * e * .5
    for k in range(13): [add(tr, thump(T(.15), 120, 70, .01, .03) * .8, float(.4 + k * .56 + d)) for d in (0, .085)]
    put(o, far(tr * e, .9, "far", 700), 3.0, .2, .06); m = T(1.6); t = np.arange(m) / SR; h = sum(np.sin(PI2 * f * t) + .5 * np.sin(PI2 * f * 2 * t) + .3 * np.sin(PI2 * f * 3 * t) for f in (311, 370)) * np.interp(t, [0, .08, .7, .72, .8, 1.4, 1.6], [0, 1, 1, .2, 1, 1, 0]); put(o, far(h, 1.8, "far", 1000), 8.2, .25, .010)
    for (t0) in (13.2, 13.9, 16.8): m = T(.5); t = np.arange(m) / SR; put(o, far(np.sin(PI2 * np.cumsum(np.interp(t, [0, .5], [430, 380])) / SR) * np.sin(np.pi * t / .5) ** 2 * (1 + .3 * np.sin(PI2 * 17 * t)), 1.2, "far", 1500), t0, .7, .022)   # an owl
    for k in range(3): put(o, far(norm(link(r, 1, 1.8)), .6), [5.6, 11.4, 18.5][k], .6, .010); 
    amb("amb_yard", o, n, -31)

def run(a):
    name, i = a; t = time.time()
    try: JOBS[name][0](i); return (name, i, time.time() - t, "")
    except Exception as e:
        import traceback; return (name, i, time.time() - t, traceback.format_exc())
if __name__ == "__main__":
    miss = "--missing" in sys.argv; pre = [a for a in sys.argv[1:] if a[0] != "-"]; L = [(k, i + 1) for k, (f, c) in JOBS.items() for i in range(c) if not pre or any(k.startswith(p) for p in pre)]
    there = lambda k, i: any(os.path.exists(os.path.join(OUT, f)) for f in (f"{k}_{i}.ogg", f"{k}.ogg"))
    if miss: L = [a for a in L if not there(*a)]
    limit(white(2000, rng(1))); grains(100, "brick", [0.0], [1], [1], rng(1)); modal(100, [100], 1, .1); svf(np.zeros(9), 100)
    with Pool(int(os.environ.get("JOBS", 6))) as p:
        bad = 0
        for r in p.imap_unordered(run, L):
            if r[3]: bad += 1; print("FAIL", r[0], r[1], r[3][-700:])
            elif r[2] > 6: print("slow", r[:3])
    print(len(L), "jobs,", bad, "failed")
