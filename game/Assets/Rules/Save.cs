// The save: one line of text. DBF2:<checksum>:<key=value;key=value...>. Survives damage by saying no.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DBF.Rules
{
    public static class SaveText
    {
        public const int Version = 2;
        const string Head = "DBF";

        public static string Checksum(string s)
        {
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }
        public static string Pack(Dictionary<string, string> kv)
        {
            var b = new StringBuilder();
            foreach (var p in kv) { if (b.Length > 0) b.Append(';'); b.Append(p.Key).Append('=').Append(Esc(p.Value)); }
            string body = b.ToString();
            return Head + Version.ToString(CultureInfo.InvariantCulture) + ":" + Checksum(body) + ":" + body;
        }
        /// Null when the text is damaged, empty, not ours, or from a newer game than this one.
        public static Dictionary<string, string> Unpack(string text, out int version)
        {
            version = 0; if (string.IsNullOrEmpty(text)) return null;
            // pasted text picks up spaces and line breaks on the way
            var c = new StringBuilder(text.Length); foreach (char ch in text) if (!char.IsWhiteSpace(ch) && ch != '\uFEFF' && ch != '\u200B') c.Append(ch);
            string t = c.ToString(); if (!t.StartsWith(Head, StringComparison.Ordinal)) return null;
            int a = t.IndexOf(':'), z = a < 0 ? -1 : t.IndexOf(':', a + 1); if (z < 0) return null;
            if (!int.TryParse(t.Substring(Head.Length, a - Head.Length), NumberStyles.None, CultureInfo.InvariantCulture, out version) || version < 1 || version > Version) return null;
            string body = t.Substring(z + 1); if (t.Substring(a + 1, z - a - 1) != Checksum(body)) return null;
            var kv = new Dictionary<string, string>();
            foreach (var part in body.Split(';')) { int e = part.IndexOf('='); if (e <= 0) return null; kv[part.Substring(0, e)] = Uri.UnescapeDataString(part.Substring(e + 1)); }
            return kv;
        }
        static string Esc(string s)
        {
            s = s ?? ""; if (s.Length < 30000) return Uri.EscapeDataString(s);
            var b = new StringBuilder(s.Length + 64);       // EscapeDataString has a length limit on older runtimes
            for (int i = 0; i < s.Length; i += 16000) b.Append(Uri.EscapeDataString(s.Substring(i, Math.Min(16000, s.Length - i))));
            return b.ToString();
        }
    }

    public sealed partial class GameRules
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F(double v) => (double.IsNaN(v) || double.IsInfinity(v) ? 0 : v).ToString("R", Inv);
        static string L(IEnumerable<string> l) => string.Join("|", l);

        public string Serialize()
        {
            var k = new Dictionary<string, string>
            {
                ["money"] = F(S.Money), ["moneyTown"] = F(S.MoneyThisTown), ["moneyEver"] = F(S.MoneyEver), ["tonnes"] = F(S.TonnesEver),
                ["owned"] = L(S.Owned), ["off"] = L(S.Off), ["keepsakes"] = L(S.Keepsakes), ["kept"] = L(S.KeptThings), ["seen"] = L(S.StorySeen),
                ["melted"] = L(S.Melted.ConvertAll(m => ((int)m).ToString(Inv))),
                ["town"] = S.Town.ToString(Inv), ["job"] = S.Job.ToString(Inv), ["day"] = ((int)S.Today).ToString(Inv),
                ["days"] = S.DaysWorked.ToString(Inv), ["jobsDone"] = S.JobsDone.ToString(Inv), ["onTime"] = S.JobsOnTime.ToString(Inv), ["shifts"] = S.Shifts.ToString(Inv),
                ["jobDown"] = F(S.JobDown), ["jobShifts"] = S.JobShifts.ToString(Inv), ["site"] = S.SiteSave ?? "", ["seed"] = S.Seed.ToString(Inv), ["twist"] = Twist, ["lastSeen"] = S.LastSeenUtc.ToString(Inv),
                ["away"] = F(S.AwayMoney), ["awayNote"] = S.AwayNote ?? "", ["finale"] = S.FinalePieces.ToString(Inv), ["finished"] = S.Finished ? "1" : "0",
                ["overtime"] = S.OvertimeLevel.ToString(Inv), ["seconds"] = F(S.PlaySeconds), ["biggest"] = F(S.BiggestFall), ["last"] = LastJob?.Id ?? ""
            };
            var p = new List<string>(); foreach (var x in paid) p.Add(x.Key + "," + F(x.Value));
            k["paid"] = L(p);
            return SaveText.Pack(k);
        }

        public bool Deserialize(string text)
        {
            try
            {
                var k = SaveText.Unpack(text, out int version); if (k == null) return false;
                string g(string n, string d = "") => k.TryGetValue(n, out var v) ? v : d;
                double num(string n) => double.TryParse(g(n, "0"), NumberStyles.Float, Inv, out var v) ? v : 0;
                int whole(string n, int d = 0) => int.TryParse(g(n), NumberStyles.Integer, Inv, out var v) ? v : d;
                List<string> list(string n) { var l = new List<string>(); foreach (var x in g(n).Split('|')) if (x != "" && !l.Contains(x)) l.Add(x); return l; }
                var s = new GameState
                {
                    Money = num("money"), MoneyThisTown = num("moneyTown"), MoneyEver = num("moneyEver"), TonnesEver = num("tonnes"),
                    Owned = list("owned"), Off = list("off"), Keepsakes = list("keepsakes"), KeptThings = list("kept"), StorySeen = list("seen"),
                    Town = whole("town"), Job = whole("job"), Today = (Day)Math.Max(0, Math.Min(5, whole("day"))),
                    DaysWorked = whole("days"), JobsDone = whole("jobsDone"), JobsOnTime = whole("onTime"), Shifts = whole("shifts"),
                    JobDown = (float)num("jobDown"), JobShifts = whole("jobShifts", whole("day")), SiteSave = g("site"), Seed = whole("seed", 1), LastSeenUtc = long.TryParse(g("lastSeen"), NumberStyles.Integer, Inv, out var ls) ? ls : 0,
                    AwayMoney = num("away"), AwayNote = g("awayNote"), FinalePieces = whole("finale"), Finished = g("finished") == "1",
                    OvertimeLevel = whole("overtime"), PlaySeconds = num("seconds"), BiggestFall = (float)num("biggest")
                };
                foreach (var m in list("melted")) if (int.TryParse(m, NumberStyles.Integer, Inv, out var st) && st >= 0 && st < (int)Station.Count && !s.Melted.Contains((Station)st)) s.Melted.Add((Station)st);
                string tw = g("twist");
                foreach (var t in Twists) if (t.Id == tw || version < 2 && t.Text == tw) s.MondayTwist = t.Text;   // version 1 stored the sentence itself
                var pd = new Dictionary<string, double>();
                foreach (var x in list("paid")) { int c = x.IndexOf(','); if (c > 0 && double.TryParse(x.Substring(c + 1), NumberStyles.Float, Inv, out var v) && v > 0 && !double.IsInfinity(v)) pd[x.Substring(0, c)] = v; }
                Sanitise(s); S = s; paid = pd; LastJob = null; string last = g("last"); foreach (var j in jobs) if (j.Id == last) LastJob = j;
                overtime = null; overtimeFor = -1; Reprice(); BeginShift(); return true;
            }
            catch (Exception) { return false; }
        }

        /// Whatever was in the file, the game can start from it.
        void Sanitise(GameState s)
        {
            double ok(double v) => double.IsNaN(v) || double.IsInfinity(v) || v < 0 ? 0 : v;
            s.Money = ok(s.Money); s.MoneyThisTown = ok(s.MoneyThisTown); s.MoneyEver = ok(s.MoneyEver); s.TonnesEver = ok(s.TonnesEver);
            s.AwayMoney = ok(s.AwayMoney); s.PlaySeconds = ok(s.PlaySeconds); s.BiggestFall = (float)ok(s.BiggestFall); s.JobDown = (float)Math.Min(1, ok(s.JobDown));
            s.Owned ??= new List<string>(); s.Off ??= new List<string>(); s.Keepsakes ??= new List<string>(); s.KeptThings ??= new List<string>(); s.Melted ??= new List<Station>(); s.StorySeen ??= new List<string>();
            s.SiteSave ??= ""; s.MondayTwist ??= ""; s.AwayNote ??= "";
            s.Owned.RemoveAll(id => !byId.ContainsKey(id)); s.Off.RemoveAll(id => !s.Owned.Contains(id));
            s.Town = Math.Max(0, Math.Min(YardTown, s.Town)); s.Job = Math.Max(0, Math.Min(towns[s.Town].Jobs.Length, s.Job));
            if (s.Today < Day.Monday || s.Today > Day.Overtime) s.Today = Day.Monday;
            s.JobShifts = Math.Max(0, Math.Min(999, s.JobShifts)); s.Shifts = Math.Max(0, s.Shifts); s.DaysWorked = Math.Max(0, s.DaysWorked); s.JobsDone = Math.Max(0, s.JobsDone); s.JobsOnTime = Math.Max(0, s.JobsOnTime);
            s.FinalePieces = Math.Max(0, Math.Min(FinaleTotal, s.FinalePieces)); s.OvertimeLevel = Math.Max(0, s.OvertimeLevel); s.LastSeenUtc = Math.Max(0, s.LastSeenUtc);
            if (s.Seed == 0) s.Seed = 1;
        }
    }
}
