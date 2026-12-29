// The colour script: what the light does through a day in each town, written by hand, and everything that has to know about it.
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>Daylight.Set(hour, town, weather) every frame or whenever the clock moves. Owns the sun, the sky, ambient light, fog colours, wetness and exposure. Towns 0..4, 5 = the yard, 6 = the last evening.</summary>
    public sealed class Daylight : MonoBehaviour
    {
        public struct Look { public Color Sun, Zen, Hor, Glow, Gnd, CloudL, CloudD, Mist; public float Fog, Stars, Cum, Cir, Ev; }
        public static Look Now; public static Light Sun { get; private set; }
        /// <summary>Towards the sun (or the moon).</summary>
        public static Vector3 ToSun { get; private set; } = new Vector3(-.6f, .6f, -.5f);
        /// <summary>0 broad day .. 1 the lamps are on.</summary>
        public static float Night { get; private set; }
        public static float Hour { get; private set; } = 9; public static int Town { get; private set; } public static byte Weather { get; private set; }
        /// <summary>Damp ground, standing water, falling rain, frost: 0..1 each.</summary>
        public static Vector4 Wet { get; private set; }
        static Material sky;  static Cubemap cube; static float cubeKey = -99;

        // hour | sun | zenith | horizon | glow | ground | cloud lit | cloud shade | mist rgb, amount | fog per 100 m, stars, cumulus, streaks, exposure
        static readonly float[][] script =
        {
            new float[] { // 0 Nether Wallop Lane: honey and green
                6.5f, 3.1f,1.62f,.72f, .16f,.27f,.48f, .98f,.69f,.50f, 1.35f,.62f,.20f, .12f,.10f,.06f, 1.55f,1.00f,.66f, .42f,.34f,.40f, 0.95f,.75f,.53f,.26f, .80f,0,.55f,.5f,.10f,
                9f,   3.6f,2.65f,1.55f, .14f,.34f,.70f, .74f,.76f,.70f, .85f,.58f,.26f, .17f,.17f,.09f, 1.60f,1.36f,1.05f, .46f,.50f,.56f, .84f,.84f,.72f,.17f, .50f,0,.75f,.45f,.0f,
                13f,  3.9f,3.35f,2.45f, .13f,.36f,.76f, .66f,.76f,.76f, .40f,.36f,.24f, .20f,.21f,.11f, 1.55f,1.48f,1.34f, .50f,.58f,.68f, .8f,.84f,.72f,.15f, .42f,0,.80f,.3f,-.05f,
                16.5f,3.9f,2.45f,1.15f, .15f,.31f,.60f, .92f,.72f,.46f, 1.05f,.60f,.24f, .18f,.15f,.08f, 1.65f,1.22f,.80f, .46f,.43f,.50f, 0.95f,.77f,.54f,.20f, .52f,0,.75f,.45f,.02f,
                18.4f,3.7f,1.45f,.46f, .15f,.20f,.40f, 1.10f,.52f,.26f, 1.75f,.66f,.18f, .12f,.08f,.05f, 1.75f,.80f,.42f, .36f,.24f,.32f, 1.1f,.52f,.26f,.30f, .75f,0,.70f,.6f,.12f,
                20f,  .55f,.34f,.42f, .050f,.080f,.21f, .42f,.24f,.26f, .75f,.28f,.16f, .030f,.030f,.034f, .60f,.32f,.34f, .085f,.075f,.14f, .30f,.18f,.22f,.3f, .8f,.35f,.6f,.5f,.35f,
                21.5f,.30f,.42f,.68f, .016f,.032f,.085f, .070f,.090f,.16f, .10f,.10f,.14f, .014f,.018f,.022f, .11f,.14f,.21f, .018f,.024f,.045f, .06f,.08f,.13f,.3f, .8f,1,.5f,.4f,.6f },
            new float[] { // 1 Tanner's Row: slate blue, wet brick, warm windows
                6.5f, 1.9f,1.25f,.90f, .13f,.20f,.34f, .58f,.52f,.54f, .85f,.50f,.34f, .075f,.075f,.085f, 1.05f,.86f,.80f, .26f,.28f,.36f, .55f,.55f,.62f,.45f, 1.1f,0,.85f,.7f,.22f,
                9f,   2.8f,2.25f,1.75f, .15f,.26f,.44f, .56f,.63f,.72f, .55f,.44f,.36f, .10f,.10f,.11f, 1.20f,1.12f,1.06f, .30f,.35f,.44f, .55f,.62f,.72f,.35f, .85f,0,.9f,.6f,.12f,
                13f,  3.2f,2.80f,2.35f, .14f,.28f,.50f, .56f,.67f,.80f, .36f,.36f,.36f, .12f,.12f,.125f, 1.30f,1.27f,1.25f, .32f,.38f,.48f, .56f,.66f,.78f,.3f, .7f,0,.92f,.5f,.05f,
                16.5f,3.4f,2.10f,1.15f, .14f,.24f,.44f, .70f,.60f,.58f, 1.05f,.60f,.34f, .10f,.09f,.09f, 1.45f,1.05f,.80f, .29f,.30f,.40f, .66f,.58f,.60f,.35f, .85f,0,.88f,.6f,.12f,
                18.4f,3.3f,1.30f,.55f, .11f,.16f,.33f, .82f,.42f,.32f, 1.65f,.62f,.26f, .07f,.055f,.06f, 1.60f,.70f,.44f, .24f,.19f,.29f, .80f,.42f,.36f,.35f, 1.0f,0,.85f,.7f,.22f,
                20f,  .40f,.38f,.58f, .040f,.068f,.17f, .26f,.21f,.29f, .55f,.24f,.19f, .022f,.025f,.034f, .42f,.28f,.34f, .055f,.06f,.115f, .22f,.20f,.28f,.35f, 1.1f,.3f,.8f,.5f,.45f,
                21.5f,.28f,.40f,.66f, .014f,.030f,.078f, .055f,.080f,.145f, .10f,.10f,.13f, .012f,.016f,.022f, .10f,.13f,.20f, .016f,.022f,.042f, .05f,.07f,.12f,.4f, 1.1f,.8f,.7f,.4f,.65f },
            new float[] { // 2 Saltby-on-Sea: cream, turquoise, coral
                6.5f, 2.7f,1.65f,1.05f, .22f,.40f,.50f, 1.02f,.78f,.66f, 1.15f,.62f,.42f, .13f,.13f,.12f, 1.55f,1.12f,.94f, .50f,.50f,.56f, .95f,.84f,.76f,.45f, 1.0f,0,.55f,.7f,.05f,
                9f,   3.4f,2.75f,2.05f, .18f,.46f,.66f, .80f,.88f,.86f, .60f,.52f,.40f, .19f,.20f,.18f, 1.60f,1.50f,1.38f, .52f,.62f,.70f, .84f,.92f,.90f,.40f, .7f,0,.65f,.55f,-.05f,
                13f,  3.8f,3.35f,2.75f, .11f,.42f,.72f, .64f,.86f,.90f, .32f,.36f,.34f, .22f,.23f,.21f, 1.60f,1.58f,1.52f, .54f,.66f,.76f, .70f,.88f,.92f,.30f, .5f,0,.70f,.4f,-.10f,
                16.5f,3.7f,2.65f,1.65f, .15f,.40f,.62f, .92f,.86f,.74f, .95f,.64f,.42f, .19f,.18f,.15f, 1.70f,1.38f,1.10f, .52f,.55f,.64f, .95f,.86f,.76f,.35f, .65f,0,.62f,.6f,-.02f,
                18.4f,3.6f,1.55f,.76f, .20f,.28f,.42f, 1.16f,.62f,.46f, 1.75f,.70f,.36f, .14f,.10f,.09f, 1.85f,.90f,.62f, .44f,.32f,.40f, 1.1f,.66f,.54f,.40f, .85f,0,.55f,.8f,.08f,
                20f,  .50f,.42f,.55f, .055f,.12f,.24f, .52f,.32f,.38f, .85f,.34f,.28f, .035f,.040f,.048f, .72f,.42f,.44f, .10f,.10f,.17f, .40f,.28f,.34f,.4f, .9f,.3f,.5f,.7f,.32f,
                21.5f,.30f,.46f,.70f, .015f,.045f,.10f, .075f,.12f,.18f, .11f,.12f,.15f, .015f,.021f,.026f, .12f,.17f,.23f, .02f,.03f,.05f, .07f,.11f,.16f,.4f, .9f,1,.45f,.5f,.55f },
            new float[] { // 3 Cold Ash Works: rust haze, black steel
                6.5f, 2.6f,1.20f,.52f, .19f,.25f,.37f, .84f,.56f,.42f, 1.35f,.52f,.20f, .08f,.075f,.075f, 1.25f,.82f,.60f, .30f,.29f,.34f, .74f,.56f,.48f,.50f, 1.4f,0,.6f,.8f,.15f,
                9f,   3.2f,1.90f,.98f, .19f,.30f,.45f, .70f,.66f,.62f, .95f,.52f,.26f, .10f,.10f,.10f, 1.30f,1.08f,.90f, .33f,.36f,.42f, .66f,.64f,.63f,.45f, 1.15f,0,.65f,.7f,.05f,
                13f,  3.5f,2.55f,1.60f, .17f,.32f,.50f, .64f,.68f,.70f, .60f,.44f,.30f, .12f,.12f,.12f, 1.34f,1.22f,1.10f, .35f,.40f,.48f, .60f,.65f,.68f,.40f, 1.0f,0,.7f,.6f,.0f,
                16.5f,3.5f,1.75f,.72f, .18f,.26f,.40f, .88f,.60f,.42f, 1.35f,.56f,.20f, .10f,.085f,.08f, 1.45f,.94f,.64f, .31f,.30f,.37f, .78f,.58f,.46f,.5f, 1.3f,0,.65f,.8f,.05f,
                18.4f,3.4f,1.05f,.28f, .14f,.15f,.29f, .98f,.42f,.22f, 1.95f,.56f,.14f, .07f,.05f,.048f, 1.55f,.60f,.32f, .24f,.18f,.26f, .86f,.40f,.26f,.55f, 1.6f,0,.6f,.9f,.15f,
                20f,  .42f,.34f,.42f, .055f,.055f,.11f, .42f,.18f,.095f, .75f,.24f,.08f, .024f,.020f,.022f, .46f,.22f,.16f, .06f,.045f,.07f, .42f,.18f,.095f,.6f, 1.9f,.2f,.5f,.7f,.42f,
                21.5f,.26f,.34f,.52f, .022f,.026f,.050f, .15f,.080f,.052f, .22f,.095f,.045f, .014f,.014f,.017f, .17f,.11f,.09f, .025f,.022f,.032f, .15f,.080f,.052f,.6f, 1.9f,.55f,.5f,.5f,.6f },
            new float[] { // 4 The City: storm violet, sodium, neon
                6.5f, 1.8f,1.10f,.98f, .15f,.16f,.33f, .58f,.44f,.54f, .85f,.42f,.42f, .075f,.070f,.095f, .98f,.72f,.80f, .20f,.18f,.29f, .56f,.44f,.56f,.45f, 1.2f,0,.95f,.7f,.22f,
                9f,   2.7f,2.00f,1.70f, .15f,.21f,.40f, .56f,.54f,.68f, .60f,.42f,.42f, .095f,.092f,.115f, 1.12f,.98f,1.02f, .22f,.23f,.35f, .54f,.52f,.68f,.4f, 1.0f,0,1,.6f,.12f,
                13f,  3.1f,2.55f,2.15f, .13f,.21f,.42f, .54f,.58f,.76f, .40f,.36f,.42f, .11f,.11f,.13f, 1.22f,1.14f,1.18f, .22f,.25f,.38f, .52f,.56f,.75f,.35f, .85f,0,1,.5f,.08f,
                16.5f,3.4f,1.95f,1.20f, .14f,.17f,.36f, .76f,.52f,.58f, 1.25f,.58f,.38f, .095f,.080f,.10f, 1.45f,.94f,.80f, .21f,.18f,.31f, .72f,.50f,.58f,.4f, 1.0f,0,1,.6f,.10f,
                18.4f,3.3f,1.05f,.62f, .13f,.10f,.27f, .88f,.34f,.40f, 1.85f,.50f,.32f, .07f,.045f,.07f, 1.60f,.56f,.50f, .17f,.10f,.21f, .84f,.34f,.42f,.4f, 1.2f,0,.95f,.8f,.18f,
                20f,  .42f,.36f,.70f, .050f,.046f,.15f, .30f,.16f,.30f, .60f,.20f,.24f, .028f,.024f,.040f, .44f,.22f,.36f, .055f,.040f,.10f, .28f,.16f,.30f,.45f, 1.2f,.15f,.95f,.6f,.40f,
                21.5f,.32f,.36f,.72f, .022f,.026f,.080f, .13f,.085f,.17f, .20f,.10f,.15f, .018f,.017f,.030f, .19f,.13f,.23f, .025f,.022f,.055f, .13f,.085f,.17f,.45f, 1.2f,.4f,.9f,.5f,.55f },
            new float[] { // 5 The yard: dusk teal, one warm lamp
                17f,  2.6f,1.30f,.62f, .10f,.20f,.32f, .62f,.48f,.42f, 1.15f,.52f,.26f, .07f,.07f,.07f, 1.35f,.80f,.56f, .22f,.24f,.32f, .55f,.46f,.44f,.35f, 1.0f,0,.6f,.7f,.25f,
                19.5f,.62f,.62f,.78f, .045f,.125f,.20f, .36f,.32f,.32f, .80f,.36f,.20f, .032f,.042f,.050f, .62f,.40f,.36f, .070f,.095f,.15f, .26f,.28f,.31f,.35f, 1.1f,.35f,.5f,.6f,.42f,
                21.5f,.34f,.50f,.72f, .018f,.058f,.105f, .10f,.14f,.18f, .16f,.13f,.13f, .018f,.026f,.033f, .15f,.18f,.22f, .022f,.036f,.060f, .09f,.13f,.17f,.35f, 1.1f,1,.45f,.4f,.6f },
            new float[] { // 6 The last building: the clearest evening of the year
                15f,  3.9f,2.75f,1.60f, .11f,.32f,.70f, .74f,.76f,.70f, .85f,.58f,.34f, .19f,.19f,.12f, 1.60f,1.34f,1.02f, .48f,.52f,.62f, .84f,.80f,.66f,.12f, .28f,0,.42f,.5f,-.02f,
                18f,  3.9f,1.85f,.75f, .13f,.25f,.52f, 1.02f,.66f,.40f, 1.75f,.80f,.28f, .16f,.12f,.08f, 1.80f,1.02f,.60f, .42f,.34f,.44f, 1.05f,.68f,.42f,.12f, .35f,0,.42f,.7f,.06f,
                19.6f,.85f,.46f,.44f, .055f,.115f,.29f, .62f,.36f,.32f, 1.25f,.46f,.22f, .045f,.045f,.050f, .95f,.48f,.42f, .13f,.11f,.20f, .55f,.34f,.30f,.12f, .35f,.45f,.4f,.7f,.32f,
                21.5f,.36f,.50f,.80f, .014f,.040f,.12f, .11f,.13f,.20f, .20f,.16f,.17f, .017f,.024f,.030f, .16f,.19f,.27f, .022f,.032f,.062f, .10f,.12f,.18f,.12f, .35f,1,.3f,.4f,.58f },
        };
        const int N = 31;
        static Color C(float[] a, int i, float[] _ = null) => new Color(a[i], a[i + 1], a[i + 2], 1);
        static Look Row(float[] a, int i) => new Look { Sun = C(a, i + 1), Zen = C(a, i + 4), Hor = C(a, i + 7), Glow = C(a, i + 10), Gnd = C(a, i + 13), CloudL = C(a, i + 16), CloudD = C(a, i + 19), Mist = new Color(a[i + 22], a[i + 23], a[i + 24], a[i + 25]), Fog = a[i + 26], Stars = a[i + 27], Cum = a[i + 28], Cir = a[i + 29], Ev = a[i + 30] };
        static Look Mix(in Look a, in Look b, float t) { t = t * t * (3 - 2 * t); return new Look { Sun = Color.LerpUnclamped(a.Sun, b.Sun, t), Zen = Color.LerpUnclamped(a.Zen, b.Zen, t), Hor = Color.LerpUnclamped(a.Hor, b.Hor, t), Glow = Color.LerpUnclamped(a.Glow, b.Glow, t), Gnd = Color.LerpUnclamped(a.Gnd, b.Gnd, t), CloudL = Color.LerpUnclamped(a.CloudL, b.CloudL, t), CloudD = Color.LerpUnclamped(a.CloudD, b.CloudD, t), Mist = Color.LerpUnclamped(a.Mist, b.Mist, t), Fog = Mathf.Lerp(a.Fog, b.Fog, t), Stars = Mathf.Lerp(a.Stars, b.Stars, t), Cum = Mathf.Lerp(a.Cum, b.Cum, t), Cir = Mathf.Lerp(a.Cir, b.Cir, t), Ev = Mathf.Lerp(a.Ev, b.Ev, t) }; }
        public static Look At(float hour, int town)
        {
            var a = script[Mathf.Clamp(town, 0, script.Length - 1)]; int n = a.Length / N; if (hour <= a[0]) return Row(a, 0); for (int i = 0; i + 1 < n; i++) if (hour <= a[(i + 1) * N]) return Mix(Row(a, i * N), Row(a, (i + 1) * N), Mathf.InverseLerp(a[i * N], a[(i + 1) * N], hour)); return Row(a, (n - 1) * N);
        }
        static Color Grey(Color c, float t, float mul = 1) { float g = c.r * .3f + c.g * .55f + c.b * .15f; return new Color(Mathf.Lerp(c.r, g, t) * mul, Mathf.Lerp(c.g, g, t) * mul, Mathf.Lerp(c.b, g * 1.06f, t) * mul, c.a); }

        /// <summary>Lightning, 0..1. Place drives it.</summary>
        public static float Flash;
        public void Set(float hour, int town, byte weather) => Apply(hour, town, weather);
        public void SetYard(float hour) => Apply(Mathf.Clamp(hour, 17, 21.5f), 5, 2);
        /// <summary>The last building goes up through one long clear evening: 0 mid afternoon, 1 the lamps are lit.</summary>
        public void SetFinale(float done01) => Apply(Mathf.Lerp(15.4f, 19.5f, Mathf.Clamp01(done01)), 6, 0);
        /// <summary>The whole light, for this hour, town and weather (JobDef.Weather). flash: 0..1 lightning.</summary>
        public static void Apply(float hour, int town, byte weather, float flash = 0)
        {
            flash = Mathf.Max(flash, Flash); if (!Air.Main && Camera.main) Air.Use(Camera.main); Hour = hour; Town = town; Weather = weather; Make(); var k = At(hour, town); float fogK = 1, fall = 16; var wet = Vector4.zero;
            switch (weather)
            {
                case 1: fogK = 1.8f; k.Glow *= 1.15f; k.Sun *= .92f; k.Cir = Mathf.Min(1, k.Cir + .2f); break;
                case 2: wet = new Vector4(.62f, .72f, 0, 0); break;
                case 3: wet = new Vector4(1, .95f, 1, 0); k.Sun = Grey(k.Sun, .55f, .34f); k.Hor = Grey(k.Hor, .5f, .78f); k.Zen = Grey(k.Zen, .55f, .95f); k.Glow = Grey(k.Glow, .4f, .4f); k.CloudL = Grey(k.CloudL, .6f, .62f); k.CloudD = Grey(k.CloudD, .4f, .85f); k.Mist = Grey(k.Mist, .6f, .8f); k.Cum = 1; k.Cir = 1; fogK = 1.7f; k.Ev += .22f; break;
                case 4: fogK = 2.6f; fall = 7; k.Mist.a = .55f; k.Sun *= .86f; wet = new Vector4(.35f, .3f, 0, 0); break;
                case 5: fogK = 1.35f; fall = 10; wet = new Vector4(.1f, .12f, 0, .85f); break;
                case 6: wet = new Vector4(.55f, .55f, 0, 0); k.Cum = 1; k.CloudD = Grey(k.CloudD, .1f, .72f); k.Sun *= 1.08f; k.Zen *= .85f; break;
                default: if (town == 1) wet = new Vector4(.3f, .45f, 0, 0); break;
            }
            if (town == 4 && weather != 3) { fogK *= 2.1f; fall = 75; } else if (town == 3) fall = Mathf.Max(fall, 30); // towers stand in front of paler towers, all the way up
            if (flash > 0) { var f = new Color(.75f, .8f, 1.1f) * flash; k.CloudL += f; k.CloudD += f * .5f; k.Hor += f * .35f; k.Zen += f * .5f; }
            // the script writes the sun in full colour; on walls it is whiter than in the sky, and shade takes its light from above, not from the glowing horizon
            if (hour < 19.3f) k.Sun = Grey(k.Sun, .28f); var cool = Grey(k.Zen, .35f); var ambU = cool * 1.02f + k.Hor * .20f; var ambS = cool * .72f + k.Hor * .30f; G("_DbfAmbU", ambU); G("_DbfAmbS", ambS);
            Wet = wet; Now = k; Night = Mathf.Max(Smooth(17.6f, 19.6f, hour), Smooth(7.4f, 6.2f, hour)); if (weather == 3 || weather == 6) Night = Mathf.Max(Night, .35f);
            // across from the upper left to the right, always a little in front of the houses, so that it rakes into the open rooms
            float set = 19.35f, t = Mathf.Clamp01((hour - 5.6f) / (set - 5.6f)), a = t * Mathf.PI, top = town == 3 ? 27 : town == 4 ? 36 : 44; float el = Mathf.Lerp(9.5f, top, Mathf.Pow(Mathf.Sin(a), .8f)); float side = -Mathf.Cos(a); if (Mathf.Abs(side) < .34f) side = side < 0 || t < .5f ? -.34f - (.34f + side) * .0f : side; side = Mathf.Lerp(-.34f, side, Mathf.Abs(side)); if (t > .5f) side = Mathf.Lerp(-.34f, 1f, Mathf.Clamp01((t - .5f) * 2.6f)); else side = Mathf.Lerp(-1f, -.34f, Mathf.Clamp01(t * 2));
            var to = new Vector3(side * .92f, 0, -.5f).normalized * Mathf.Cos(el * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(el * Mathf.Deg2Rad); float dim = 1; bool moon = hour > set || hour < 5.2f; if (moon) to = new Vector3(-.55f, .62f, -.56f).normalized; dim = Mathf.Clamp01(Mathf.Abs(hour - set) / .3f); if (town >= 5) { to = town == 5 ? new Vector3(-.66f, .40f, -.62f).normalized : new Vector3(-.80f, Mathf.Lerp(.42f, .17f, Smooth(15, 18.6f, hour)), -.5f).normalized; dim = 1; }
            ToSun = to; var s = k.Sun * dim; float mx = Mathf.Max(s.maxColorComponent, .001f); if (Sun) { Sun.transform.rotation = Quaternion.LookRotation(-to); Sun.color = new Color(s.r / mx, s.g / mx, s.b / mx).gamma; Sun.intensity = mx; Sun.shadowStrength = weather == 3 ? .75f : 1; }
            var seen = new Vector3(to.x * .80f, moon ? .30f : to.y * .55f, .62f).normalized; float day = 1 - Smooth(18.6f, 19.6f, hour);
            Shader.SetGlobalVector("_DbfSun", V(to, day)); Shader.SetGlobalVector("_DbfSkySun", V(seen, 1)); G("_DbfZen", k.Zen); G("_DbfHor", k.Hor); G("_DbfGlow", k.Glow); G("_DbfGnd", k.Gnd); G("_DbfCloudL", k.CloudL); G("_DbfCloudD", k.CloudD); G("_DbfMist", k.Mist);
            Shader.SetGlobalVector("_DbfSkyP", new Vector4(k.Stars, k.Cum, k.Cir, .0011f + (weather == 6 ? .0014f : 0))); Shader.SetGlobalVector("_DbfFog", new Vector4(k.Fog * .01f * fogK * .45f, fall, -1, .95f)); Shader.SetGlobalVector("_DbfWet", wet); Shader.SetGlobalVector("_DbfCloud", new Vector4(weather == 3 ? 0 : .42f * day * Mathf.Clamp01(k.Cum * 1.2f - .2f), .0055f, .0024f, 0));
            // the kit's names, for the shared world shader. Its own fog stays off: the air pass lays fog over the finished picture
            Shader.SetGlobalVector("_KitSunDir", to); G("_KitSunCol", s); G("_KitZenith", k.Zen); G("_KitHorizon", ambS * 1.5f); G("_KitGlow", k.Glow); G("_KitGround", k.Gnd); G("_KitCloudCol", k.CloudL); G("_KitCloudDark", k.CloudD); Shader.SetGlobalVector("_KitSkyP", new Vector4(k.Stars, k.Cum, 1, 1)); Shader.SetGlobalVector("_KitFog", new Vector4(0, 20, 0, 0)); Shader.SetGlobalVector("_KitWet", new Vector4(Mathf.Max(wet.x, wet.z) * .8f, 0, 0, 0)); Shader.SetGlobalFloat("_Wet", Mathf.Max(wet.x * .7f, wet.z));
            Shader.SetGlobalVector("_DbfVol", new Vector4(Air.Steps, .20f, .62f, Mathf.Clamp(k.Fog * fogK * .0045f, .002f, .016f)));
            RenderSettings.skybox = sky; RenderSettings.sun = Sun; RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = ambU.gamma; RenderSettings.ambientEquatorColor = ambS.gamma; RenderSettings.ambientGroundColor = k.Gnd.gamma; Cube(hour + town * 31 + weather * 97 + Mathf.Round(flash * 2) * 5);
            Post.Look(town, weather, k.Ev, Night);
        }
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static Vector4 V(Vector3 v, float w) => new Vector4(v.x, v.y, v.z, w); static void G(string n, Color c) => Shader.SetGlobalVector(n, c);
        static void Make()
        {
            Air.Bind(); if (!sky) { sky = new Material(Resources.Load<Shader>("DbfSky")) { name = "Sky", hideFlags = HideFlags.DontSave }; sky.SetTexture("_A", Resources.Load<Texture2D>("DbfCloudA")); sky.SetTexture("_B", Resources.Load<Texture2D>("DbfCloudB")); }
            if (!Sun) { foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { if (l.name == "Daylight") Sun = l; else l.enabled = false; } if (!Sun) Sun = new GameObject("Daylight").AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowBias = .5f; Sun.shadowNormalBias = .5f; Sun.renderMode = LightRenderMode.ForcePixel; if (Application.isPlaying) DontDestroyOnLoad(Sun.gameObject); }
        }
        // a small picture of the sky for shiny things that use the ordinary reflection probe
        static readonly Color[] face = new Color[16 * 16];
        static void Cube(float key)
        {
            if (cube && Mathf.Abs(key - cubeKey) < .25f) return; cubeKey = key; if (!cube) { cube = new Cubemap(16, TextureFormat.RGBAHalf, true) { name = "Sky light", hideFlags = HideFlags.DontSave }; }
            var sun = (Vector3)Shader.GetGlobalVector("_DbfSkySun"); for (int f = 0; f < 6; f++) { for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float u = (x + .5f) / 8 - 1, v = 1 - (y + .5f) / 8; var d = (f == 0 ? new Vector3(1, v, -u) : f == 1 ? new Vector3(-1, v, u) : f == 2 ? new Vector3(u, 1, -v) : f == 3 ? new Vector3(u, -1, v) : f == 4 ? new Vector3(u, v, 1) : new Vector3(-u, v, -1)).normalized; float h = Mathf.Clamp01(d.y); var c = Color.LerpUnclamped(Now.Hor, Now.Zen, Mathf.Pow(h, .55f)) + Now.Glow * (Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, sun)), 3) * .5f); if (d.y < 0) c = Color.LerpUnclamped(c, Now.Gnd * 1.6f, Mathf.Clamp01(-d.y * 4)); c.a = 1; face[y * 16 + x] = c; } cube.SetPixels(face, (CubemapFace)f); }
            cube.Apply(true); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube; RenderSettings.reflectionIntensity = 1;
        }
    }
}
