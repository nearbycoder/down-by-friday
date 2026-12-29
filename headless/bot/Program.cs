using System;
static class Program
{
    static int Main(string[] a)
    {
#if WITH_SITE
        if (a.Length > 0 && a[0] == "stand") { Calib.Stand(a); return 0; }
        if (a.Length > 0 && a[0] == "sweep") { Calib.Sweep(a); return 0; }
        if (a.Length > 0 && a[0] == "calibrate") { Calib.Go(a); return 0; }
#endif
        return Bot.Main2(a);
    }
}
