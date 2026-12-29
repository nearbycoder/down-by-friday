"""The score. One tune, "Down by Friday": five notes walking down, D C B A ... and in every town the last one is withheld.
It only gets home (and then turns round and climbs) in the finale. Run: python music.py [piece ...]"""
import sys, json
from band import *

# The tune, in G. Each bar four beats. The minor is the same tune with the light gone.
MAJ_A1 = "D5/1.5 C5/.5 B4 A4 | B4/3 A4/.5 B4/.5 | C5/1.5 B4/.5 C5 E5 | A4/3 B4/.5 C5/.5 | D5/1.5 C5/.5 B4 G4 | E5/1.5 D5/.5 E5 G5 | C5/1.5 B4/.5 A4 C5 | D5/2 C5 A4"
MAJ_A1c = "G | Em | C | D7 | G/B | C | Am7 | D7sus:2 D7:2"
MAJ_A2 = "D5/1.5 C5/.5 B4 A4 | B4/3 A4/.5 B4/.5 | C5/1.5 B4/.5 C5 E5 | A4/3 B4/.5 C5/.5 | D5/1.5 E5/.5 G5 D5 | E5/1.5 D5/.5 C5 Eb5 | D5/1.5 C5/.5 B4 A4 | "
MAJ_A2c = "G | Em | C | D7 | G/B | C:2 Cm6:2 | G/D:2 D7:2 | "
HELD, HELDc = "B4/3 r", "Em7"                       # the last step never comes
HOME, HOMEc = "G4/4", "G"
MAJ_B = "E5/1.5 F#5/.5 G5 F#5 | E5/3 B4 | C5/1.5 D5/.5 E5 D5 | D5/2 B4/2 | C5/1.5 B4/.5 A4 C5 | E5/2 C#5 A4 | D5/3 C5/.5 B4/.5 | A4/2 B4 C5"
MAJ_Bc = "Em | Em/D | C | G/B | Am7 | A7/C# | D7sus | D7"
MIN_A1 = "D5/1.5 C5/.5 Bb4 A4 | Bb4/3 A4/.5 Bb4/.5 | C5/1.5 Bb4/.5 C5 Eb5 | A4/3 Bb4/.5 C5/.5 | D5/1.5 C5/.5 Bb4 G4 | Eb5/1.5 D5/.5 Eb5 G5 | C5/1.5 Bb4/.5 A4 C5 | D5/2 C5 A4"
MIN_A1c = "Gm | Ebmaj7 | Cm | D7 | Gm/Bb | Cm/Eb | Am7b5 | D7sus:2 D7:2"
MIN_A2 = "D5/1.5 C5/.5 Bb4 A4 | Bb4/3 A4/.5 Bb4/.5 | C5/1.5 Bb4/.5 C5 Eb5 | A4/3 Bb4/.5 C5/.5 | D5/1.5 Eb5/.5 G5 D5 | Eb5/1.5 D5/.5 C5 Eb5 | D5/1.5 C5/.5 Bb4 A4 | Bb4/3 r"
MIN_A2c = "Gm | Ebmaj7 | Cm | D7 | Gm/Bb | Cm | Gm/D:3 D7:1 | Ebmaj7"
MIN_B = "Eb5/1.5 F5/.5 G5 F5 | D5/3 Bb4 | C5/1.5 D5/.5 Eb5 D5 | D5/2 Bb4/2 | C5/1.5 Bb4/.5 Ab4 C5 | Eb5/2 C5 A4 | D5/3 C5/.5 Bb4/.5 | A4/2 Bb4 C5"
MIN_Bc = "Eb | Bb/D | Cm | Gm/Bb | Ab | Am7b5 | D7sus | D7"

def pchords(s, bpb):
    """-> [(start beat, beats, chord)]"""
    o = []; b = 0.0
    for bar in s.split("|"):
        c = bar.split(); 
        if not c: continue
        for x in c: n, _, d = x.partition(":"); d = float(d) * bpb / 4 if d else bpb / len(c); o.append((b, d, n)); b += d
    return o
def pmel(s, tr=0):
    o = []; b = 0.0
    for tok in s.replace("|", " ").split():
        n, _, d = tok.partition("/"); d = float(d) if d else 1.0
        if n != "r": o.append((b, d, midi(n) + tr))
        b += d
    return o
