// Draws every screen with a stand-in game and writes pictures, so the screens can be looked at without playing.
//   tools/lab.sh DBF.EditorTools.UiLab.Shots -uiOut <folder> [-uiOnly title,yard] [-uiSizes 360x800,844x390,1920x1080] [-uiText 1.5]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DBF.Game;
using DBF.Rules;
using DBF.Sim;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DBF.EditorTools
{
    /// Pictures and fonts for the screens: how they are imported.
    public sealed class UiImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/UI/")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.isReadable = false; bool tile = !assetPath.Contains("title"); t.mipmapEnabled = !tile && context.selectedBuildTarget != BuildTarget.WebGL; /* a browser cannot take a compressed picture of this size with mips, and would get seven megabytes instead of one */ t.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.filterMode = tile ? FilterMode.Bilinear : FilterMode.Trilinear; t.maxTextureSize = 2048; t.textureCompression = tile ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; if (!tile) { var w = t.GetPlatformTextureSettings("WebGL"); w.overridden = true; w.maxTextureSize = 2048; w.format = TextureImporterFormat.Automatic; w.textureCompression = TextureImporterCompression.Compressed; w.compressionQuality = 100; t.SetPlatformTextureSettings(w); }
        }
        void OnPreprocessAsset() { if (assetPath.StartsWith("Assets/UI/") && assetImporter is TrueTypeFontImporter f) { f.includeFontData = true; f.fontTextureCase = FontTextureCase.Dynamic; } }
    }

    public static class UiLab
    {
        static string Arg(string n, string d) { var a = LabServer.Args; int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }

        public static void Shots()
        {
            string dir = Arg("-uiOut", "../ui-shots"); Directory.CreateDirectory(dir); var only = Arg("-uiOnly", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); float text = float.Parse(Arg("-uiText", "1"), System.Globalization.CultureInfo.InvariantCulture); int made = 0;
            foreach (var sz in Arg("-uiSizes", "360x800,844x390,1920x1080").Split(','))
            {
                var wh = sz.Split('x').Select(int.Parse).ToArray(); float k = wh[0] >= 1200 ? 1 : 2, sc = wh[0] >= 1200 ? Mathf.Max(1, Mathf.Min(wh[1] / 860f, wh[0] / 1100f)) : 2; int w = Mathf.RoundToInt(wh[0] * k), h = Mathf.RoundToInt(wh[1] * k); var back = Backdrop(w, h);
                foreach (var shot in FakeGame.Shots)
                {
                    if (only.Length > 0 && !only.Contains(shot.name)) continue; GameObject go = null; RenderTexture rt = null;
                    try
                    {
                        var g = new FakeGame(); g.Settings.TextSize = text; shot.set(g); go = new GameObject("ui"); var s = go.AddComponent<Screens>(); s.LabW = w; s.LabH = h; s.LabScale = sc; s.StationScreen = x => Tags(x, w < h); s.WorldToView = p => new Vector2(.12f + p.x / 24f, .84f - p.y / 24f * w / h * .9f); s.Init(g); rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); rt.Create(); s.Panel.targetTexture = rt; s.Panel.clearColor = true; s.Panel.colorClearValue = Color.black; s.Rebuild(); var bg = new VisualElement { pickingMode = PickingMode.Ignore }; bg.Fill(); bg.style.backgroundImage = back; s.Root.Insert(0, bg);
                        Pump(); shot.act?.Invoke(g, s); if (bg.parent == null) s.Root.Insert(0, bg); float t = shot.at; for (float a = 0; a < t; a += .05f) { s.Tick(.05f); if (Mathf.FloorToInt(a * 4) != Mathf.FloorToInt((a + .05f) * 4)) Pump(); if (bg.parent == null) s.Root.Insert(0, bg); } Pump(); s.Tick(.001f); Pump(); Render();
                        var old = RenderTexture.active; RenderTexture.active = rt; var o = new Texture2D(w, h, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply(); RenderTexture.active = old; File.WriteAllBytes(Path.Combine(dir, shot.name + "_" + sz + ".png"), o.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(o); made++;
                    }
                    catch (Exception e) { Debug.LogError("UILAB " + shot.name + " " + sz + ": " + e); }
                    finally { if (go) UnityEngine.Object.DestroyImmediate(go); if (rt) rt.Release(); }
                }
            }
            Debug.Log("UILAB made " + made + " pictures");
        }
        static readonly Type U = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility"); const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static void Pump() => U.GetMethod("UpdatePanels", F, null, Type.EmptyTypes, null).Invoke(null, null);
        static void Render() { U.GetMethod("RepaintPanels", F)?.Invoke(null, new object[] { true }); U.GetMethod("RenderOffscreenPanels", F)?.Invoke(null, null); }
        static Vector2? Tags(Station s, bool tall) { var p = tall ? new[] { new Vector2(.3f, .22f), new Vector2(.72f, .27f), new Vector2(.28f, .36f), new Vector2(.7f, .43f), new Vector2(.25f, .5f), new Vector2(.72f, .57f) } : new[] { new Vector2(.2f, .5f), new Vector2(.34f, .34f), new Vector2(.47f, .56f), new Vector2(.58f, .26f), new Vector2(.72f, .46f), new Vector2(.87f, .36f) }; return p[(int)s]; }

        /// A street at tea time, near enough: the screens sit on a real picture in the game.
        static Texture2D Backdrop(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); var px = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float v = y / (float)h, u = x / (float)w; var c = Color.Lerp(new Color(.93f, .72f, .48f), new Color(.42f, .55f, .66f), Mathf.Clamp01((v - .25f) * 1.5f)); if (v < .17f) c = Color.Lerp(new Color(.16f, .14f, .13f), new Color(.34f, .27f, .22f), v / .17f); else { float bx = u * 9; int b = Mathf.FloorToInt(bx); float top = .3f + .16f * DBF.Game.Kit.Hash(b + 5); if (v < top) { float fx = bx - b, fy = (v - .17f) / .07f; bool win = fx > .2f && fx < .8f && Mathf.Repeat(fx * 3, 1) > .4f && Mathf.Repeat(fy, 1) > .45f; c = win ? new Color(.85f, .7f, .45f) : Color.Lerp(new Color(.42f, .24f, .19f), new Color(.52f, .36f, .28f), DBF.Game.Kit.Hash(b)); } }
                float n = (DBF.Game.Kit.Hash(x * 7 + y * 911) - .5f) * .03f; px[y * w + x] = new Color(c.r + n, c.g + n, c.b + n, 1);
            }
            t.SetPixels32(px); t.Apply(); return t;
        }
    }

    sealed class FakeGame : IGame, IRules, ISite
    {
        public static readonly (string name, Action<FakeGame> set, Action<FakeGame, Screens> act, float at)[] Shots =
        {
            ("title", g => { g.Phase = Phase.Title; g.S.Shifts = 0; g.S.MoneyEver = 0; g.S.JobsDone = 0; }, null, 2.2f), ("titlesave", g => g.Phase = Phase.Title, null, 2.6f),
            ("hudfirst", g => { g.S.Owned.Clear(); g.S.Money = 12; g.shift = .12f; g.spec = new CraneSpec(); }, null, 1f),
            ("hud", g => { g.shift = .62f; g.S.Today = Day.Wednesday; }, (g, s) => { s.Tick(.5f); g.Earn(124, new Vector2(9, 4), .1f); g.Earn(38, new Vector2(4, 7), 0); g.Earn(1840, new Vector2(7, 9), .8f); g.Fall(21); }, .5f),
            ("hudradio", g => { g.shift = .9f; g.S.Today = Day.Friday; g.Card = new StoryCard { Id = "m1", From = "Maureen", Text = "Halloran's, Maureen speaking. That's Friday nearly gone, love. If it's not down by six Mr Pell will be round with his clipboard, and I've only the two biscuits." }; }, null, 1f),
            ("dusk", g => g.Phase = Phase.Dusk, null, 9f), ("duskmiss", g => { g.Phase = Phase.Dusk; g.LastTally = new Tally { Rubble = 212, Total = 212, Tonnes = 8.4f, Lines = { ("Rubble, 8.4 tonnes", 212) } }; }, null, 6f),
            ("yard", g => g.Phase = Phase.Yard, null, 1.5f), ("bench", g => { g.Phase = Phase.Yard; g.AtStation = Station.Ball; }, null, 1.5f), ("benchowned", g => { g.Phase = Phase.Yard; g.AtStation = Station.Chain; }, null, 1.5f),
            ("shelf", g => g.Phase = Phase.Yard, (g, s) => { typeof(Screens).GetField("shelfOpen", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, true); s.Rebuild(); }, 1f),
            ("postcard", g => { g.Phase = Phase.Yard; g.S.AwayMoney = 1260; g.S.Town = 2; }, (g, s) => s.ShowPostcard("Quiet week. The council paid for the last of the skips, and somebody's put a bench where the chapel was.", "Take the money", "Buy the lads a drink"), 1f),
            ("dad", g => { g.Phase = Phase.Yard; g.Card = new StoryCard { Id = "d", From = "Dad", Text = "Your grandad did a chimney with one brick out and a cup of tea on the go. I'm not saying rush. I'm saying mind the tea." }; }, null, 1f),
            ("pell", g => { g.Phase = Phase.Yard; g.Card = new StoryCard { Id = "p", From = "Mr Pell", Text = "Further to my letter of the 4th. The bench outside number one is council property and is to be left standing. I have counted the slats." }; }, null, 1f),
            ("letter", g => { g.Phase = Phase.Yard; g.Card = new StoryCard { Id = "l", From = "Mrs Ottoway, Nether Wallop Lane", Text = "Dear Miss Halloran,\n\nThank you for the shed. You can see the hills from the kitchen now, which nobody had mentioned. The gnome was my husband's. Please keep him." }; }, null, 1f),
            ("kev", g => { g.Phase = Phase.Yard; g.Card = new StoryCard { Id = "k", From = "Kev", Text = "Barbara has moved the gloves again. I think she is building something." }; }, null, 1f),
            ("move", g => { g.Phase = Phase.Move; g.S.Melted.Add(Station.Boom); }, null, 1.2f), ("finale", g => { g.Phase = Phase.Finale; g.S.FinalePieces = 9; }, null, 1f), ("credits", g => g.Phase = Phase.Credits, null, 9f), ("creditsend", g => g.Phase = Phase.Credits, null, 45f),
            ("menu", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu(), .6f), ("sound", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu("sound"), .6f), ("comfort", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu("comfort"), .6f), ("controls", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu("controls"), .6f), ("save", g => g.Phase = Phase.Title, (g, s) => s.OpenMenu("save"), .6f), ("lab", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu("lab"), .6f), ("picture", g => g.Phase = Phase.Shift, (g, s) => s.OpenMenu("picture"), .6f),
        };

        public Phase Phase { get; set; } = Phase.Shift; public IRules Rules => this; public ISite Site => this; public Settings Settings { get; } = new Settings(); public float shift = .4f; public float ShiftTime => shift; public float Hour => 8 + shift * 9; public bool Paused { get; set; } public bool TouchDevice => false; public bool PadActive => false;
        public Tally LastTally { get; set; } = new Tally { Rubble = 1240, Combo = 310, OnTime = 600, Keep = 150, Keepsake = 80, Total = 2380, Tonnes = 46.2f, BiggestFall = 21, JobDone = true, OnTimeDone = true, KeptIt = true, KeepsakeFound = "rocking_horse", Lines = { ("Rubble, 46 tonnes", 1240), ("Big falls", 310), ("Down before Friday", 600), ("The bench, unharmed", 150), ("Found a rocking horse", 80) } };
        public string DayNote => "Drizzle on the slates"; public string DayHelp => "Everything outside is a little softer today."; public StoryCard Card { get; set; } public bool ActionHeld { get; set; } public Station? AtStation { get; set; } public bool DynamiteArmed { get; private set; }
        public void Start_() { } public void EndShift() { } public void NextShift() { } public void GoTo(Station? s) => AtStation = s; public bool Buy(string id) => false; public void Toggle(string id) { } public void Refund(string id) { } public void Move(Station m) { } public void TakeAway(bool a) { } public void DismissCard() => Card = null; public void Thump() { } public void LightFuse() { } public void ArmDynamite(bool on) => DynamiteArmed = on; public string ExportSave() => "DBF1:abc"; public bool ImportSave(string t) => false; public void ResetSave() { } public void ApplySettings() { }
#pragma warning disable 67
        public event Action<Phase> PhaseChanged; public event Action<double, Vector2, float> Earned; public event Action<StoryCard> CardShown; public event Action<string> Toast; public event Action<UpgradeDef> Bought; public event Action<SimEvent> SimEvent; public event Action<float> FallEnded;
#pragma warning restore 67
        public void Earn(double a, Vector2 p, float s) => Earned?.Invoke(a, p, s); public void Fall(float t) => FallEnded?.Invoke(t);

        // rules
        public GameState S { get; } = new GameState { Money = 1284, MoneyEver = 9200, Shifts = 6, JobsDone = 5, JobsOnTime = 4, Town = 1, Today = Day.Tuesday, JobDown = .34f, TonnesEver = 812, BiggestFall = 38, Owned = { "winch", "slip", "bar", "thumper" }, Keepsakes = { "gnome", "teapot", "birdcage", "gramophone", "piano" }, KeptThings = { "shed", "end" } };
        static UpgradeDef U(string id, string n, string l, Station s, double c, string ex = "", bool verb = false) => new UpgradeDef { Id = id, Name = n, Line = l, Station = s, Cost = c, Excludes = ex, ChangesVerb = verb };
        public IReadOnlyList<UpgradeDef> Upgrades { get; } = new[] { U("ball2", "The Two-Tonner", "Heavier, and it knows it. Slower to start, much slower to stop.", Station.Ball, 420), U("spikes", "Spikes", "Bites in. Cracks run further from where you hit.", Station.Ball, 900, "bell", true), U("bell", "The Bell", "Rings when it lands. Everything nearby loosens.", Station.Ball, 900, "spikes", true), U("piano", "The Piano", "Somebody was throwing it out.", Station.Ball, 6400), U("winch", "The Winch", "Pointer up, ball up. Pointer down, ball down.", Station.Chain, 120, "", true), U("slip", "Slip Hook", "Hold to let go. Reel it in when you've finished admiring it.", Station.Chain, 260, "", true), U("bar", "The Bar", "A straight steel rod. No slack, no surprises.", Station.Chain, 700, "bungee", true), U("bungee", "The Bungee", "It comes back. You may not want it to.", Station.Chain, 700, "bar", true), U("saw", "Saw Chain", "Drag it across a wall and see.", Station.Chain, 2200), U("engine2", "Bigger Engine", "Turns round quicker.", Station.Engine, 300), U("thumper", "The Thumper", "Hits the ground. The ground tells the building.", Station.Crew, 500, "", true), U("sort", "Two Skips", "Brick in one, everything else in the other.", Station.Sorting, 200) };
        static readonly string[] K = { "gnome", "teapot", "birdcage", "gramophone", "piano", "grandfather_clock", "trophy", "sewing_machine", "jukebox" };
        public IReadOnlyList<JobDef> Jobs { get; } = Enumerable.Range(0, 9).Select(i => new JobDef { Id = i == 0 ? "shed" : i == 4 ? "end" : "j" + i, Name = new[] { "The Garden Shed", "The Greenhouse", "The Outside Privy", "The Double Garage", "Number One, End House", "The Corner Shop", "Two Up, Two Down", "The Chapel Hall", "The Whole Row" }[i], Address = i < 4 ? "Allotment Path" : "1 Tanner's Row", Client = "Council", Brief = "Two floors, one chimney, nobody home.\nMind the bench. It's older than you.", Town = i < 4 ? 0 : 1, Keepsake = K[i], KeepNote = "The bench", Pay = 600, Rate = 25 }).ToArray();
        public IReadOnlyList<TownDef> Towns { get; } = new[] { new TownDef { Name = "Nether Wallop Lane", Line = "Sheds, mostly." }, new TownDef { Name = "Tanner's Row", Line = "One long terrace and a lot of chimneys." }, new TownDef { Name = "Saltby-on-Sea", Line = "Bring a coat. It was lovely once." }, new TownDef { Name = "Cold Ash Works", Line = "You can see it from everywhere." }, new TownDef { Name = "The City", Line = "They want it quick." } };
        public IReadOnlyList<MeltDef> Melts { get; } = new[] { new MeltDef { Part = Station.Ball, Name = "The Ball", Line = "Every ball starts spiked, and one size up." }, new MeltDef { Part = Station.Chain, Name = "The Chain", Line = "Never goes slack. The winch comes with it." }, new MeltDef { Part = Station.Engine, Name = "The Engine", Line = "The flywheel is always on." }, new MeltDef { Part = Station.Boom, Name = "The Boom", Line = "Starts tall." }, new MeltDef { Part = Station.Crew, Name = "The Hut", Line = "Kev is good at it now." } };
        public JobDef CurrentJob => Jobs[4]; public CraneSpec spec = new CraneSpec { CanSlip = true, Thumper = true, Dynamite = 3, Goose = true, Winch = true }; CraneSpec IRules.Crane() => spec; public float ShiftSeconds => 70; public bool Has(string id) => S.Owned.Contains(id); public bool Active(string id) => Has(id) && !S.Off.Contains(id); public bool CanSee(UpgradeDef u) => true; public bool CanBuy(UpgradeDef u) => S.Money >= u.Cost && !Has(u.Id); bool IRules.Buy(string id) => false; void IRules.Toggle(string id) { } void IRules.Refund(string id) { }
        public void BeginShift() { } public double OnEvent(in SimEvent e, ISite s) => 0; public double ComboNow => 1; Tally IRules.EndShift(ISite s) => LastTally; public bool CanMove => false; void IRules.Move(Station m) { } public (string text, string choiceA, string choiceB) Away(long now) => ("", "", ""); double IRules.TakeAway(bool a) => 0; public StoryCard NextStory(string m) => null; public int FinaleTotal => 24; public FinalePiece FinaleNext => new FinalePiece { Name = "The Gable End", Line = "Brick side out. Chimney goes on after dinner." }; public void FinalePlaced() { } public string Serialize() => ""; public bool Deserialize(string t) => false;

        // a two up, two down, half gone
        Block[] blocks; Body[] bodies = { new Body { InvMass = 0, Alive = true }, new Body { InvMass = 1, Alive = true } }; public Block[] Blocks { get { if (blocks == null) Make(); return blocks; } } public int BlockCount => Blocks.Length;
        void Make() { var l = new List<Block>(); for (int y = 0; y < 14; y++) for (int x = 0; x < 16; x++) { bool win = y % 6 >= 2 && y % 6 <= 4 && (x == 3 || x == 4 || x == 11 || x == 12); if (x > 0 && x < 15 && y % 6 != 0 && x != 7 && x != 8 && !win) { } bool gone = x + y * .8f > 15.5f + 2 * DBF.Game.Kit.Hash(x * 7 + y); l.Add(new Block { Mat = win ? Mat.Glass : Mat.Brick, Prop = -1, Hx = .3f, Hy = .25f, RestX = x * .6f + .3f, RestY = y * .5f + .25f, Body = gone ? 1 : 0 }); } for (int i = 0; i < 9; i++) l.Add(new Block { Mat = Mat.Tile, Prop = -1, Hx = (9 - i) * .5f, Hy = .15f, RestX = 4.8f, RestY = 7.15f + i * .3f, Body = i > 2 ? 1 : 0 }); l.Add(new Block { Mat = Mat.Prop, Prop = 48, Flags = BlockFlags.Keep, Hx = .8f, Hy = .42f, RestX = 13, RestY = .42f, Body = 0 }); blocks = l.ToArray(); }
        public Body[] Bodies => bodies; public int BodyCount => 2; public Room[] Rooms => new Room[0]; public int RoomCount => 0; public Pipe[] Pipes => new Pipe[0]; public List<SimEvent> Events { get; } = new List<SimEvent>(); public void ClearEvents() { } public float TipX => 0; public float TipY => 8; public float TipVx => 0; public int BallCount => 1; public void BallPose(int i, out float x, out float y, out float a, out float r) { x = 0; y = 4; a = 0; r = .5f; } public float ChainLength => 4; public bool ChainSlack => false; public bool Slipped => false; public float Rhythm => 0; public int DynamiteLeft => 3; public IReadOnlyList<DynStick> Sticks { get; } = new List<DynStick> { new DynStick() }; public void GoosePose(out bool p, out float x, out float y, out bool c, out float f) { p = false; x = y = f = 0; c = false; } public float TotalMass => 60; public float DownMass => 32; public float Down => .53f; public bool IsDown => false; public bool KeepIntact => true; public float FallingMass => 0; CraneSpec ISite.Crane { get => spec; set { } } public void Step(in CraneInput i) { } public void WorldPose(int b, out float x, out float y, out float a) { x = Blocks[b].RestX; y = Blocks[b].RestY; a = 0; } public float PileHeight(float x) => 0; public float[] ClearRubble() => new float[11]; public byte[] Save() => new byte[0]; public void Load(byte[] d) { } public int ActiveBodies => 0;
    }
}
