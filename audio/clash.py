"""Reads the score without playing it: long tune notes that sit a semitone above a chord note, and parallel fifths or leaps in the held parts."""
import music, band
from music import *
Z = np.zeros(8)
for m in (music, band):
    for f in ("wind", "piano", "bass", "glock", "harmonium"): setattr(m, f, lambda *a, **k: Z)
    m.drum = lambda *a, **k: Z
Stem.put = lambda *a, **k: None
N = "C C# D Eb E F F# G Ab A Bb B".split()
def tune(s, mel, who, vel=.7, pan=.5, g=1, stem=None, wet=0, legato=1, phrase=None, b0=0, loose=0, hum=0):
    for (b, d, m) in mel:
        c = s.at(b0 + b); pc = m % 12
        if d >= 1 and pc not in c[2]:
            bad = [N[x] for x in c[2] if (pc - x) % 12 == 1]
            if bad: print(f"  {s.name} bar {int((b0+b)//s.bpb)+1} beat {(b0+b)%s.bpb+1:g}: {N[pc]} ({d:g}) a semitone over {bad} in {[N[x] for x in c[2]]}")
Piece.tune = tune; Piece.done = lambda s, *a, **k: check(s)
def check(s):
    V = voicelead(s.C, 3, 55, 71); par = sum(1 for a, b in zip(V, V[1:]) for i in range(3) for j in range(i) if (a[i] - a[j]) % 12 in (0, 7) and (b[i] - b[j]) % 12 == (a[i] - a[j]) % 12 and a[i] != b[i]); leap = max(abs(x - y) for a, b in zip(V, V[1:]) for x, y in zip(a, b)); print(s.name, "parallels", par, "largest step", leap)
for n in ("lane", "row", "sea", "works", "city", "yard", "finale", "credits"): ALL[n]()
