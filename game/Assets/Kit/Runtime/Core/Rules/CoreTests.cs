using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Kit {
    /// <summary>Checks for the plain parts of the kit. Run by tools/balance.sh --tests and inside Unity by Kit.CoreCheck.</summary>
    public static class CoreTests
    {
        public class Sample { public double Gold = 5; public int Level = 1; public string Name = "Ann \u00e9 \u96ea \"q\"\n2"; public List<int> Things = new(); }
        static int n; static readonly List<string> wrong = new();
        static void Is(object got, object want, string what) { n++; if (!Equals(got, want)) wrong.Add($"{what}: got {got}, wanted {want}"); } static void Yes(bool ok, string what) { n++; if (!ok) wrong.Add(what); }
        static string Plain(Sample s) => Json.Write(new Dictionary<string, object> { ["Gold"] = s.Gold, ["Level"] = s.Level, ["Name"] = s.Name, ["Things"] = s.Things });
        static Sample Back(string j) { var d = Json.Obj(j); return new Sample { Gold = d.Num("Gold"), Level = (int)d.Num("Level"), Name = d.Str("Name"), Things = d.TryGetValue("Things", out var l) ? ((List<object>)l).Select(x => (int)(long)x).ToList() : new() }; }
         /// <summary>Returns what went wrong; empty is good. Give it the encoder the game will really use.</summary>
        public static List<string> Run(string folder, out int checks, Func<Sample, string> encode = null, Func<string, Sample> decode = null)
        {
            n = 0; wrong.Clear(); encode ??= Plain; decode ??= Back; foreach (var (name, t) in new (string, Action)[] { ("text", Text), ("cost", Prices), ("rng", Dice), ("clock", Time), ("json", Jsons), ("save", () => Saves(folder, encode, decode)) }) try { t(); } catch (Exception e) { wrong.Add($"{name} threw {e.GetType().Name}: {e.Message}\n{e.StackTrace}"); } checks = n; return wrong.ToList();
        }
        static void Text()
        {
            var S = BigStyle.Suffix; foreach (var (v, w) in new[] { (0.0, "0"), (7, "7"), (999, "999"), (999.4, "999"), (1000, "1.00K"), (1234, "1.23K"), (12345, "12.3K"), (123456, "123K"), (999999, "999K"), (1e6, "1.00M"), (1.5e9, "1.50B"), (1e12, "1.00T"), (1e15, "1.00Qa"), (1e63, "1.00Vg"), (1e66, "1.00e66"), (-1500, "-1.50K"), (double.NaN, "0"), (1e308, "1.00e308"), (.4, "0"), (-.2, "0") }) Is(Big.Text(v, S), w, "suffix " + v);
            Is(Big.Text(double.PositiveInfinity, S), "1.00e308", "infinity"); Is(Big.Text(1.25, S, 2), "1.25", "decimals"); Is(Big.Text(.3, S, 1), "0.3", "0.3"); Is(Big.Text(12345, BigStyle.Scientific), "1.23e4", "sci"); Is(Big.Text(12345678, BigStyle.Engineering), "12.3e6", "eng"); Is(Big.Text(1e15, BigStyle.Letters), "1.00aa", "letters"); Is(Big.Text(1e18, BigStyle.Letters), "1.00ab", "letters 2");
            Is(Big.Whole(1234567), "1,234,567", "whole"); Is(Big.Time(59), "59s", "time"); Is(Big.Time(3600), "1h", "time h"); Is(Big.Time(3725), "1h 2m", "time hm"); Is(Big.Time(90061), "1d 1h", "time d"); Is(Big.Time(double.NaN), "ages", "time nan");
            Is(Big.Mul(1e200, 1e200), Big.Max, "mul"); Is(Big.Div(1, 0), 0.0, "div"); Is(Big.Add(1e308, 1e308), Big.Max, "add"); Is(Big.Pow(-1, .5), 0.0, "pow");
            for (int e = 3; e <= 307; e++) { double v = Math.Pow(10, e); foreach (BigStyle s in Enum.GetValues(typeof(BigStyle))) foreach (double k in new[] { v, v * 9.9999, v * 1.0001 }) { var t = Big.Text(k, s); Yes(t.Length <= 9 && !t.StartsWith("0") && !t.StartsWith("1000"), $"{k:R} {s} reads {t}"); } }
        }
        static void Prices()
        {
            foreach (double g in new[] { 1, 1.01, 1.07, 1.15, 2, .9 }) foreach (int own in new[] { 0, 1, 10, 57 }) { var c = new Cost(10, g); double sum = 0; for (int k = 1; k <= 60; k++) { sum += c.At(own + k - 1); Yes(Math.Abs(c.Total(own, k) - sum) <= sum * 1e-9, $"total {g} {own} {k}"); } }
            var r = new Rng(5); for (int i = 0; i < 4000; i++) { var c = new Cost(r.Range(1.0, 1000), 1 + r.Unit() * .5); int own = r.Int(0, 200); double m = c.At(own) * Math.Pow(10, r.Range(-1.0, 12)); int k = c.CanBuy(own, m); Yes(c.Total(own, k) <= m && c.Total(own, k + 1) > m, $"max buy {c.First} {c.Growth} {own} {m} gave {k}"); }
            // Exactly enough must be enough.
            for (int k = 1; k < 100; k++) { var c = new Cost(15, 1.15); int o = 3; double m = c.Total(3, k); Is(c.Buy(ref o, ref m, int.MaxValue), k, "exact " + k); Is(m, 0.0, "exact change"); }
            var l = new Cost(10, 1.2, 5); Is(l.CanBuy(3, 1e9), 2, "limit"); Is(l.CanBuy(5, 1e9), 0, "limit full"); Is(l.CanBuy(0, double.NaN), 0, "nan"); Is(new Cost(10, 1.5).CanBuy(5000, 1e300), 0, "past the end"); Is(new Cost(10, 1.15).Offer(0, 5, int.MaxValue).count, 1, "offer"); Is(new Cost(1, 1).CanBuy(0, 1e6), 1000000, "flat"); Is(new Cost(0, 1.1).CanBuy(0, 0), 1, "free");
        }
        static void Dice()
        {
            var a = new Rng(42); var b = new Rng(42); for (int i = 0; i < 50; i++) Is(a.Next(), b.Next(), "same seed"); b = new Rng { State = a.State, Stream = a.Stream }; Is(a.Next(), b.Next(), "restored"); double s = 0; var hit = new int[6]; for (int i = 0; i < 60000; i++) { double u = a.Unit(); Yes(u >= 0 && u < 1, "unit"); s += u; hit[a.Int(0, 6)]++; } Yes(Math.Abs(s / 60000 - .5) < .01, "mean"); Yes(hit.Min() > 9500 && hit.Max() < 10500, "even dice"); var k = new Luck(); int run = 0, most = 0; for (int i = 0; i < 5000; i++) if (k.Try(a, .05, 20)) run = 0; else most = Math.Max(most, ++run); Yes(most < 20, "luck"); Is(new Rng(1).Next(), new Rng(1).Next(), "seed 1"); Yes(new Rng(1).Next() != new Rng(2).Next(), "seeds differ");
        }
        static void Time()
        {
            var c = new RulesClock(.02, 10); int t = 0; for (int i = 0; i < 600; i++) t += c.Feed(1 / 60.0); Is(t, 500, "steps in ten seconds"); Is(c.Missed, 0.0, "nothing missed"); t = c.Feed(100); Is(t, 10, "capped"); Yes(Math.Abs(c.TakeMissed() - 99.8) < .03, "missed"); Is(c.Feed(double.NaN), 0, "nan"); Is(c.Feed(-5), 0, "backwards");
            var r = Away.Since(1000000, 3600, 1000000 + 7200000); Is(r.Seconds, 3600.0, "cap"); Yes(r.Capped, "capped"); r = Away.Since(1000000, 3600, 500000); Is(r.Seconds, 0.0, "clock back"); Yes(r.ClockWentBack, "clock back flag"); Is(Away.Since(0).Seconds, 0.0, "first time"); double sum = 0; int calls = 0; Away.Simulate(43200, d => { sum += d; calls++; }); Yes(Math.Abs(sum - 43200) < .01 && calls <= 2001, "simulate");
        }
        static void Jsons() { var j = "{\"a\":[1,2.5,-3e2,true,null],\"b\":{\"c\":\"x\\n\\u00e9\"},\"n\":9007199254740993}"; var d = Json.Obj(j); Is(((List<object>)d["a"])[2], -300.0, "json number"); Is(d["n"], 9007199254740993L, "json long"); Is(Json.Write(Json.Read(Json.Write(d))), Json.Write(d), "json round trip"); foreach (var x in new[] { "", "{", "[1,", "{\"a\"}", "nul", "\"\\u12", "1 2" }) { bool threw = false; try { Json.Read(x); } catch (FormatException) { threw = true; } Yes(threw, "json bad: " + x); } }
        static void Saves(string folder, Func<Sample, string> enc, Func<string, Sample> dec)
        {
            string dir = Path.Combine(folder, "kit-save-test"); if (Directory.Exists(dir)) Directory.Delete(dir, true); string p = Path.Combine(dir, "a.save"); SaveStore<Sample> New(int v = 1) => new(p, v, enc, dec); var s = New(); var x = s.Load(); Is(s.State, SaveState.New, "new"); x.Gold = 1.2345678901234567e200; x.Things.Add(3); Yes(s.Save(x), "save"); x.Level = 2; Yes(s.Save(x), "save again"); Yes(!File.Exists(p + ".tmp"), "no side file left");
            var y = New().Load(); Is(y.Gold, 1.2345678901234567e200, "gold"); Is(y.Name, x.Name, "name"); Is(y.Level, 2, "level"); Is(y.Things.Count, 1, "list");
            // Damage of every kind: cut short, one flipped byte, empty, nonsense, gone.
            byte[] good = File.ReadAllBytes(p), old = File.ReadAllBytes(p + ".bak"); foreach (var (what, b) in new[] { ("cut", good.Take(good.Length / 2).ToArray()), ("flipped", good.Select((c, i) => i == good.Length - 8 ? (byte)(c ^ 1) : c).ToArray()), ("nonsense", new byte[] { 1, 2, 3, 255 }), ("zeroes", new byte[500]) }) { File.WriteAllBytes(p, b); File.WriteAllBytes(p + ".bak", old); s = New(); y = s.Load(); Is(y.Level, 1, what + " falls back"); Is(s.State, SaveState.Recovered, what + " state"); Yes(File.Exists(p + ".bad"), what + " kept"); y.Level = 7; s.Save(y); Is(New().Load().Level, 7, what + " saves on"); Is(File.ReadAllBytes(p + ".bak").Length, old.Length, what + " did not touch the backup"); }
            File.WriteAllBytes(p + ".tmp", good.Take(20).ToArray()); Is(New().Load().Level, 7, "killed while writing"); File.Delete(p); Is(New().Load().Level, 1, "save gone"); File.WriteAllBytes(p, good.Take(9).ToArray()); File.WriteAllBytes(p + ".bak", good.Take(9).ToArray()); s = New(); y = s.Load(); Is(y.Gold, 5.0, "all gone starts fresh"); Is(s.State, SaveState.Recovered, "all gone state");
            // The mirror wins when it is newer, as after a closed tab.
            string mirror = null; s = New(); s.MirrorPut = t => mirror = t; s.MirrorGet = () => mirror; s.Load(); s.Save(new Sample { Level = 30 }); File.Delete(p); File.Delete(p + ".bak"); y = s.Load(); Is(y.Level, 30, "mirror");
            // Versions.
            s = New(); s.Load(); s.Save(new Sample { Gold = 10, Level = 4 }); var v3 = New(3).Migrate(1, d => d["Gold"] = d.Num("Gold") * 2).Migrate(2, d => d["Level"] = d.Num("Level") + 1); y = v3.Load(); Is(y.Gold, 20.0, "step 1"); Is(y.Level, 5, "step 2"); v3.Save(y); s = New(); y = s.Load(); Is(s.State == SaveState.TooNew || s.State == SaveState.Recovered, true, "newer save"); Yes(File.Exists(p + ".newer"), "newer kept");
            // Text.
            s = New(); var text = s.Export(new Sample { Level = 12 }); Yes(s.Import("here you go:\n> " + text.Insert(20, "\n> ").Insert(50, " ") + "\nbye", out y, out _), "import"); Is(y?.Level, 12, "import level"); foreach (var bad in new[] { "", null, "hello", text.Substring(0, text.Length / 2), text.Replace(text.Substring(60, 4), "AAAA"), "[save]%%%[/save]" }) { Yes(!s.Import(bad, out _, out var why) && why != "", "bad import " + bad); }
            s.Erase(); Yes(!New().Exists, "erase"); s = New(); s.Repair = q => { if (!(q.Gold >= 0)) q.Gold = 0; }; s.Save(new Sample { Gold = -5 }); Is(s.Load().Gold, 0.0, "repair"); Directory.Delete(dir, true);
        }
    } }
