using System; using System.Collections.Generic; using System.Linq; using System.Text; using System.Diagnostics; using System.Threading.Tasks; using DBF.Sim; using DBF.Headless;
static class T {
  static CraneSpec Kit(Blueprint bp){ float h = Math.Max(bp.Height, 2.5f), big = Math.Clamp((float)Math.Sqrt(bp.Blocks.Count / 60.0), 1f, 5f);
    var c = new CraneSpec { TipHeight = Math.Clamp(h * .75f + 4, 7.5f, 60), BallRadius = .5f + .13f * big, BallMass = 1.1f * big * big, Winch = bp.Blocks.Count > 120, WinchSpeed = 4 + big, TipSpeed = 5 + big * .6f, TipAccel = 9 + big };
    c.ChainMax = c.TipHeight - c.BallRadius - .9f; c.ChainMin = 2.5f; return c; }
  static void Main(string[] a){ int secs = int.Parse(a[0]), idle = int.Parse(a[1]), th = int.Parse(a[2]); var ids = a.Skip(3).ToList(); if (ids.Count==0) ids = Blueprints.Ids.ToList();
    Parallel.ForEach(ids, new ParallelOptions{MaxDegreeOfParallelism=th}, id => { var sb = new StringBuilder();
      try { var bp = id.StartsWith("ot") ? Blueprints.Overtime(int.Parse(id.Substring(2)), 1) : Blueprints.Build(id, 1); var s = new Site(bp, Kit(bp), 7); 
      sb.Append($"{id,-11} n{bp.Blocks.Count,4} bonds{s.BondCount,5} patched {s.Patched} mass {s.TotalMass,5:0}t"); int broke=0; string first="";
      float mr=0; int mb=-1; for (int e=0;e<s.BondCount;e++) if (s.Bonds[e].R>mr){mr=s.Bonds[e].R;mb=e;} sb.Append($" maxR {mr:0.00}");
      for (int t=0;t<idle*60;t++){ s.Step(new CraneInput()); foreach (var e in s.Events) if (e.Kind==Ev.Release||e.Kind==Ev.Break||e.Kind==Ev.PropBroken||e.Kind==Ev.KeepLost||e.Kind==Ev.PropFound){ broke++; if (broke<5) first+=$" [{t} {e.Kind} {e.X:0.0},{e.Y:0.0} m{e.Mag:0.0}]"; } s.ClearEvents(); }
      if (broke>0) sb.Append($"  MOVES {broke} down {s.Down:0.00}{first}");
      var sw=Stopwatch.StartNew(); s = new Site(bp, Kit(bp), 7); var bot=new Bot(s); float big=0; int downAt=-1; double worst=0; string prog=""; int st=0; bool keep=true;
      for (int t=0;t<secs*60;t++){ double t0=sw.Elapsed.TotalMilliseconds; s.Step(bot.Next()); worst=Math.Max(worst,sw.Elapsed.TotalMilliseconds-t0); st++; foreach (var e in s.Events) if (e.Kind==Ev.Release) big=Math.Max(big,e.Mag); s.ClearEvents(); if (t%600==599) prog+=$" {s.Down*100:0}"; if (s.IsDown&&downAt<0) downAt=t; if (downAt>=0&&t>downAt+300) break; }
      if (secs>0) sb.Append($" | down {(downAt<0?"never":(downAt/60)+"s")} [{prog}] biggest {big:0.0}t keep {s.KeepIntact} avg {sw.Elapsed.TotalMilliseconds/st:0.0}ms max {worst:0}");
      } catch (Exception e){ sb.Append(id+" EXC "+e); } lock(ids) Console.WriteLine(sb); }); } }
