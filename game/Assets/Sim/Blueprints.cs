// Twenty-five buildings, each drawn as an architect's section, and an endless generator for overtime.
//
// Skin on a block depends on what it is made of:
//   Brick   0 red, 1 yellow stock, 2 white painted     Timber  0 raw, 1 painted, 2 varnished
//   Tile    0 clay, 1 slate, 2 roofing felt            Steel   0 painted, 1 rusty, 2 bare
//   Concrete 0 clean, 1 stained and wet                Glass   0 clear, 1 coloured
//   Plaster and rooms: the wallpaper list in Skins     Stone: 0 sandstone, 1 coal. Everything else 0
// Attics, domes and flues have back walls made of several thin rooms stacked up; those share one lamp (same LampX, LampY): make one light, not ten.
// Lit on Glass, Steel or Timber means it glows: a window with a lamp behind it, a bulb, a letter of a sign.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        public static readonly string[] Ids =
        {
            "shed", "greenhouse", "privy", "garage",
            "endhouse", "cornershop", "twodown", "chapel", "row",
            "kiosk", "arcade", "boarding", "lido", "grand",
            "gatehouse", "chimney", "bunker", "turbine", "cooling",
            "carpark", "bank", "office", "signhotel", "meridian",
            "yard",
        };

        /// The one thing in each building that always turns up again. The same list as the job book.
        public static string Keepsake(string id)
        {
            switch (id)
            {
                case "shed": return "gnome";
                case "greenhouse": return "trophy";
                case "privy": return "teapot";
                case "garage": return "rocking_horse";
                case "endhouse": return "piano";
                case "cornershop": return "gramophone";
                case "twodown": return "sewing_machine";
                case "chapel": return "bell_brass";
                case "row": return "grandfather_clock";
                case "kiosk": return "birdcage";
                case "arcade": return "jukebox";
                case "boarding": return "ships_wheel";
                case "lido": return "diving_helmet";
                case "grand": return "chandelier";
                case "gatehouse": return "time_clock";
                case "chimney": return "telescope";
                case "bunker": return "safe";
                case "turbine": return "portrait";
                case "cooling": return "carousel_horse";
                case "carpark": return "neon_sign";
                case "bank": return "safe";
                case "office": return "trophy";
                case "signhotel": return "neon_sign";
                case "meridian": return "grandfather_clock";
                case "yard": return "weathervane";
                default: return "";
            }
        }

        public static Blueprint Build(string id, int seed) { var p = Draw(id, seed).P; Tune(p, id); return p; }

        /// How hard each job is. swing: kJ of one good swing with the crane you arrive with. hits: good swings for the piece that carries most.
        static void Tune(Blueprint p, string id)
        {
            void T(float swing, float hits, float safety = 2.2f, float spread = .5f, float low = 0, float bite = .14f) { p.Bite = bite; p.Swing = swing; p.Hits = hits; p.SafetyFactor = safety; p.Spread = spread; p.LowSwing = low; }
            switch (id)
            {
                case "shed": T(42, 2.2f, low: 1.1f); break;
                case "greenhouse": T(20, 3f, low: 1.1f); break;
                case "privy": T(18, 3f, low: 1.0f); break;
                case "garage": T(13, 4f, low: 1.1f); break;
                case "endhouse": T(80, 3.6f); break;
                case "cornershop": T(130, 2.4f); break;
                case "twodown": T(110, 5.0f); break;
                case "chapel": T(170, 4.6f); break;
                case "row": T(280, 7.6f, bite: .085f); break;
                case "kiosk": T(490, 6.7f, bite: .05f); break;
                case "arcade": T(400, 3.4f); break;
                case "boarding": T(840, 8f, bite: .018f); break;
                case "lido": T(780, 4.5f, bite: .025f); break;
                case "grand": T(600, 9f, bite: .036f); break;
                case "gatehouse": T(990, 6.4f, bite: .06f); break;
                case "chimney": T(1380, 4.4f); break;
                case "bunker": T(1290, 4.8f); break;
                case "turbine": T(1980, 11.5f, bite: .09f); break;
                case "cooling": T(2320, 7.4f, bite: .06f); break;
                case "carpark": T(1870, 3f); break;
                case "bank": T(1870, 6f); break;
                case "office": T(2380, 5.6f); break;
                case "signhotel": T(7820, 13f, bite: .03f); break;
                case "meridian": T(8890, 5f, 2.5f, bite: .05f); break;
                case "yard": T(840, 6.6f); break;
            }
        }
        /// The builder with its notes (what did not fit), for the drawing tool.
        internal static Bld Draw(string id, int seed)
        {
            var b = new Bld(id, seed);
            switch (id)
            {
                case "shed": Shed(b); break;
                case "greenhouse": Greenhouse(b); break;
                case "privy": Privy(b); break;
                case "garage": Garage(b); break;
                case "endhouse": EndHouse(b); break;
                case "cornershop": CornerShop(b); break;
                case "twodown": TwoDown(b); break;
                case "chapel": Chapel(b); break;
                case "row": TheRow(b); break;
                case "kiosk": Kiosk(b); break;
                case "arcade": Arcade(b); break;
                case "boarding": Boarding(b); break;
                case "lido": Lido(b); break;
                case "grand": Grand(b); break;
                case "gatehouse": Gatehouse(b); break;
                case "chimney": TallChimney(b); break;
                case "bunker": Bunker(b); break;
                case "turbine": Turbine(b); break;
                case "cooling": Cooling(b); break;
                case "carpark": CarPark(b); break;
                case "bank": Bank(b); break;
                case "office": Office(b); break;
                case "signhotel": SignHotel(b); break;
                case "meridian": Meridian(b); break;
                case "yard": Yard(b); break;
                default: Shed(b); break;
            }
            return b;
        }

        const Mat Bk = Mat.Brick, Pl = Mat.Plaster, Ti = Mat.Timber, Co = Mat.Concrete, St = Mat.Steel, Gl = Mat.Glass, Tl = Mat.Tile, Sn = Mat.Stone, Fe = Mat.Iron, Ma = Mat.Marble;
        const BlockFlags Lit = BlockFlags.Lit, Loose = BlockFlags.Loose, Flr = BlockFlags.Floor, Wet = BlockFlags.Wet;

        static Wl Ext(float x, int side, byte skin = 0, char op = '.', float w = .45f, Mat m = Mat.Brick) => new Wl(x, w, m, skin, op, side, .75f);
        static Wl Stud(float xc, byte skin, char op = 'd', float w = .2f) => new Wl(xc - w / 2, w, Mat.Plaster, skin, op, 0, 1.1f);
        static Wl Col(float xc, Mat m = Mat.Steel, float w = .3f, byte skin = 0) => new Wl(xc - w / 2, w, m, skin, 'c');
        static Wl[] L(params Wl[] w) => w;

        // ---------------------------------------------------------------- Nether Wallop Lane

        static void Shed(Bld b)
        {
            // planks on two walls, a window towards the crane, a workbench that props up nothing. It has leaned since the Jubilee.
            const float o = .035f;
            b.Box(Ti, 0, 0, .16f, .31f, 0, 0); b.Box(Ti, 0, .31f, .16f, .62f, 0, 0); b.Box(Gl, o + .04f, .62f, o + .12f, 1.24f, Lit, 0, 1.3f); b.Box(Ti, o * 2, 1.24f, o * 2 + .16f, 1.86f, 0, 0);
            b.Box(Ti, 3.04f, 0, 3.2f, .31f, 0, 0); b.Box(Ti, 3.04f, .31f, 3.2f, .62f, 0, 0); for (int i = 1; i < 3; i++) b.Box(Ti, 3.04f + o * i, .62f * i, 3.2f + o * i, .62f * (i + 1), 0, 0);
            float s = o * 3; b.Slab(Ti, s - .03f, 3.2f + s, 1.98f, .12f, 0, Flr, 2f, 1.1f);
            var r = Bld.RoofSpec.House(Tl, 2); r.Tr = .1f; r.Tt = .07f; r.PieceR = 1.05f; r.PieceT = 1.05f; r.OverL = r.OverR = .25f; r.PostW = .12f; r.Attic = "bare";
            b.Gable(s, 3.2f + s, 1.98f, .95f, r);
            for (int i = 0; i < 3; i++) b.RoomAt(.16f + o * i - (i > 0 ? .02f : 0), .62f * i, 3.04f + o * i + .02f, .62f * (i + 1), Skins.Bare, true, 1.75f, 1.5f);
            // the bottom boards are half height: they are what is left standing when the rest has gone
            b.Put("table", 1.0f, 0); b.Put("gnome", .8f, .75f); b.Put("lawnmower", 2.4f, 0);
            b.Keep("bench", 5.2f, 0, "the bench");
            b.Done(3.2f, -8, 11);
        }

        static void Greenhouse(Bld b)
        {
            // glass on glass on glass. The middle post holds the ridge, the ridge holds the panes.
            const float W = 5.6f, eav = 2.0f;
            foreach (var x in new[] { 0f, W - .3f })
            {
                b.Box(Bk, x, 0, x + .3f, .3f); float c = x + .15f;
                b.Box(Ti, x + .03f, .3f, x + .27f, .4f, 0, 1, 1.9f);
                b.Box(Gl, c - .05f, .4f, c + .05f, 1.28f, 0, 0, 1.9f); b.Box(Ti, c - .08f, 1.28f, c + .08f, 1.36f, 0, 1, 1.9f); b.Box(Gl, c - .05f, 1.36f, c + .05f, eav - .3f, 0, 0, 1.9f);
                b.Box(Ti, x, eav - .3f, x + .3f, eav, 0, 1, 1.9f);
            }
            float xm = W / 2, rise = 1.35f, yb = eav - Bld.Bite;
            // ties each side of the middle post
            b.Slab(Fe, .3f, xm - .07f, eav, .08f, 0, 0, .2f, 1.3f); b.Slab(Fe, xm + .07f, W - .3f, eav, .08f, 0, 0, .2f, 1.3f);
            b.Post(Fe, xm, .14f, 0, eav + rise - .07f, 1.15f, 0, .2f);
            GlassSlope(b, -.12f, yb - .12f * rise / (W / 2), xm, yb + rise, 4); GlassSlope(b, xm, yb + rise, W + .12f, yb - .12f * rise / (W / 2), 4);
            float a = MathF.Atan(rise / (W / 2)), cy = yb + rise + .09f * MathF.Cos(a) - Bld.Bite;
            b.Box(Fe, xm - .14f, cy, xm + .14f, cy + .1f, 0, 0, 1.9f); b.Box(Fe, xm - .05f, cy + .1f, xm + .05f, cy + .5f, 0, 0, .06f);
            // the lean-to with the tomatoes
            float x1 = W + 1.9f;
            b.Box(Bk, x1 - .3f, 0, x1, .3f); b.Box(Gl, x1 - .2f, .3f, x1 - .1f, 1.3f, 0, 0, 1.9f); b.Box(Ti, x1 - .3f, 1.3f, x1, 1.4f, 0, 1, 1.9f);
            b.Box(Ti, W, 1.36f, W + .14f, 1.92f, 0, 1, 1.9f);
            GlassSlope(b, W + .14f - .11f, 1.92f + .03f - Bld.Bite, x1 + .1f, 1.4f - .02f, 2);
            b.RoomAt(.3f, 0, W - .3f, eav, Skins.Plain, false); b.RoomAt(W, 0, x1 - .3f, 1.3f, Skins.Plain, false);
            // staging
            b.Put("table", 1.15f, 0); b.Put("trophy", 1.55f, .75f); b.Put("crate", .9f, .75f); b.Put("barrel", 2.3f, 0); b.Put("shelf_pots", 3.75f, 0); b.Put("plant", 4.8f, 0);
            b.Put("plant", W + .55f, 0); b.Put("plant", W + 1.2f, 0);
            b.Keep("flower_bed", x1 + 2.2f, 0, "the flower bed");
            b.Done(x1, -8, 15);
        }
        static void GlassSlope(Bld b, float x0, float y0, float x1, float y1, int panes)
        {
            float dx = x1 - x0, dy = y1 - y0, L = MathF.Sqrt(dx * dx + dy * dy), ux = dx / L, uy = dy / L, bar = .07f, s = (L - bar * (panes + 1)) / panes, t = 0;
            for (int i = 0; i <= panes; i++)
            {
                b.Slope(Ti, x0 + ux * t, y0 + uy * t, x0 + ux * (t + bar), y0 + uy * (t + bar), .09f, 9, 1, 0, 1.9f); t += bar; if (i == panes) break;
                b.Slope(Gl, x0 + ux * t, y0 + uy * t, x0 + ux * (t + s), y0 + uy * (t + s), .065f, 9, 0, .012f, 1.9f); t += s;
            }
        }

        static void Privy(Bld b)
        {
            // it has been leaning on the coal store since the war. Every course is a finger further over.
            float lean = .035f; int n = 5; float h = .46f, w = .32f, y = 0;
            for (int i = 0; i < n; i++) { float o = i * lean; if (i == 0) { b.Box(Bk, o, 0, o + w, .2f); b.Box(Bk, o, .2f, o + w, h); } else b.Box(Bk, o, y, o + w, y + h); if (i < 4) { if (i == 0) { b.Box(Ti, 1.62f, 0, 1.7f, 1.84f, 0, 1, 1.6f); b.Box(Ti, 1.7f, 0, 1.86f, .92f, 0, 0, 1.8f); b.Box(Ti, 1.7f, .92f, 1.86f, 1.84f, 0, 0, 1.8f); } } y += h; }
            b.Box(Sn, 1.6f, 1.84f, 2.02f, 2.3f);                                  // lintel over the door
            b.Slab(Ti, 4 * lean, 2.02f, 2.42f, .12f, 0, Flr, 2f, 1f);
            b.RoomAt(.4f, 0, 1.62f, 2.3f, Skins.Paint2, true);
            b.Put("toilet", .72f, 0); b.Box(Ti, .39f, 1.3f, .98f, 1.37f, 0, 2, .3f); b.Put("teapot", .72f, 1.37f);
            // tin roof, falling to the left
            float ax = -.18f, ay = 2.42f - .12f, bx = 2.25f, by = 2.42f + .42f;
            b.Slope(St, ax, ay + .0f, bx, by, .08f, 1.25f, 1); b.Box(Bk, 1.76f, 2.42f, 2.02f, 2.42f + .30f);
            // the coal store it leans on
            b.Box(Bk, 2.02f, 0, 2.34f, .2f, 0, 1); b.Stack(Bk, 2.02f, .32f, .2f, 1.6f, .47f, 1); b.Box(Bk, 4.4f, 0, 4.72f, .2f, 0, 1); b.Stack(Bk, 4.4f, .32f, .2f, 1.2f, .5f, 1);
            b.Post(Ti, 3.3f, .14f, 0, 1.36f, 1.4f);
            b.Slope(Tl, 2.1f, 1.6f - .0f, 4.95f, 1.6f - .4f * 2.85f / 2.38f + .06f, .12f, .95f, 1);
            b.RoomAt(2.34f, 0, 4.4f, 1.3f, Skins.Bare, false);
            b.Put("barrel", 2.8f, 0); b.Put("crate", 3.85f, 0);
            b.Keep("pigeon_loft", 7.0f, 0, "the pigeon loft");
            b.Done(4.72f, -8, 13);
        }

        static void Garage(Bld b)
        {
            // two long beams and one pier in the middle. The end walls are only there for company.
            const float W = 7.2f; float xm = W / 2, y1 = 2.55f;
            b.Wall(Ext(0, -1, 1, 'w', .34f), 0, y1); b.Wall(Ext(W - .34f, 1, 1, 'd', .34f), 0, y1);
            b.Stack(Bk, xm - .3f, .6f, 0, y1, .5f, 0, 2f);
            b.Slab(Co, 0, W, y1 + .28f, .28f, 1, Flr, 2f, 1.8f, xm);
            b.RoomAt(.34f, 0, xm - .3f, y1, Skins.Bare, true); b.RoomAt(xm + .3f, 0, W - .34f, y1, Skins.Plain, false);
            float y = y1 + .28f;
            // the front board, stepped up in the middle like a proper building
            b.Stack(Bk, 0, .34f, y, y + .5f, .5f, 1); b.Stack(Bk, W - .34f, .34f, y, y + .5f, .5f, 1);
            b.Slab(Ti, .34f, W - .34f, y + .5f, .5f, 1, 0, .1f, 1.7f, xm - 1.2f, xm + 1.2f);
            b.Slab(Ti, xm - 1.2f, xm + 1.2f, y + 1.0f, .5f, 1, 0, .1f, 1.2f);
            b.Row(.34f, xm - .3f, 0, y1, "table+crate,rocking_horse"); b.Row(xm + .3f, W - .34f, 0, y1, "lawnmower,shelf_pots");
            b.Keep("tree", W + 3.6f, 0, "the tree");
            b.Done(W, -9, 15);
        }

        // ---------------------------------------------------------------- Tanner's Row

        static void EndHouse(Bld b)
        {
            // number 1. The chimney stands on the far wall: take the wall under it and it comes down through the house.
            const float W = 6.2f; b.Sills = true;
            var ws = L(Ext(0, -1, 0, 'w'), Stud(3.3f, Skins.Floral), Ext(W - .6f, 1, 0, '.', .6f));
            b.Level(0, 2.75f, .25f, ws, Ti, 0, "floral*:piano,armchair", "tile:cooker,sink,chair");
            ws[0].Op = 'w'; ws[1] = Stud(2.9f, Skins.Stripe);
            b.Level(2.75f, 2.6f, .22f, ws, Ti, 0, "stripe:bed", "tile*:bathtub,toilet");
            var r = Bld.RoofSpec.House(Tl, 1); r.OverR = 0; r.Attic = "bare:crate|crate";
            b.Gable(0, W - .75f, 5.35f, 2.3f, r);
            b.Chimney(W - .375f, .75f, 5.35f, 8.6f, 0, 2); b.Aerial(W - .375f, 8.6f, 1.7f);
            // the scullery
            b.Wall(Ext(W + 1.9f, 1, 0, 'd', .34f), 0, 2.2f); b.Box(Ti, W, 2.3f, W + .16f, 2.55f, 0, 0, 1.9f);
            b.Slab(Ti, W, W + 2.24f, 2.3f, .1f, 0, 0, 1.9f, 1.2f);
            b.Slope(Tl, W, 2.98f, W + 2.5f, 2.2f, .12f, 1f, 1);
            b.Fill(W, W + 1.9f, 0, 2.2f, "bare:boiler,barrel");
            b.Pipe(W - .3f, 1.2f);
            b.Keep("cat_window", W + 4.6f, 0, "the cat's window");
            b.Done(W + 2.24f, -9, 18);
        }
    }
}
