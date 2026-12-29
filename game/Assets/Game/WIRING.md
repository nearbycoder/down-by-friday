# How Game.cs calls each part (exact members it expects)

`Game/Game.cs` is the integrator. It compiles only when every part has these members. Namespace DBF.Game unless said.

- **GameRules** (DBF.Rules) besides IRules: `float CraneLift`, `bool InFinale` (the yard has been knocked down and the last building is not finished), `string FoundLine(short prop)` (one dry line when a keepsake or anything turns up), `void StartOvertime()` (after the credits, and to go one level up; sets OvertimeLevel >= 1).
- **Site** (DBF.Sim): `Blueprint Plan`.
- **WorldMaterial** (Gfx/World): `static Material Model` (for meshes from `Models.Get`), instancing on. Tint and dye are sRGB in the vertex data, see Models.cs.
- **SiteView**: `Bind(ISite)`, `Before()` just before each sim step (remember the old poses), `Draw(float alpha)` once a frame.
- **Daylight**: `Set(float hour, int town, byte weather)`, `SetYard(float hour)`, `SetFinale(float done01)`.
- **Place**: `Build(int town, JobDef job, float width)`, `Tick(float dt, ISite site, Camera cam)`.
- **Fx**: `On(in SimEvent e)`, `Tick(float dt, Camera cam)`, `Clear()`, `int Quality` 0..3, `bool LowFlashes`.
- **YardPlace**: `Build(Game game)`, `Refresh()` (after a purchase: show what is owned, keepsakes on the shelf), `Vector3 StationCam(Station? s)`, `Vector3 StationLook(Station? s)`, `Tick(float dt, Camera cam)`.
- **FinalePlace**: `Build(Game game)` (also shows the pieces already placed: `game.Rules.S.FinalePieces`), `Placed(FinalePiece p)`, `Tick(float dt, Camera cam, FinalePiece next, float x, float v, float hold01)` (the piece hangs from the hook at x, swings with v; hold01 1 = lowered into place), `Vector3 Eye(float aspect)`, `Vector3 Look`.
- **Screens**: `Init(IGame)`, `bool Over(Vector2 screenPoint)` (bottom-left origin pixels: is there a button or panel there), `bool WantsInput` (a panel that needs the pointer is open). The game object is `Game.I`; extra calls: `Game.I.SendGoose()`, `Game.I.FinishCredits()`.
- **Sound**: `Init(IGame)`; crane and ball speed from `Game.I.Site`.
- **Money.Text(double)** formats money.
- For the autopilot (Game/Pilot.cs): **Screens** `void Open(string name)` ("settings", "lab", "pause", "credits", "shelf", "controls", "" closes), `bool Visible {get;set;}` (hide everything for clean pictures); **GameRules** `void JumpTo(string jobIdOrFinale)` (a plausible state with money and upgrades for that point of the game).
