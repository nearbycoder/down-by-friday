using System;
using DBF.Sim;

namespace DBF.Rules
{
    public sealed partial class GameRules
    {
        /// <summary>For tests and pictures: a believable state at the start of a job ("grand", "yard") or at the last building ("finale"). Earlier jobs count as done on time, everything their towns sold is owned.</summary>
        public void JumpTo(string id)
        {
            int town = -1, job = 0; bool end = id == "finale"; if (end) { town = YardTown; job = towns[YardTown].Jobs.Length; } else for (int t = 0; t < towns.Count; t++) for (int j = 0; j < towns[t].Jobs.Length; j++) if (towns[t].Jobs[j] == id) { town = t; job = j; } if (town < 0) return;
            var s = new GameState { Seed = S.Seed, Town = town, Job = job, Money = 0 }; var keep = S.LastSeenUtc; S = s; S.LastSeenUtc = keep;
            for (int t = 0; t <= Math.Min(town, YardTown); t++) for (int j = 0; j < (t == town ? job : towns[t].Jobs.Length); j++) { var d = FindJob(towns[t].Jobs[j]); if (d == null) continue; S.JobsDone++; S.JobsOnTime++; S.KeptThings.Add(d.Id); if (d.Keepsake != "" && !S.Keepsakes.Contains(d.Keepsake)) S.Keepsakes.Add(d.Keepsake); }
            foreach (var u in defs) { if (u.Town > town || u.Town == town && job < 2 && town < YardTown) continue; if (u.Excludes != "" && S.Owned.Contains(u.Excludes)) continue; if (u.Needs != "" && !S.Owned.Contains(u.Needs)) continue; S.Owned.Add(u.Id); }
            for (int m = 0; m < Math.Min(town, 4); m++) S.Melted.Add((Station)m); S.Shifts = S.DaysWorked = S.JobsDone * 3;
        }
        JobDef FindJob(string id) { foreach (var j in jobs) if (j.Id == id) return j; return null; }
    }
}
