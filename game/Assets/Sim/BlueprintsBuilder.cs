// The draughtsman: small helpers that turn "a wall here, a bed there" into blocks.
// Conventions every blueprint keeps:
//  * axis-aligned neighbours share an edge exactly (within a millimetre);
//  * where a sloped piece (roof, brace, leg) meets a level one, it bites in by Bite metres, so there is always contact to bond;
//  * a chain of sloped pieces with slightly different angles meets at the middle of its end faces.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    /// One wall, column or partition as it appears on a floor plan line.
    internal struct Wl
    {
        public float X, W; public Mat M; public byte Skin; public char Op; public int Side; public float Course;
        public Wl(float x, float w, Mat m, byte skin = 0, char op = '.', int side = 0, float course = 0.8f) { X = x; W = w; M = m; Skin = skin; Op = op; Side = side; Course = course; }
        public float R => X + W; public float C => X + W / 2;
        public Wl With(char op) { var w = this; w.Op = op; return w; }
        public Wl At(float x) { var w = this; w.X = x; return w; }
        public Wl Of(Mat m, byte skin = 0) { var w = this; w.M = m; w.Skin = skin; return w; }
    }

    internal sealed class Bld
    {
        public const float Bite = 0.025f;
        public readonly Blueprint P = new Blueprint();
        public readonly List<string> Notes = new List<string>();
        uint _r; readonly uint _seed;
        public float Piece = 1.3f;                 // how long a floor piece is
        public Mat LintelMat = Mat.Stone; public byte LintelSkin = 0;
        public Mat FrameMat = Mat.Timber; public byte FrameSkin = 1;
        public bool Sills = false;
        public Bld(string id, int seed) { P.Id = id; _seed = (uint)seed * 2654435761u + 77u; _r = _seed | 1; foreach (char c in id) _r = _r * 31 + c; if (_r == 0) _r = 1; }

        public uint Next() { _r ^= _r << 13; _r ^= _r >> 17; _r ^= _r << 5; return _r; }
        public float R01() => (Next() & 0xFFFFFF) / 16777216f;
        public float Rand(float a, float b) => a + (b - a) * R01();
        public int Pick(int n) => (int)(Next() % (uint)n);
        public T Pick<T>(params T[] a) => a[Pick(a.Length)];

        // ---- raw blocks
        public int Obb(Mat m, float cx, float cy, float w, float h, float a, BlockFlags f = 0, byte skin = 0, float depth = 2f)
        {
            var b = new Block { Mat = m, Flags = f, Skin = skin, Prop = -1, Hx = w / 2, Hy = h / 2, Depth = depth, RestX = cx, RestY = cy, Lx = cx, Ly = cy, La = a, Body = 0, Room = -1, Mass = Tuning.Density[(int)m] * w * h, Seed = Next() };
            if (a == 0 && cy - h / 2 < 0.002f) b.Flags |= BlockFlags.Anchor;
            P.Blocks.Add(b); return P.Blocks.Count - 1;
        }
        public int Box(Mat m, float x0, float y0, float x1, float y1, BlockFlags f = 0, byte skin = 0, float depth = 2f)
            => Obb(m, (x0 + x1) / 2, (y0 + y1) / 2, x1 - x0, y1 - y0, 0, f, skin, depth);
        public void Flag(int i, BlockFlags f) { var b = P.Blocks[i]; b.Flags |= f; P.Blocks[i] = b; }

        // ---- masonry
        /// A stack of courses. Wider than 0.8 m it is laid two or three across with staggered joints.
        public void Stack(Mat m, float x, float w, float y0, float y1, float course = 0.8f, byte skin = 0, float depth = 2f, BlockFlags f = 0)
        {
            if (y1 - y0 < 0.02f) return;
            int n = Math.Max(1, (int)MathF.Round((y1 - y0) / course)); float h = (y1 - y0) / n;
            for (int i = 0; i < n; i++)
            {
                float a = y0 + h * i, b = a + h;
                if (w < 0.8f) { Box(m, x, a, x + w, b, f, skin, depth); continue; }
                int k = Math.Max(2, (int)MathF.Round(w / 0.8f));
                if ((i & 1) == 0) { for (int j = 0; j < k; j++) Box(m, x + w * j / k, a, x + w * (j + 1) / k, b, f, skin, depth); }
                else
                {
                    float half = w / k / 2; Box(m, x, a, x + half + (k == 2 ? half * .5f : 0), b, f, skin, depth);
                    if (k == 2) { Box(m, x + half * 1.5f, a, x + w, b, f, skin, depth); }
                    else { for (int j = 0; j < k - 1; j++) Box(m, x + half + w * j / k, a, x + half + w * (j + 1) / k, b, f, skin, depth); Box(m, x + w - half, a, x + w, b, f, skin, depth); }
                }
            }
        }
        /// A single-piece-wide post: timber, steel, stone. Pieces about 'len' long.
        public void Post(Mat m, float xc, float w, float y0, float y1, float len = 1.5f, byte skin = 0, float depth = 0.35f, BlockFlags f = 0)
        {
            if (y1 - y0 < 0.02f) return;
            int n = Math.Max(1, (int)MathF.Round((y1 - y0) / len)); float h = (y1 - y0) / n;
            for (int i = 0; i < n; i++) Box(m, xc - w / 2, y0 + h * i, xc + w / 2, y0 + h * (i + 1), f, skin, depth);
        }
        /// Pieces laid end to end along the level, split at every x in 'at' and then into lengths of at most Piece.
        public void Slab(Mat m, float x0, float x1, float top, float th, byte skin = 0, BlockFlags f = BlockFlags.Floor, float depth = 2f, float piece = 0, params float[] at)
        {
            if (piece <= 0) piece = Piece;
            var cuts = new List<float> { x0, x1 };
            foreach (var a in at) if (a > x0 + 0.12f && a < x1 - 0.12f) cuts.Add(a);
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float a = cuts[i], b = cuts[i + 1]; if (b - a < 0.001f) continue;
                int n = Math.Max(1, (int)MathF.Ceiling((b - a) / piece - 0.15f));
                for (int k = 0; k < n; k++) Box(m, a + (b - a) * k / n, top - th, a + (b - a) * (k + 1) / n, top, f, skin, depth);
            }
        }

        // ---- walls with holes in them
        public void Wall(in Wl w, float y0, float y1, bool lit = false)
        {
            float H = y1 - y0; bool thin = w.W < 0.3f;
            switch (w.Op)
            {
                case ' ': case 'n': return;
                case 'c': Post(w.M, w.C, w.W, y0, y1, 1.6f, w.Skin, w.M == Mat.Steel || w.M == Mat.Iron ? 0.3f : 0.55f); return;
                case 'w': Opening(w, y0, y1, y0 + MathF.Min(0.9f, H * .32f), y1 - MathF.Max(0.3f, H * .14f), true, lit); return;
                case 's': Opening(w, y0, y1, y0 + 0.4f, y1 - MathF.Max(0.3f, H * .1f), true, lit); return;   // shop front, french window
                case 'h': Opening(w, y0, y1, y0 + H * .55f, y1 - MathF.Max(0.25f, H * .15f), true, lit); return;  // high little window
                case 'd': Opening(w, y0, y1, y0, y0 + MathF.Min(2.1f, H - 0.25f), false, lit); return;
                case 'g': // glass from floor to ceiling in a thin frame
                {
                    float gx = w.C; int n = Math.Max(1, (int)MathF.Round(H / 1.5f)); float h = H / n;
                    for (int i = 0; i < n; i++) Box(Mat.Glass, gx - w.W / 2, y0 + h * i, gx + w.W / 2, y0 + h * (i + 1), lit ? BlockFlags.Lit : 0, w.Skin, 1.9f);
                    return;
                }
                default: Stack(w.M, w.X, w.W, y0, y1, thin ? MathF.Max(w.Course, 1.0f) : w.Course, w.Skin); return;
            }
        }
        void Opening(in Wl w, float y0, float y1, float a, float b, bool glass, bool lit)
        {
            bool thin = w.W < 0.3f; float x0 = w.X, x1 = w.R;
            if (a > y0 + 0.02f)
            {
                float s = Sills && !thin ? 0.12f : 0; Stack(w.M, x0, w.W, y0, a - s, w.Course, w.Skin);
                if (s > 0) Box(LintelMat, x0 - (w.Side < 0 ? 0.08f : 0), a - s, x1 + (w.Side > 0 ? 0.08f : 0), a, 0, LintelSkin);
            }
            if (thin)
            {
                Post(glass ? Mat.Glass : FrameMat, w.C, w.W * .7f, a, b, 2.2f, FrameSkin, glass ? 1.6f : 0.5f);
                Stack(w.M, x0, w.W, b, y1, 1f, w.Skin); return;
            }
            float post = MathF.Min(0.16f, w.W * .4f), g = glass ? 0.07f : 0.09f, inset = 0.05f;
            // the frame carries the wall above; the pane or the door leaf is on the street side
            if (w.Side <= 0) { Post(FrameMat, x1 - post / 2, post, a, b, 1.6f, FrameSkin, 1.7f); Pane(glass, x0 + inset, x0 + inset + g, a, b, lit); }
            else { Post(FrameMat, x0 + post / 2, post, a, b, 1.6f, FrameSkin, 1.7f); Pane(glass, x1 - inset - g, x1 - inset, a, b, lit); }
            float lh = MathF.Min(0.26f, y1 - b);
            Box(LintelMat, x0 - (w.Side < 0 ? 0.05f : 0), b, x1 + (w.Side > 0 ? 0.05f : 0), b + lh, 0, LintelSkin);
            Stack(w.M, x0, w.W, b + lh, y1, w.Course, w.Skin);
        }
        void Pane(bool glass, float x0, float x1, float a, float b, bool lit)
        {
            int n = glass && b - a > 1.35f ? 2 : 1; float h = (b - a) / n;
            for (int i = 0; i < n; i++) Box(glass ? Mat.Glass : Mat.Timber, x0, a + h * i, x1, a + h * (i + 1), lit && glass ? BlockFlags.Lit : 0, glass ? (byte)0 : FrameSkin, glass ? 1.6f : 1.4f);
        }

        // ---- a whole storey: walls, the floor over them, the rooms between them and what is in the rooms
        /// y0 = floor you stand on, h = floor to floor, th = thickness of the floor above.
        /// Room text: "skin*: prop, prop+onTop, _, prop". * = lamp on, _ = a wider gap, + = stands on top of, ! = no back wall.
        public void Level(float y0, float h, float th, Wl[] ws, Mat floor, byte fskin, params string[] rooms)
        {
            float y1 = y0 + h - th; var live = new List<Wl>();
            foreach (var w in ws) if (w.Op != ' ' && w.Op != 'n') live.Add(w);
            for (int i = 0; i < live.Count; i++)
            {
                bool lit = (i < rooms.Length && rooms[i].Contains("*")) || (i > 0 && i - 1 < rooms.Length && rooms[i - 1].Contains("*"));
                Wall(live[i], y0, y1, lit);
            }
            if (th > 0)
            {
                var at = new List<float>(); foreach (var w in live) at.Add(w.C);
                Slab(floor, live[0].X, live[live.Count - 1].R, y0 + h, th, fskin, BlockFlags.Floor, 2f, 0, at.ToArray());
            }
            for (int i = 0; i + 1 < live.Count && i < rooms.Length; i++)
            {
                float a = live[i].R, b = live[i + 1].X;
                Fill(a, b, y0, y1, rooms[i], live[i].Op == 'c' ? live[i].C : a, live[i + 1].Op == 'c' ? live[i + 1].C : b);
            }
        }
        public void Fill(float a, float b, float y0, float y1, string spec, float ra = float.NaN, float rb = float.NaN)
        {
            if (string.IsNullOrEmpty(spec)) return;
            string head = spec, list = ""; int c = spec.IndexOf(':'); if (c >= 0) { head = spec.Substring(0, c); list = spec.Substring(c + 1); }
            if (!head.Contains("!")) RoomAt(float.IsNaN(ra) ? a : ra, y0, float.IsNaN(rb) ? b : rb, y1, SkinOf(head.Replace("*", "").Trim()), head.Contains("*"));
            if (list.Length > 0) Row(a, b, y0, y1, list);
        }
        public int RoomAt(float x0, float y0, float x1, float y1, byte skin, bool lit = false, float lampX = float.NaN, float lampY = float.NaN)
        {
            P.Rooms.Add(new Room { X = x0, Y = y0, W = x1 - x0, H = y1 - y0, Skin = skin, Lit = lit, LampX = float.IsNaN(lampX) ? (x0 + x1) / 2 : lampX, LampY = float.IsNaN(lampY) ? y1 - MathF.Min(0.5f, (y1 - y0) * .2f) : lampY, Health = 1 });
            return P.Rooms.Count - 1;
        }
        public static byte SkinOf(string s)
        {
            switch (s)
            {
                case "floral": return Skins.Floral; case "stripe": return Skins.Stripe; case "damask": return Skins.Damask; case "nursery": return Skins.Nursery;
                case "tile": return Skins.BathTile; case "office": return Skins.Office; case "bare": return Skins.Bare;
                case "p1": return Skins.Paint1; case "p2": return Skins.Paint2; case "p3": return Skins.Paint3; case "p4": return Skins.Paint4; default: return Skins.Plain;
            }
        }
        /// Furniture along a floor, evenly spread, never overlapping. What does not fit is left at the shop.
        public void Row(float x0, float x1, float y, float yTop, string list)
        {
            var items = list.Split(','); float sum = 0; int gaps = 1; var keep = new List<string>();
            float room = x1 - x0 - 0.06f;
            foreach (var raw in items)
            {
                string s = raw.Trim(); if (s.Length == 0) continue;
                if (s == "_") { gaps++; keep.Add(s); continue; }
                var parts = s.Split('+'); float w = 0, h = 0; bool ok = true;
                foreach (var p in parts) { int k = Props.Find(p); if (k < 0) { Notes.Add("no prop " + p); ok = false; break; } w = MathF.Max(w, Props.All[k].W); h += Props.All[k].H; }
                if (!ok) continue;
                if (sum + w + 0.04f * (gaps + 1) > room || h > yTop - y - 0.02f) { Notes.Add("no room for " + s + " at " + x0.ToString("0.0") + "," + y.ToString("0.0")); continue; }
                sum += w; gaps++; keep.Add(s);
            }
            float g = (room - sum) / gaps, x = x0 + 0.03f + g;
            foreach (var s in keep)
            {
                if (s == "_") { x += g; continue; }
                var parts = s.Split('+'); float w = 0; foreach (var p in parts) w = MathF.Max(w, Props.All[Props.Find(p)].W);
                float cx = x + w / 2 + Rand(-.3f, .3f) * MathF.Min(g, 0.6f), yy = y;
                foreach (var p in parts) { Put(p, cx, yy); yy += Props.All[Props.Find(p)].H; }
                x += w + g;
            }
        }
        /// One prop standing on y, centred on x.
        public int Put(string name, float x, float y, BlockFlags f = BlockFlags.Loose)
        {
            int k = Props.Find(name); if (k < 0) { Notes.Add("no prop " + name); return -1; }
            var d = Props.All[k]; float depth = MathF.Min(0.5f, MathF.Max(0.12f, d.W * .4f));
            P.Blocks.Add(new Block { Mat = Mat.Prop, Flags = f, Prop = (short)k, Hx = d.W / 2, Hy = d.H / 2, Depth = depth, RestX = x, RestY = y + d.H / 2, Lx = x, Ly = y + d.H / 2, Mass = d.Mass, Room = -1, Seed = Next() });
            return P.Blocks.Count - 1;
        }
        /// The thing to leave standing.
        public void Keep(string name, float x, float y, string note) { Put(name, x, y, BlockFlags.Keep | (y < 0.002f ? BlockFlags.Anchor : 0)); P.KeepNote = note; }
        public void Pipe(float x, float y) => P.Pipes.Add(new Pipe { X = x, Y = y });

        // ---- slopes
        /// Pieces along the line from (x0,y0) to (x1,y1), lying on its left-hand side (above it when it runs rightwards).
        public void Slope(Mat m, float x0, float y0, float x1, float y1, float th, float piece, byte skin = 0, float off = 0, float depth = 2f, BlockFlags f = 0)
        {
            float dx = x1 - x0, dy = y1 - y0, L = MathF.Sqrt(dx * dx + dy * dy); if (L < 0.05f) return;
            float ux = dx / L, uy = dy / L; float nx = -uy, ny = ux; int n = Math.Max(1, (int)MathF.Round(L / piece)); float s = L / n, a = MathF.Atan2(dy, dx);
            // keep angles between -90 and 90 so textures stay the right way up
            if (a > MathF.PI / 2) a -= MathF.PI; else if (a <= -MathF.PI / 2) a += MathF.PI;
            for (int i = 0; i < n; i++) { float t = s * (i + .5f); Obb(m, x0 + ux * t + nx * (off + th / 2), y0 + uy * t + ny * (off + th / 2), s, th, a, f, skin, depth); }
        }
        /// A straight brace between two surfaces. e0, e1: 'v' the end stops at an upright face, 'h' at a level one, 'x' as given.
        public void Brace(Mat m, float x0, float y0, float x1, float y1, float th, char e0 = 'v', char e1 = 'h', byte skin = 0, float depth = 0.2f, float piece = 99f)
        {
            float dx = x1 - x0, dy = y1 - y0, L = MathF.Sqrt(dx * dx + dy * dy), c = MathF.Abs(dx) / L, s = MathF.Abs(dy) / L, ux = dx / L, uy = dy / L;
            float Pull(char e) => e == 'v' ? (th / 2 * s - Bite) / MathF.Max(c, .1f) : e == 'h' ? (th / 2 * c - Bite) / MathF.Max(s, .1f) : 0;
            float a = Pull(e0), b = Pull(e1); Slope(m, x0 + ux * a, y0 + uy * a, x1 - ux * b, y1 - uy * b, th, piece, skin, -th / 2, depth);
        }

        public struct RoofSpec
        {
            public Mat Rafter, Tile; public byte RSkin, TSkin; public float Tr, Tt, OverL, OverR, PieceR, PieceT; public int Posts; public string Attic; public float PostW; public bool Ridge;
            public static RoofSpec House(Mat tile, byte tskin) => new RoofSpec { Rafter = Mat.Timber, Tile = tile, RSkin = 0, TSkin = tskin, Tr = .14f, Tt = .11f, OverL = .3f, OverR = .3f, PieceR = 1.7f, PieceT = 1.0f, Posts = 1, Attic = "bare", PostW = .18f, Ridge = true };
        }
        /// A pitched roof standing on a level tie at y between xl and xr. The apex is at xm.
        public void Gable(float xl, float xr, float y, float rise, RoofSpec s, float xm = float.NaN)
        {
            if (float.IsNaN(xm)) xm = (xl + xr) / 2; float yb = y - Bite, top = yb + rise;
            // no overhang: the roof stops against a wall or a chimney, so its foot moves in by its own thickness
            float th0 = s.Tr + s.Tt, wl = xl, wr = xr;
            for (int k = 0; k < 3; k++) { if (s.OverL <= 0) xl = wl + th0 * MathF.Sin(MathF.Atan(rise / (xm - xl))) - .012f; if (s.OverR <= 0) xr = wr - th0 * MathF.Sin(MathF.Atan(rise / (xr - xm))) + .012f; }
            float tl = rise / (xm - xl), tr = rise / (xr - xm), al = MathF.Atan(tl), ar = MathF.Atan(tr);
            // left slope runs up to the right; right slope runs down to the right, so both lie above their line
            float lx = xl - s.OverL * MathF.Cos(al), ly = yb - s.OverL * MathF.Sin(al), rx = xr + s.OverR * MathF.Cos(ar), ry = yb - s.OverR * MathF.Sin(ar);
            Slope(s.Rafter, lx, ly, xm, top, s.Tr, s.PieceR, s.RSkin); Slope(s.Rafter, xm, top, rx, ry, s.Tr, s.PieceR, s.RSkin);
            if (s.Tt > 0) { Slope(s.Tile, lx, ly, xm, top, s.Tt, s.PieceT, s.TSkin, s.Tr); Slope(s.Tile, xm, top, rx, ry, s.Tt, s.PieceT, s.TSkin, s.Tr); }
            float full = s.Tr + s.Tt;
            if (s.Ridge) { float half = full * MathF.Max(MathF.Sin(al), MathF.Sin(ar)) + .06f, yc = top + full * MathF.Min(MathF.Cos(al), MathF.Cos(ar)) - Bite; Box(s.Tt > 0 ? s.Tile : s.Rafter, xm - half, yc, xm + half, yc + .16f, 0, s.TSkin); }
            float Under(float x) => x < xm ? yb + (x - xl) * tl : yb + (xr - x) * tr;
            float PostTop(float x) { float h = s.PostW / 2; return MathF.Min(Under(x - h), Under(x + h)) + Bite; }
            if (s.Posts == 1) Post(s.Rafter, xm, s.PostW, y, PostTop(xm), 1.4f, s.RSkin, .3f);
            else if (s.Posts == 2) { foreach (var x in new[] { xl + (xm - xl) * .5f, xr - (xr - xm) * .5f }) Post(s.Rafter, x, s.PostW, y, PostTop(x), 1.4f, s.RSkin, .3f); }
            else if (s.Posts >= 3) { foreach (var x in new[] { xl + (xm - xl) * .5f, xm, xr - (xr - xm) * .5f }) Post(s.Rafter, x, s.PostW, y, PostTop(x), 1.4f, s.RSkin, .3f); }
            if (!string.IsNullOrEmpty(s.Attic))
            {
                // the attic's back wall in slices, their stepped ends hidden behind the thickness of the roof
                string head = s.Attic, list = ""; int c = head.IndexOf(':'); if (c >= 0) { list = head.Substring(c + 1); head = head.Substring(0, c); }
                bool lit = head.Contains("*"); byte sk = SkinOf(head.Replace("*", "").Trim()); float sh = MathF.Max(.24f, full * 1.15f);
                int n = Math.Max(1, (int)MathF.Round(rise / sh)); sh = rise / n;
                for (int i = 0; i < n; i++) { float ym = y + sh * (i + .4f), w0 = xl + (ym - y) / tl, w1 = xr - (ym - y) / tr; if (w1 - w0 > .1f) RoomAt(w0, y + sh * i, w1, y + sh * (i + 1), sk, lit, xm, y + rise * .55f); }
                if (list.Length > 0) { var bays = list.Split('|'); int k = 0; foreach (var bay in bays) { AtticBay(k++, bays.Length, xl, xm, xr, y, rise, s, bay); } }
            }
        }
        void AtticBay(int k, int n, float xl, float xm, float xr, float y, float rise, RoofSpec s, string list)
        {
            // which stretch of floor: between the posts
            var xs = new List<float> { xl + 1.0f / (rise / (xm - xl)) }; float h = s.PostW / 2;
            if (s.Posts == 1) { xs.Add(xm - h); xs.Add(xm + h); } else if (s.Posts == 2) { float a = xl + (xm - xl) * .5f, b = xr - (xr - xm) * .5f; xs = new List<float> { a + h, b - h }; }
            xs.Add(xr - 1.0f / (rise / (xr - xm))); int i = Math.Min(k * 2, xs.Count - 2);
            float x0 = xs[i], x1 = xs[i + 1]; float top = y + MathF.Min(s.Posts == 2 ? rise * .5f : 1.05f, rise) - .05f;
            Row(x0, x1, y, MathF.Max(top, y + .9f), list);
        }

        /// Half an ellipse of pieces standing on y: a dome or an arch. r = half width, h = height. Returns the height at which something stands on top.
        public float Dome(Mat m, float xc, float y, float r, float h, int n, float th, byte skin = 0, BlockFlags f = 0, float depth = 2f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = MathF.PI * (1 - (float)i / n), c = MathF.PI * (1 - (i + 1f) / n);
                Slope(m, xc + r * MathF.Cos(a), y + h * MathF.Sin(a), xc + r * MathF.Cos(c), y + h * MathF.Sin(c), th, 99, skin, -th / 2, depth, f);
            }
            return (n & 1) == 1 ? y + h * MathF.Cos(MathF.PI / (2 * n)) + th / 2 : y + h + th * .5f - .02f;
        }
        /// Where a post of width w at x meets the underside of that dome.
        public static float UnderDome(float xc, float y, float r, float h, int n, float th, float x, float w)
        {
            float best = 1e9f;
            foreach (float px in new[] { x - w / 2, x + w / 2 }) for (int i = 0; i < n; i++)
                {
                    float a = MathF.PI * (1 - (float)i / n), c = MathF.PI * (1 - (i + 1f) / n), ax = xc + r * MathF.Cos(a), ay = y + h * MathF.Sin(a), bx = xc + r * MathF.Cos(c), by = y + h * MathF.Sin(c);
                    if (px < ax - .001f || px > bx + .001f) continue; float t = (by - ay) / (bx - ax); best = MathF.Min(best, ay + (px - ax) * t - th / 2 * MathF.Sqrt(1 + t * t));
                }
            return best + Bite;
        }
        /// Back wall under a dome or any curve: slices between left(y) and right(y).
        public void Slices(float y0, float y1, float step, Func<float, float> left, Func<float, float> right, byte skin, bool lit = false)
        {
            int n = Math.Max(1, (int)MathF.Round((y1 - y0) / step)); float h = (y1 - y0) / n;
            for (int i = 0; i < n; i++) { float ym = y0 + h * (i + .5f), a = left(ym), b = right(ym); if (b - a > .1f) RoomAt(a, y0 + h * i, b, y0 + h * (i + 1), skin, lit, (a + b) / 2, y0 + (y1 - y0) * .55f); }
        }

        // ---- roof furniture
        public void Chimney(float xc, float w, float y0, float y1, byte skin, int pots = 2, Mat m = Mat.Brick)
        {
            Stack(m, xc - w / 2, w, y0, y1 - .22f, .7f, skin, 1.0f); Box(m == Mat.Brick ? Mat.Stone : m, xc - w / 2 - .08f, y1 - .22f, xc + w / 2 + .08f, y1, 0, 0, 1.1f);
            for (int i = 0; i < pots; i++) { float px = xc + (pots == 1 ? 0 : (i - (pots - 1) / 2f) * (w - .1f) / (pots - 1) * .8f); Box(Mat.Tile, px - .12f, y1, px + .12f, y1 + .55f, 0, 0, .14f); }
        }
        public void Parapet(Mat m, float x, float w, float y, float h, byte skin, bool coping = true)
        {
            float c = coping ? .12f : 0; Stack(m, x, w, y, y + h - c, .7f, skin); if (coping) Box(Mat.Stone, x - .05f, y + h - c, x + w + .05f, y + h);
        }
        /// A television aerial. Everybody had one.
        public void Aerial(float x, float y, float h = 1.5f)
        {
            Post(Mat.Iron, x, .06f, y, y + h, 1.6f, 0, .04f); Box(Mat.Iron, x + .03f, y + h - .22f, x + .75f, y + h - .16f, 0, 0, .04f); Box(Mat.Iron, x - .5f, y + h - .22f, x - .03f, y + h - .16f, 0, 0, .3f); Box(Mat.Iron, x + .03f, y + h - .62f, x + .5f, y + h - .56f, 0, 0, .3f);
        }
        /// A water tank on legs.
        public void Tank(float x0, float x1, float y, float leg, float h, Mat m = Mat.Iron)
        {
            foreach (var x in new[] { x0 + .1f, x1 - .1f }) Post(Mat.Steel, x, .16f, y, y + leg, 1.4f, 0, .8f);
            Slab(Mat.Steel, x0, x1, y + leg + .12f, .12f, 0, 0, 1.1f, 1.6f); float b = y + leg + .12f;
            Box(m, x0, b, x0 + .1f, b + h, BlockFlags.Wet, 0, 1.0f); Box(m, x1 - .1f, b, x1, b + h, BlockFlags.Wet, 0, 1.0f);
            Box(m, x0 + .1f, b, x1 - .1f, b + h * .45f, BlockFlags.Wet, 0, 1.0f); Box(m, x0 + .1f, b + h * .45f, x1 - .1f, b + h * .9f, BlockFlags.Wet, 0, 1.0f);
        }
        /// Railings with a rail on top.
        public void Rail(float x0, float x1, float y, float h = .95f, Mat m = Mat.Iron)
        {
            int n = Math.Max(1, (int)MathF.Round((x1 - x0) / 1.6f)); float t = .07f;
            for (int i = 0; i <= n; i++) { float x = x0 + t / 2 + (x1 - x0 - t) * i / n; Box(m, x - t / 2, y, x + t / 2, y + h - t, 0, 0, 1.8f); }
            Slab(m, x0, x1, y + h, t, 0, 0, 1.8f, 2.2f);
        }

        // ---- finish
        public Blueprint Done(float width, float craneMin = -13f, float craneMax = float.NaN, float safety = 2.2f, float bond = 1f)
        {
            float top = 0; for (int i = 0; i < P.Blocks.Count; i++)
            {
                var b = P.Blocks[i]; float ey = MathF.Abs(MathF.Sin(b.La)) * b.Hx + MathF.Abs(MathF.Cos(b.La)) * b.Hy;
                if ((b.Flags & BlockFlags.Keep) == 0) top = MathF.Max(top, b.Ly + ey);
                b.Room = RoomOf(b); P.Blocks[i] = b;
            }
            P.Width = width; P.Height = top; P.CraneMinX = craneMin; P.CraneMaxX = float.IsNaN(craneMax) ? width + 9f : craneMax; P.SafetyFactor = safety; P.BondScale = bond;
            return P;
        }
        public Bld DoneBld(float width, float craneMin, float craneMax) { Done(width, craneMin, craneMax); return this; }
        int RoomOf(in Block b)
        {
            bool prop = b.Prop >= 0; float best = prop ? .01f : .02f; int bi = -1;
            for (int i = 0; i < P.Rooms.Count; i++)
            {
                var r = P.Rooms[i];
                if (prop) { if (b.Lx > r.X && b.Lx < r.X + r.W && b.Ly > r.Y && b.Ly < r.Y + r.H) return i; continue; }
                float dx = MathF.Max(MathF.Max(r.X - (b.Lx + b.Hx), b.Lx - b.Hx - (r.X + r.W)), 0), dy = MathF.Max(MathF.Max(r.Y - (b.Ly + b.Hy), b.Ly - b.Hy - (r.Y + r.H)), 0), d = MathF.Max(dx, dy);
                if (d < best) { best = d - .0005f; bi = i; }
            }
            return bi;
        }
    }
}
