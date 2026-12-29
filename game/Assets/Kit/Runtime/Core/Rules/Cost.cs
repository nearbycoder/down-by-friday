using System;

namespace Kit
{
    /// <summary>A price that grows by a constant factor: first * growth^owned. Totals and max buy are closed form, so buying ten thousand costs nothing.</summary>
    [Serializable]
    public struct Cost
    {
        public double First, Growth;
        /// <summary>The most that can ever be owned. 0 means no limit.</summary>
        public int Limit;
        public Cost(double first, double growth, int limit = 0) { First = first; Growth = growth; Limit = limit; }

        public double At(int owned) => Big.Safe(First * Math.Pow(Growth, owned), Big.Max);
        /// <summary>The price of the next `count`, when `owned` are already there.</summary>
        public double Total(int owned, int count)
        {
            if (count <= 0) return 0; if (count == 1) return At(owned);
            if (Math.Abs(Growth - 1) < 1e-9) return Big.Safe(First * count, Big.Max);
            return Big.Safe(At(owned) * (Math.Pow(Growth, count) - 1) / (Growth - 1), Big.Max);
        }
        /// <summary>How many can be bought with `money`. Never more than it pays for.</summary>
        public int CanBuy(int owned, double money)
        {
            int room = Limit > 0 ? Math.Max(0, Limit - owned) : int.MaxValue - owned; double a = At(owned); if (room == 0 || !(money >= a) || a >= Big.Max) return 0; if (a <= 0) return room == int.MaxValue - owned ? 1 : room;
            double n = Math.Abs(Growth - 1) < 1e-9 ? money / a : Growth < 1 && money * (1 - Growth) / a >= 1 ? room : Math.Log(money / a * (Growth - 1) + 1) / Math.Log(Growth);
            int k = (int)Math.Max(1, Math.Min(Math.Floor(n), room)); while (k > 1 && Total(owned, k) > money) k--; while (k < room && Total(owned, k + 1) <= money && Total(owned, k + 1) > Total(owned, k)) k++; return k;
        }
        /// <summary>Buys up to `want` (use int.MaxValue for max) and takes the money. Returns how many.</summary>
        public int Buy(ref int owned, ref double money, int want = 1)
        {
            int k = Math.Min(want, CanBuy(owned, money)); if (k <= 0) return 0; money = Math.Max(0, money - Total(owned, k)); owned += k; return k;
        }
        /// <summary>What to put on a x1 / x10 / x100 / Max button: the count and its price, even when it is too dear.</summary>
        public (int count, double price, bool can) Offer(int owned, double money, int want)
        {
            int room = Limit > 0 ? Math.Max(0, Limit - owned) : int.MaxValue; int k = want == int.MaxValue ? Math.Max(1, CanBuy(owned, money)) : want; k = Math.Min(k, room); double p = Total(owned, k); return (k, p, k > 0 && p <= money);
        }
        /// <summary>Seconds until the next one, at this income.</summary>
        public double Wait(int owned, double money, double perSecond) { double d = At(owned) - money; return d <= 0 ? 0 : perSecond <= 0 ? double.MaxValue : Big.Safe(d / perSecond, double.MaxValue); }
    }
}
