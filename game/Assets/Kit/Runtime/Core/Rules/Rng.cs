using System;
using System.Collections.Generic;

namespace Kit
{
    /// <summary>PCG32. The same seed gives the same numbers on every platform, and it can sit inside a save. Give loot, weather and layout one each, so that adding a sparkle does not change the loot.</summary>
    [Serializable]
    public class Rng
    {
        public ulong State, Stream;
        public Rng() : this(1) { }
        public Rng(ulong seed, ulong stream = 54) { Stream = stream << 1 | 1; State = 0; Next(); State += seed; Next(); }
        public static Rng FromText(string s, ulong stream = 54) { ulong h = 14695981039346656037; foreach (char c in s) h = (h ^ c) * 1099511628211; return new Rng(h, stream); }
        public uint Next() { ulong o = State; State = o * 6364136223846793005 + (Stream | 1); uint x = (uint)((o >> 18 ^ o) >> 27); int r = (int)(o >> 59); return x >> r | x << (-r & 31); }
        /// <summary>From 0 up to but never 1.</summary>
        public double Unit() => ((ulong)(Next() >> 5) * 67108864 + (Next() >> 6)) / 9007199254740992.0;
        public double Range(double a, double b) => a + Unit() * (b - a);
        public float Range(float a, float b) => (float)(a + Unit() * (b - a));
        /// <summary>A whole number from a up to but not including b.</summary>
        public int Int(int a, int b) => b <= a ? a : a + (int)((ulong)Next() * (ulong)((long)b - a) >> 32);
        public bool Chance(double p) => Unit() < p;
        /// <summary>A bell curve.</summary>
        public double Bell(double mean = 0, double spread = 1) => mean + spread * Math.Sqrt(-2 * Math.Log(1 - Unit())) * Math.Cos(2 * Math.PI * Unit());
        public T Pick<T>(IList<T> l) => l.Count == 0 ? default : l[Int(0, l.Count)];
        /// <summary>An index, chosen in proportion to its weight.</summary>
        public int Weighted(IList<double> w) { double t = 0; foreach (double x in w) t += Math.Max(0, x); if (t <= 0) return -1; double r = Unit() * t; for (int i = 0; i < w.Count; i++) { r -= Math.Max(0, w[i]); if (r < 0) return i; } return w.Count - 1; }
        public void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Int(0, i + 1); (l[i], l[j]) = (l[j], l[i]); } }
        public Rng Fork(ulong stream) => new Rng((ulong)Next() << 32 | Next(), stream);
    }

    /// <summary>A chance that never goes on a long losing run: every miss makes the next try likelier. Save Misses.</summary>
    [Serializable]
    public class Luck
    {
        public int Misses;
        public bool Try(Rng r, double chance, int certainAfter = 0) { double p = chance * (1 + Misses * .5); if (certainAfter > 0 && Misses + 1 >= certainAfter || r.Chance(p)) { Misses = 0; return true; } Misses++; return false; }
    }
}
