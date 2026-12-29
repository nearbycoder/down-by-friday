using System;
static class Program
{
    static int Main(string[] a)
    {
#if WITH_SITE
        if (a.Length > 0 && a[0] == "stand") { Calib.Stand(a); return 0; }
        if (a.Length > 2 && a[0] == "without") { Bot.Without(a); return 0; }
        if (a.Length > 3 && a[0] == "watch") { Bot.WatchDay(a); return 0; }
        if (a.Length > 3 && a[0] == "overtime") { Calib.Overtime(a); return 0; }
        if (a.Length > 5 && a[0] == "fit") { Bot.Fit(a); return 0; }
        if (a.Length > 1 && a[0] == "tune") { Bot.Tune(a); return 0; }
        if (a.Length > 0 && a[0] == "merge") { Calib.Merge(a); return 0; }
        if (a.Length > 0 && a[0] == "calibrate") { Calib.Go(a); return 0; }
#endif
        return Bot.Main2(a);
    }
}