def join(*p): return " | ".join(x.strip().strip("|").strip() for x in p if x.strip())
def waltz_mel(mel, bars):
    """Four beats become two bars of three: long, short, long, short."""
    o = []; pos = {0: 0, .5: 1, 1: 2, 1.5: 2, 2: 3, 2.5: 4, 3: 5, 3.5: 5.5}
    on = {}
    for (b, d, m) in mel: on.setdefault(int(b // 4), []).append((b % 4, d, m))
    seq = []
    for i in range(bars):
        L = on.get(i, []); late = any(abs(x[0] - 3.5) < .01 for x in L)
        for (x, d, m) in L: p = pos[x]; p = 4 if late and x == 3 else 5 if late and x == 3.5 else p; seq.append([i * 6 + p, m, i * 4 + x + d])
    for j, (p, m, e) in enumerate(seq): nx = seq[j + 1][0] if j + 1 < len(seq) else bars * 6; o.append((p, min(nx - p, 5.0), m))
    return o

class Piece:
    def __init__(s, name, bpm, bpb, bars, chords, tr=0, swing=.5, minor=False, seed=1):
        s.name, s.bpm, s.bpb, s.bars, s.tr, s.swing = name, bpm, bpb, bars, tr, swing; s.beat = 60 / bpm; s.L = bars * bpb * s.beat; s.ch = pchords(chords, bpb); tot = s.ch[-1][0] + s.ch[-1][1]
        assert abs(tot - bars * bpb) < 1e-6, (name, "chords", tot / bpb, bars)
        s.C = [chord(c, tr) for (_, _, c) in s.ch]; s.bed, s.rhy, s.mel = (Stem(s.L, (name, k)) for k in ("bed", "rhythm", "melody")); s.r = rng("piece", name, seed)
        root = (7 + tr) % 12; s.scale = [(root + x) % 12 for x in ((0, 2, 3, 5, 7, 8, 10) if minor else (0, 2, 4, 5, 7, 9, 11))]
    def t(s, b, loose=.007):
        f = b % 1; b2 = np.floor(b) + (f / .5 * s.swing if f <= .5 else s.swing + (f - .5) / .5 * (1 - s.swing)); return b2 * s.beat + s.r.normal(0, loose)
    def at(s, b):
        for (b0, d, _), c in zip(s.ch, s.C):
            if b0 <= b < b0 + d: return c
        return s.C[-1]
    # players
    def tune(s, mel, who, vel=.72, pan=.55, g=1.0, stem=None, wet=.34, legato=.96, phrase=None, b0=0, loose=.010, hum=0):
        st = stem or s.mel; ph = phrase or 4 * s.bpb; top = {}; 
        for (b, d, m) in mel: k = int(b // ph); top[k] = max(top.get(k, 0), m)
        prev_end = -9
        for (b, d, m) in mel:
            k = int(b // ph); x = (b % ph) / ph; v = vel * (.86 + .16 * np.sin(np.pi * min(1, x * 1.15)) + .10 * (1 - (top[k] - m) / 9)) * (1.05 if b % s.bpb == 0 else .97) * s.r.uniform(.96, 1.04); dur = d * s.beat * (legato if d < 1.6 else .93)
            slur = abs(b - prev_end) < .02 and b % s.bpb != 0; y = who(m, dur, v, slur); st.put(y, s.t(b0 + b, loose) - .012, pan, g, wet); prev_end = b + d
    def w(s, inst): return lambda m, d, v, slur=False: wind(inst, m, d, min(v, 1), s.r, slur, .10 if d > 1.0 else 0)
    def pads(s, insts, vel=.42, lo=55, hi=71, stem=None, g=1.0, wet=.4, pans=(.25, .38, .72), rng_=None, dbl=True):
        """Held harmony. Notes common to neighbouring chords are simply held on."""
        V = voicelead(s.C, len(insts), lo, hi); a, z = rng_ or (0, s.bars * s.bpb)
        for i, ins in enumerate(insts):
            j = 0
            while j < len(V):
                k = j
                while k + 1 < len(V) and V[k + 1][i] == V[j][i] and s.ch[k + 1][0] + s.ch[k + 1][1] - s.ch[j][0] <= 2 * s.bpb: k += 1
                b = s.ch[j][0]; d = s.ch[k][0] + s.ch[k][1] - b
                if a <= b < z:
                    for q in range(2 if dbl else 1):
                        dur = d * s.beat * .97 + s.r.normal(0, .015); y = harmonium(V[j][i], dur, vel, s.r) if ins == "harmonium" else wind(ins, V[j][i], dur, vel * s.r.uniform(.94, 1.04), s.r, False, .18); (stem or s.bed).put(y, s.t(b, .014) - .02 + q * .011, pans[i] + (q - .5) * .10, g * (.62 if dbl else 1), wet)
                j = k + 1
        return V
    def comp(s, pat, who, vel=.5, lo=57, hi=74, k=3, stem=None, g=1.0, pan=.4, wet=.28, rng_=None, dur=.45, roll=.004):
        """Chords on the given beats of each bar."""
        V = voicelead(s.C, k, lo, hi); a, z = rng_ or (0, s.bars)
        for bar in range(a, z):
            for p in pat[bar % len(pat)]:
                p, d, vv = p if isinstance(p, tuple) else (p, dur, 1.0); b = bar * s.bpb + p
                for (b0, dd, _), v in zip(s.ch, V):
                    if b0 <= b < b0 + dd:
                        t = s.t(b)
                        for i, m in enumerate(v): (stem or s.bed).put(who(m, d * s.beat, vel * vv * s.r.uniform(.9, 1.08)), t + i * roll + abs(s.r.normal(0, .002)), pan + (i - 1) * .04, g, wet)
    def P(s, m, d, v, slur=False): return piano(m, d, min(v, 1), s.r)
    def bassl(s, pat, who, vel=.6, lo=33, hi=47, stem=None, g=1.0, pan=.5, wet=.14, rng_=None, dur=.9):
        """pat: per bar a list of (beat, what) with what = r(oot/bass) 5 3 8 w(alk up to the next)"""
        R = bassline(s.C, lo, hi); a, z = rng_ or (0, s.bars)
        for bar in range(a, z):
            for (p, what, *dv) in pat[bar % len(pat)]:
                b = bar * s.bpb + p; i = max(j for j, c in enumerate(s.ch) if c[0] <= b + 1e-6); c = s.C[i]; m = R[i]; f = [x for x in range(m - 7, m + 9) if x % 12 == c[2][2 if len(c[2]) > 2 else 1]]; nx = R[(i + 1) % len(R)]; th = [x for x in range(m - 6, m + 8) if x % 12 == c[2][1]]
                n = {"r": m, "5": min(f, key=lambda x: abs(x - m + 3)) if f else m, "3": min(th, key=lambda x: abs(x - m - 3)), "8": m + 12 if m + 12 <= hi + 7 else m, "w": nx + (-1 if nx > m else 1 if nx < m else -5 if nx - 5 >= lo - 3 else 2), "u": m + (nx - m) // 2 if abs(nx - m) > 2 else m}[what]
                if what == "u": n = min((x for x in range(m - 5, m + 8) if x % 12 in s.scale), key=lambda x: abs(x - (m + nx) / 2) + (3 if x == m else 0))
                (stem or s.rhy).put(who(n, (dv[0] if dv else dur) * s.beat, vel * (1.06 if p == 0 else .92) * s.r.uniform(.94, 1.05)), s.t(b, .006) - .004, pan, g, wet)
    def kit(s, pat, stem=None, g=1.0, rng_=None):
        """pat: name -> list (per bar, cycling) of beats or (beat, vel)"""
        a, z = rng_ or (0, s.bars); pan = {"kick": .5, "bassdrum": .5, "tap": .42, "snare": .45, "swish": .38, "hat": .64, "wood": .7, "anvil": .74, "clank": .3, "steam": .8, "tri": .7, "cymbal": .6, "swell": .6}
        for k, bars in pat.items():
            for bar in range(a, z):
                for p in bars[bar % len(bars)]: p, v = p if isinstance(p, tuple) else (p, .7); (stem or s.rhy).put(drum(k, v * s.r.uniform(.86, 1.08), s.r), s.t(bar * s.bpb + p, .005), pan[k], g, .45 if k in ("anvil", "clank", "steam", "tri") else .18)
    def under(s, mel, inst="flugel", vel=.5, pan=.42, g=.8, b0=0, stem=None):
        s.tune([(b, d, below(m, s.at(b0 + b)[2], s.scale)) for (b, d, m) in mel], s.w(inst), vel, pan, g, stem, b0=b0)
    def done(s, target=-18.0, mix=(1, 1, 1), q=(.10, .02, .06), single=False, tail_kind="hall"):
        S = [st.out(tail_kind) * m for st, m in zip((s.bed, s.rhy, s.mel), mix)]; full = sum(S); full = full[:, :s.n_()] if single else full; g = db(target - lufs(full)); S = [limit(x * g, db(-3.5), .12) for x in S]
        if single: abr("mus_" + s.name, limit(sum(S), db(-2.5), .12), 48)
        else:
            S = [S[0]] + [np.tile(limit(lp(x.mean(axis=0) * 1.12, f, 4), db(-3.5), .12), (2, 1)) for x, f in zip(S[1:], (7000, 9500))]
            for x, k, br in zip(S, ("bed", "rhythm", "melody"), (46, 32, 32)): abr(f"mus_{s.name}_{k}", x if k == "bed" else x[0], br)
        json.dump([s.name, round(s.L, 6), s.bpm, s.bpb, s.bars, [round(lufs(x[:, :T(s.L)]), 1) for x in S], round(lufs(sum(S)), 1), round(20 * np.log10(np.abs(sum(S)).max()), 1)], open(os.path.join(TMP, s.name + ".json"), "w"))
    def n_(s): return s.bed.N
TMP = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "scratch", "audio"); os.makedirs(TMP, exist_ok=True)

# the towns --------------------------------------------------------------------------------------------------------
def lane():
    """Nether Wallop Lane. Morning. One cornet, an upright, a plucked bass, brushes. Nobody is in a hurry."""
    Cx = "C | G/B | Am7 | G | C | A7/C# | D7sus | D7"; mid = "G4/.5 A4/.5 B4 E5/2 | D5/3 r | C5/.5 D5/.5 E5 C5 A4 | B4/3 r | E5/1.5 D5/.5 C5 G4 | A4/1.5 B4/.5 C#5 E5 | D5/3 r | r/2 B4 C5"
    p = Piece("lane", 92, 4, 24, join(MAJ_A1c, MAJ_A2c, HELDc, Cx), 0, .58)
    p.comp([[(0, .9, .8), (1, .4, .75), (2, .9, .7), (3, .4, .75)], [(0, .9, .8), (1, .4, .7), (2.5, .5, .7), (3, .6, .75)]], p.P, .46, 57, 74, 3, g=1.0, pan=.36); p.pads(["horn", "horn", "euph"], .34, 53, 69, g=.55)
    p.bassl([[(0, "r", 1.6), (2, "5", 1.3)], [(0, "r", 1.6), (2, "5", .9), (3, "w", .8)]], lambda m, d, v: bass(m, d, v, p.r), .66, 31, 45)
    p.kit({"swish": [[(0, .8), (2, .8)]], "tap": [[(1, .5), (3, .6)], [(1, .5), (2.5, .25), (3, .6)]], "kick": [[(0, .32)], [(0, .32), (2.5, .18)]], "hat": [[1, 3]]})
    a = pmel(join(MAJ_A1, MAJ_A2, HELD)); p.tune(a, p.w("cornet"), .60, .58, .95); p.under([x for x in a if x[0] >= 32], "flugel", .46, .44, .62, 0)
    p.tune(pmel(mid), lambda m, d, v, sl: p.P(m, d * 1.3, v), .62, .40, 1.0, b0=64); p.tune(pmel(mid, 12), lambda m, d, v, sl: p.P(m, d, v), .34, .44, .7, b0=64); p.done(mix=(.95, .95, 1.05))
def row():
    """Tanner's Row. The whole works band, in the wet, marching slower than it means to. A minor."""
    Cx = "Ebmaj7 | Bb/D | Cm7 | Gm | Ebmaj7 | F7/C | D7sus | D7"; mid = "G4/2 Bb4/2 | F4/3 G4/.5 A4/.5 | Bb4/1.5 A4/.5 G4 Eb4 | D4/3 r | G4/2 Bb4/2 | A4/1.5 C5/.5 Eb5 C5 | D5/3 r | A4/2 C5/2"
    p = Piece("row", 84, 4, 24, join(MIN_A1c, MIN_A2c, Cx), 2, .5, True)
    p.pads(["horn", "horn", "euph"], .46, 55, 71, g=.9); p.comp([[(1, .28, 1), (3, .28, .9)], [(1, .28, 1), (3, .28, .9), (3.5, .22, .6)]], lambda m, d, v: wind("horn", m, d, v, p.r), .50, 57, 72, 3, g=.62, pan=.3)
    p.bassl([[(0, "r", .75), (2, "5", .7)], [(0, "r", .75), (2, "5", .7), (3, "w", .6)]], lambda m, d, v: wind("tuba", m, d, v, p.r), .70, 31, 46, g=1.15); p.kit({"bassdrum": [[(0, .55), (2, .4)]], "snare": [[(1, .30), (3, .32)], [(1, .30), (2.75, .13), (3, .32), (3.5, .16), (3.75, .14)]], "cymbal": [[], [], [], [], [], [], [], [(3, .22)]]})
    a = pmel(join(MIN_A1, MIN_A2), 2); p.tune(a, p.w("cornet"), .70, .60, .95); p.under(a, "cornet", .50, .50, .55); p.tune(pmel(mid, 2), p.w("euph"), .74, .64, 1.15, b0=64); p.tune(pmel(mid, 14), p.w("flugel"), .40, .4, .5, b0=64); p.done(mix=(.9, .9, 1.05))
def sea():
    """Saltby-on-Sea. A waltz off the end of the pier, harmonium and glockenspiel, B flat, slightly seasick."""
    Cb = "G | Em | C | D7 | G/B | C | Am7 | D7 "; p = Piece("sea", 138, 3, 48, join(*[" | ".join(" | ".join([c.split(":")[0]] if ":" not in x else [y.split(":")[0]])
        for x in b.split("|") if x.strip() for y in (x.split() * 2)[:2] for c in [y]) for b in (MAJ_A1c, join(MAJ_A2c, HELDc), MAJ_Bc)]), 3, .5)
    p.comp([[(1, .4, .9), (2, .4, .75)]], lambda m, d, v: harmonium(m, d, v, p.r), .52, 60, 77, 3, g=.75, pan=.34, wet=.3, roll=0); p.pads(["horn", "horn", "euph"], .34, 58, 73, g=.62)
    p.bassl([[(0, "r", 1.2)], [(0, "5", 1.0)]], lambda m, d, v: wind("tuba", m, d, v * .85, p.r), .60, 32, 47, g=.85); p.bassl([[(0, "r", 1.6)], [(0, "5", 1.6)]], lambda m, d, v: bass(m, d, v, p.r), .5, 32, 47, g=.6)
    p.kit({"swish": [[(0, .5)]], "tap": [[(1, .36), (2, .30)]], "kick": [[(0, .30)]], "tri": [[], [], [], [(2, .5)]], "wood": [[], [], [], [], [], [], [(1, .4), (2, .4)], [(0, .45)]]})
    a = waltz_mel(pmel(join(MAJ_A1, MAJ_A2, HELD, MAJ_B), 3), 24); p.tune([x for x in a if x[0] < 48 or x[0] >= 96], p.w("cornet"), .58, .60, .9, phrase=24); p.tune([x for x in a if 48 <= x[0] < 96], p.w("euph"), .62, .55, 1.0, phrase=24); p.tune([(b, d, m + 12) for b, d, m in a if 48 <= b < 96 or b >= 120], lambda m, d, v, sl: glock(m, d, v, p.r), .5, .36, .62, phrase=24, wet=.5); p.under([x for x in a if x[0] >= 96], "flugel", .44, .45, .6); p.done(mix=(.95, .95, 1.05))
def works():
    """Cold Ash Works. The tune at half speed in the low brass over a machine that never gets switched off. E minor."""
    cs = "Gm | Gm/F | Ebmaj7 | D7sus:2 D7:2 | Gm/Bb | Cm7 | Am7b5 | D7 | Ebmaj7 | Cm/Eb | Gm/D | D7b9 | Gm | Ab | Am7b5:2 D7:2 | Eb | Cm | Gm/Bb | D7sus | D7"; p = Piece("works", 76, 4, 20, cs, -3, .5, True)
    tn = "D5/3 C5 | Bb4/2 A4/2 | Bb4/4 | r/2 A4 C5 | D5/3 C5 | Eb5/2 D5 C5 | C5/2 A4/2 | A4/3 r | Bb4/2 D5/2 | C5/3 Bb4 | Bb4/2 A4/2 | A4/3 r | D5/3 C5 | C5/2 Eb5/2 | D5 C5 A4 F#4 | G4/4 | Eb5/3 D5 | D5/2 Bb4/2 | A4/4 | r/4"
    p.pads(["horn", "horn", "euph"], .42, 52, 68, g=.95, wet=.55); p.comp([[(0, 3.9, 1)]], lambda m, d, v: harmonium(m, d, v, p.r), .5, 48, 62, 2, g=.42, pan=.6, roll=0)
    p.bassl([[(0, "r", 2.6), (3, "r", .8)], [(0, "r", 3.4)]], lambda m, d, v: wind("tuba", m, d, v, p.r), .66, 28, 43, g=1.1, wet=.3); p.bassl([[(0, "r", .45), (.5, "r", .4), (1.5, "r", .4), (2, "r", .45), (2.5, "5", .4), (3.5, "r", .4)]], lambda m, d, v: bass(m, d, v, p.r), .46, 28, 43, g=.8)
    p.kit({"clank": [[(0, .6), (2.5, .4)], [(0, .6), (1.5, .3), (2.5, .4)]], "anvil": [[(3, .34)], [(1, .22), (3, .34)]], "steam": [[(1, .8)], [(1, .8), (3.5, .5)]], "bassdrum": [[(0, .5), (2, .28)]], "tap": [[(1, .2), (1.5, .14), (3, .24), (3.5, .14)]]})
    a = pmel(tn, -3 - 12); p.tune(a, p.w("euph"), .78, .62, 1.2, wet=.5, phrase=16); p.tune([(b, d, m + 12) for b, d, m in a if b >= 32], p.w("horn"), .52, .36, .62, wet=.6, phrase=16); p.done(mix=(1, .9, 1.1))
def city():
    """The City. Rain, neon, a cornet with a mute in it, and the piano from the hotel bar. F minor, swung."""
    A = "Gm9 | Ebmaj9 | Cm9 | D7b9 | Gm9/Bb | Cm9 | Am7b5 | D7b9"; B = "Ebmaj9 | Bbmaj7/D | Cm9 | Gm9 | Abmaj7 | Am7b5 | D7sus | D7b9"; A2 = "Gm9 | Ebmaj9 | Cm9 | D7b9 | Gm9/Bb | Cm9 | Gm7/D:2 D7b9:2 | Ebmaj9"; E = "Am7b5 | D7b9 | Gm9 | Gm9"
    p = Piece("city", 108, 4, 28, join(A, A2, B, E), -2, .64, True); p.comp([[(.5, .5, .8), (2.5, .4, .9)], [(1.5, .9, .85)], [(.5, .35, .7), (1.5, .35, .8), (3.5, .8, .8)], [(0, 1.4, .8), (2.5, .4, .7)]], p.P, .50, 55, 73, 4, g=.95, pan=.36, roll=.007); p.pads(["horn", "horn", "euph"], .28, 53, 69, g=.45, wet=.6)
    p.bassl([[(0, "r"), (1, "3"), (2, "5"), (3, "w")], [(0, "r"), (1, "5"), (2, "u"), (3, "w")], [(0, "r"), (1, "3"), (2, "5"), (2.5, "5", .4), (3, "w")]], lambda m, d, v: bass(m, d, v, p.r), .64, 29, 45, g=1.0, dur=.92); p.kit({"swish": [[(0, .8), (1, .5), (2, .8), (3, .5)]], "hat": [[1, 3]], "tap": [[(0, .25), (1, .42), (1.5, .16), (2, .25), (3, .44), (3.5, .2)], [(0, .25), (1, .42), (2, .25), (2.5, .14), (3, .44)]], "kick": [[(0, .25)], [(0, .25), (2.5, .2)]], "cymbal": [[(0, .14)], [], [], []]})
    j = "r/.5 D5 C5/.5 Bb4/.5 A4/1.5 | Bb4/2.5 r/.5 A4/.5 Bb4/.5 | C5/1.5 Bb4/.5 C5/.5 Eb5/1.5 | A4/2.5 r/.5 Bb4/.5 C5/.5 | r/.5 D5 C5/.5 Bb4/.5 G4/1.5 | r/.5 Eb5 D5/.5 Eb5/.5 G5/1.5 | C5/1.5 Bb4/.5 A4/.5 C5/1.5 | Eb5/1.5 D5/.5 C5 A4"
    tail = "C5/1.5 Bb4/.5 A4 C5 | D5/2.5 r/.5 C5/.5 A4/.5 | Bb4/3 r | r/4"; p.tune(pmel(join(j, MIN_A2), -2), p.w("muted"), .62, .60, .85, wet=.5, loose=.016); p.tune(pmel(MIN_B, -2), p.P if False else (lambda m, d, v, sl: p.P(m, d * 1.4, v)), .66, .42, 1.0, b0=64); p.tune(pmel(MIN_B, -2 - 12), p.w("flugel"), .42, .62, .6, b0=64, wet=.5); p.tune(pmel(tail, -2), p.w("muted"), .55, .60, .8, b0=96, wet=.5); p.done(mix=(.95, .95, 1.0))
def yard():
    """The yard. The upright in the crew hut and a harmonium with a slow leak. Dusk."""
    cs = "G | Gmaj7/F# | Em7 | Em7/D | Cmaj7 | G/B | Am7 | D7sus:2 D7:2 | G | Gmaj7/F# | Em7 | G/D | C | Cm6 | G/D:2 D7:2 | Em7 | Cmaj9 | D7sus"
    mel = "D5/1.5 C5/.5 B4 A4 | B4/3 r | r B4 E5 D5 | B4/3 A4/.5 B4/.5 | C5/1.5 B4/.5 C5 E5 | D5/3 B4 | C5/1.5 B4/.5 A4 G4 | A4/3 r | D5/1.5 C5/.5 B4 A4 | B4/3 r | r/.5 B4/.5 E5 G5 F#5 | D5/3 B4/.5 C5/.5 | E5/1.5 D5/.5 E5 G5 | Eb5/2 C5 A4 | D5/1.5 C5/.5 B4 A4 | B4/4 | r/4 | r/4"
    p = Piece("yard", 66, 4, 18, cs, 0, .5); p.comp([[(0, 3.95, 1)]], lambda m, d, v: harmonium(m, d, v, p.r), .55, 53, 69, 3, g=.95, pan=.56, wet=.4, roll=0); R = bassline(p.C, 36, 50)
    for i, (b, d, _) in enumerate(p.ch): p.bed.put(harmonium(R[i], d * p.beat * .98, .4, p.r), p.t(b), .5, .6, .3)
    V = voicelead(p.C, 3, 52, 67)
    for bar in range(p.bars):   # left hand: a slow broken chord, never quite even
        for j, bt in enumerate((0, .5, 1, 1.5, 2, 2.5, 3)):
            b = bar * 4 + bt; i = max(k for k, c in enumerate(p.ch) if c[0] <= b); v = V[i]; m = [R[i], v[0], v[1], v[2], v[1], v[0], v[1]][j]
            if bar in (15, 17) and j > 3: continue
            p.rhy.put(p.P(m, 2.2 * p.beat, .40 + (.12 if j == 0 else 0) + p.r.uniform(-.04, .04)), p.t(b, .012), .40 + .02 * j, 1.0, .34)
    m = pmel(mel); p.tune(m, lambda q, d, v, sl: p.P(q, d * 1.35, v), .64, .48, 1.15, wet=.4, loose=.014); p.tune([(b, d, below(q, p.at(b)[2], p.scale)) for b, d, q in m if b % 4 == 0 and b >= 32], lambda q, d, v, sl: p.P(q, d * 1.2, v), .40, .46, .8, wet=.4); p.tune([(b, d, q - 12) for b, d, q in m if b >= 32], p.w("flugel"), .34, .62, .42, wet=.6); p.done(mix=(.42, 1.0, 1.15))
CODA, CODAc = "G4/1.5 A4/.5 B4 C5 | D5/3 D5/.5 E5/.5 | G5/2 F#5 A5 | G5/4 | r/4 | r/4", "G | Em7 | C:2 D7:2 | G | C/G | G"        # and up again: five steps, the other way
def tutti(p, a0, a1, b, a2, coda, lift=True):
    """The whole tune, the whole band. a0.. are start bars."""
    A1, A2, B, C = pmel(MAJ_A1), pmel(join(MAJ_A2, HOME)), pmel(MAJ_B), pmel(CODA); W = p.w
    return A1, A2, B, C
def finale():
    """It has to be up by Friday. The tune entire, for once with its last note, and then the five notes climb."""
    cs = join(MAJ_A1c, MAJ_A2c, HOMEc, MAJ_Bc, MAJ_A2c, HOMEc, CODAc); p = Piece("finale", 88, 4, 38, cs, 0, .5); A1, A2, B, C = tutti(p, 0, 0, 0, 0, 0)
    p.pads(["horn", "horn", "euph"], .46, 55, 71, g=.85, wet=.45); p.comp([[(0, 1.8, .9), (2, 1.8, .7)]], lambda m, d, v: harmonium(m, d, v, p.r), .45, 53, 69, 3, g=.42, pan=.6, roll=0); p.comp([[(0, .9, .9), (1, .9, .6), (2, .9, .75), (3, .9, .6)]], p.P, .44, 57, 74, 3, g=.75, pan=.36)
    p.bassl([[(0, "r", 1.7), (2, "5", 1.5)], [(0, "r", 1.7), (2, "5", .9), (3, "w", .8)]], lambda m, d, v: wind("tuba", m, d, v, p.r), .62, 31, 46, g=.95); p.bassl([[(0, "r", 1.8), (2, "5", 1.8)]], lambda m, d, v: bass(m, d, v, p.r), .55, 31, 46, g=.65)
    p.kit({"swish": [[(0, .6), (2, .6)]], "tap": [[(1, .42), (3, .46)]], "kick": [[(0, .34), (2, .2)]]}, rng_=(0, 16)); p.kit({"snare": [[(1, .28), (3, .30)], [(1, .28), (3, .3), (3.5, .16)]], "bassdrum": [[(0, .5), (2, .34)]], "cymbal": [[(0, .34)], [], [], [], [], [], [], []], "swell": [[], [], [], [], [], [], [], [(2, .4)]]}, rng_=(16, 36))
    p.tune(A1, W1(p, "flugel"), .56, .56, .95); p.tune(A2, W1(p, "cornet"), .66, .58, .9, b0=32); p.under(A2, "flugel", .50, .44, .62, 32); p.tune([(b, d, m - 12) for b, d, m in B], W1(p, "euph"), .76, .62, 1.0, b0=64); p.tune(B, W1(p, "cornet"), .52, .54, .6, b0=64); p.tune(A2, W1(p, "cornet"), .84, .58, .9, b0=96); p.under(A2, "cornet", .66, .46, .62, 96); p.tune([(b, d, m - 12) for b, d, m in A2], W1(p, "euph"), .66, .66, .6, b0=96); p.tune([(b, d, m + 12) for b, d, m in A2], lambda m, d, v, s: glock(m, d, v, p.r), .4, .34, .42, b0=96, wet=.5)
    p.tune(C, W1(p, "cornet"), .86, .58, .9, b0=128); p.under(C, "cornet", .66, .46, .6, 128); p.tune([(b, d, m - 12) for b, d, m in C], W1(p, "euph"), .7, .66, .65, b0=128); p.done(mix=(.9, .9, 1.05), single=True)
def W1(p, i): return p.w(i)
def credits_():
    """Credits. The piano has it first, alone, as if working out how it went. Then everyone comes back in."""
    cs = join(MAJ_A2c, HOMEc, MAJ_A1c, MAJ_A2c, HOMEc, MAJ_Bc, MAJ_A2c, HOMEc, CODAc); p = Piece("credits", 100, 4, 46, cs, 0, .56); A1, A2, B, C = tutti(p, 0, 0, 0, 0, 0); pn = lambda m, d, v, s: p.P(m, d * 1.4, v)
    p.tune(A2, pn, .62, .46, 1.15, loose=.016); V = voicelead(p.C, 3, 50, 66)
    for (b, d, _), v, r in zip(p.ch, V, bassline(p.C, 36, 50)):
        if b < 32: [p.bed.put(p.P(m, d * p.beat * 1.1, .38), p.t(b + j * .5 if j else b, .012), .4, 1.0, .34) for j, m in enumerate([r] + v)]
    p.pads(["horn", "horn", "euph"], .42, 55, 71, g=.8, wet=.45, rng_=(32, 184)); p.comp([[(0, .9, .8), (1, .4, .7), (2, .9, .7), (3, .4, .7)]], p.P, .46, 57, 74, 3, g=.85, pan=.36, rng_=(8, 44)); p.bassl([[(0, "r", 1.6), (2, "5", 1.3)], [(0, "r", 1.6), (2, "5", .9), (3, "w", .8)]], lambda m, d, v: bass(m, d, v, p.r), .64, 31, 45, rng_=(8, 46)); p.bassl([[(0, "r", 1.4), (2, "5", 1.2)]], lambda m, d, v: wind("tuba", m, d, v, p.r), .55, 31, 46, g=.8, rng_=(24, 46))
    p.kit({"swish": [[(0, .8), (2, .8)]], "tap": [[(1, .5), (3, .55)], [(1, .5), (2.5, .22), (3, .55)]], "kick": [[(0, .34)], [(0, .34), (2.5, .2)]], "hat": [[1, 3]], "cymbal": [[(0, .2)], [], [], [], [], [], [], []]}, rng_=(8, 44))
    p.tune(A1, W1(p, "flugel"), .6, .56, 1, b0=32); p.tune(A2, W1(p, "cornet"), .64, .58, .9, b0=64); p.under(A2, "flugel", .5, .44, .62, 64); p.tune(B, pn, .66, .42, 1.1, b0=96); p.tune([(b, d, m - 12) for b, d, m in B], W1(p, "euph"), .66, .64, .9, b0=96); p.tune(A2, W1(p, "cornet"), .8, .58, .9, b0=128); p.under(A2, "cornet", .62, .46, .6, 128); p.tune([(b, d, m - 12) for b, d, m in A2], W1(p, "euph"), .62, .66, .6, b0=128); p.tune(C, W1(p, "cornet"), .82, .58, .9, b0=160); p.under(C, "flugel", .62, .46, .62, 160); p.done(mix=(.95, .9, 1.05), q=(.12, 0, 0), single=True)

# short pieces, in G; the game shifts them to the key of the town ------------------------------------------------------------
def sting(name, L, f, target=-15, kind="hall", v=1):
    p = Piece("x" + name, 100, 4, 8, "G | G | G | G | G | G | G | G"); f(p); y = (p.bed.out(kind) + p.rhy.out(kind) + p.mel.out(kind))[:, :T(L)]; save(f"sting_{name}_{v}", y, q=.18, target=None, tail_fade=min(1.2, L * .4)); return y
def chordat(p, ins, ms, t, d, v, g=.8, pans=None):
    for i, m in enumerate(ms): p.mel.put(wind(ins if isinstance(ins, str) else ins[i], m, d, v, p.r, False, .1), t + p.r.normal(0, .006) + .004 * i, (pans or [.3, .42, .56, .68, .5])[i % 5], g, .45)
def s_fall1(p):   # low fifths and a ninth: neither major nor minor, so it sits over any town
    p.rhy.put(drum("bassdrum", 1, p.r), 0, .5, 1.3, .5); chordat(p, ["tuba", "euph", "horn", "horn", "cornet"], [31, 43, 50, 57, 62], .02, 1.5, .92, 1.0); chordat(p, ["tuba", "euph", "horn", "horn", "cornet"], [36, 43, 52, 60, 67], 1.75, 1.9, .80, .85); p.rhy.put(drum("cymbal", 1, p.r), 1.74, .6, 1.4, .5)
def s_fall2(p):
    p.rhy.put(drum("bassdrum", 1, p.r), 0, .5, 1.3, .5)
    for i, m in enumerate((62, 60, 59 - 1 + 1, 57)): chordat(p, ["horn", "euph"], [m, m - 12], .02 + i * .26, .24 if i < 3 else 1.9, .86, 1.0)
    chordat(p, ["tuba", "euph", "horn"], [38, 45, 50], .80, 1.9, .84, .95); p.rhy.put(drum("bassdrum", .8, p.r), .80, .5, 1.1, .5)
def s_ontime(p):  # down by Friday: D C B A, and this once a G
    b = .34
    for i, (bt, d, m) in enumerate(((0, 1.4, 74), (1.5, .45, 72), (2, .95, 71), (3, .95, 69), (4, 4.2, 67))): chordat(p, ["cornet", "cornet", "horn", "euph"], [m, below(m, [[7, 11, 2], [0, 4, 7], [7, 11, 2], [2, 6, 9], [7, 11, 2]][i], p.scale), [59, 60, 59, 60, 59][i], [55, 52, 50, 54, 50][i]], bt * b, d * b, .74 if i < 4 else .84, .8)
    for bt, m in ((0, 43), (2, 38), (3, 38), (4, 31)): p.bed.put(wind("tuba", m, (.9 if bt < 4 else 4) * b, .7, p.r), bt * b, .5, 1.0, .3)
    for bt in (2, 2.5, 3, 3.25, 3.5, 3.75): p.rhy.put(drum("snare", .25 + .06 * bt, p.r), bt * b, .45, 1, .3)
    p.rhy.put(drum("bassdrum", .8, p.r), 4 * b, .5, 1, .3); p.rhy.put(drum("cymbal", .8, p.r), 4 * b, .6, 1.2, .4)
    for i, m in enumerate((79, 83, 86)): p.bed.put(glock(m, 1, .5, p.r), (5 + i * .5) * b, .35, .7, .5)
def s_late(p):    # the same, down a corridor, not quite getting there
    b = .46
    for i, (bt, d, m) in enumerate(((0, 1.4, 74), (1.5, .45, 72), (2, .95, 71), (3, .95, 69), (4, 3.6, 71))): chordat(p, ["flugel", "horn", "euph"], [m, [59, 60, 59, 60, 59][i], [50, 52, 55, 54, 52][i]], bt * b, d * b, .54, .9)
    for bt, m in ((0, 43), (2, 38), (4, 40)): p.rhy.put(bass(m, 1.5, .6, p.r), bt * b, .5, .9, .2)
def s_found(p):
    for i, m in enumerate((67, 71, 74, 79)): p.mel.put(p.P(m, 1.6, .55 + .05 * i), i * .13, .42, 1.0, .5); p.mel.put(glock(m + 12, 1, .5, p.r), i * .13 + .01, .6, .8, .5)
    p.bed.put(harmonium(55, 1.6, .4, p.r), .1, .5, .7, .5); p.bed.put(harmonium(62, 1.6, .4, p.r), .1, .55, .6, .5)
def s_lost(p):
    for i, m in enumerate((67, 66, 63)): p.mel.put(p.P(m, 1.8, .5), i * .42, .45, 1.1, .5); p.mel.put(wind("flugel", m - 12, .5 if i < 2 else 1.5, .4, p.r), i * .42, .6, .7, .6)
    p.rhy.put(p.P(36, 2.4, .5), .84, .4, 1.0, .5); p.bed.put(p.P(55, 2.0, .35), .85, .5, .8, .5)
def s_move(p):    # pack it up, next town: the tune begins and the road takes it
    b = .5
    for i, (bt, d, m) in enumerate(((0, 1.4, 62), (1.5, .45, 64), (2, .95, 67), (3, .95, 69), (4, 4, 74))): chordat(p, ["cornet", "horn", "euph"], [m, [59, 60, 60, 62, 66][i], [50, 52, 55, 54, 57][i]], bt * b, d * b, .62 + .04 * i, .85)
    for bt, m in ((0, 43), (2, 48), (3, 50), (4, 38)): p.rhy.put(bass(m, 1.2, .7, p.r), bt * b, .5, .9, .2); p.bed.put(wind("tuba", m, .8, .5, p.r), bt * b, .5, .7, .3)
    p.rhy.put(drum("swell", .8, p.r), 4 * b - 1.6, .6, 1.4, .4); p.rhy.put(drum("cymbal", .7, p.r), 4 * b, .6, 1.2, .4)
def stings():
    sting("fall", 5.0, s_fall1, v=1); sting("fall", 4.2, s_fall2, v=2); sting("ontime", 4.6, s_ontime, v=1); sting("late", 4.8, s_late, v=1); sting("found", 3.0, s_found, v=1); sting("lost", 3.6, s_lost, v=1); sting("move", 5.6, s_move, v=1)
ALL = {"lane": lane, "row": row, "sea": sea, "works": works, "city": city, "yard": yard, "finale": finale, "credits": credits_, "stings": stings}
def go(n):
    import time, traceback; t = time.time()
    try: ALL[n](); return n, round(time.time() - t, 1), ""
    except Exception: return n, 0, traceback.format_exc()[-900:]
if __name__ == "__main__":
    from multiprocessing import Pool
    names = sys.argv[1:] or list(ALL); piano(60, .2, .5, rng(1)); wind("horn", 60, .2, .5, rng(1)); bass(40, .2, .5, rng(1)); drum("tap", .5, rng(1))
    with Pool(int(os.environ.get("JOBS", 6))) as p:
        for r in p.imap_unordered(go, names): print(*r, flush=True)
    rows = [json.load(open(os.path.join(TMP, n + ".json"))) for n in ALL if n != "stings" and os.path.exists(os.path.join(TMP, n + ".json"))]
    open(os.path.join(OUT, "music.txt"), "w").write("".join(f"mus_{r[0]} {r[1]} {r[2]} {r[3]}\n" for r in rows))
    for r in rows: print(r)
