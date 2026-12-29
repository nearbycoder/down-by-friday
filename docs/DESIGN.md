# Down by Friday: design

**The building has to be down by Friday. You have one crane and a very heavy ball.**
Halloran & Daughter, Demolition. You are the daughter. The voice is short, dry, warm, specific. British spelling. No exclamation marks from the narrator.

## View
Physics is strictly 2D and side-on. The picture has real depth: every piece is a thick object about 4 m deep (z -2..+2), seen by a long lens (about 22 degrees) from the street, as an architect's cutaway: the front wall is off, rooms are lit, wallpaper, pianos and bathtubs on show. Late sun, dust, puddles.
World: X right, Y up, ground Y = 0, metres. In Unity the camera is at negative Z looking along +Z. The building stands on x = 0..Width. The crane is a crawler crane in the street with a lattice boom: the boom tip is above the ball, the cab stands about 8 m to the left of the tip and nearer the camera.

## The verb
Move the pointer (or drag a finger, or A/D, or the stick): the crane follows with weight and the ball swings from its chain. Rock it in time and the swing grows. That is all there is on day one. The first shed falls to one good swing.
Later: Winch (pointer height sets chain length), Slip (hold to let the ball fly, reel it in), Thumper, dynamite with a fuse, second ball, a chain that saws, a rigid bar or a bungee, piano, bell, furnace ball, magnet ball, the goose.

## Collapse
A building is boxes joined by bonds. Bonds carry real load (a weld-graph solver, warm started, sweeping from the top down, so load moves over a few ticks and there is a natural pause before a fall). Each bond's strength is set from the load it carries in the untouched building times a safety factor, so everything stands until you change it. Overloaded bonds creak, shed dust, then go. What is no longer tied to the ground becomes one falling body and breaks again where it lands. Settled rubble goes to sleep and is baked into the pile.

## The week
Each job is one building and one week. A shift is one day: the sun crossing the sky is the clock, about 70 s. At dusk the takings are counted, then you are in the yard to spend them, then it is the next day. The building and its damage stay as you left them; overnight the skips take the rubble. Down before Friday night pays the bonus. Missing Friday takes nothing away: it changes Monday (the council sends a second pair of hands, the scouts turn up to watch, a storm loosens the roof...), and the job goes on as overtime until it is down.
On every site one marked thing is to be left standing (bench, tree, cat's window). Keeping it pays and is remembered at the end. Every building hides one keepsake; it always turns up and goes on the shelf in the yard.

## Five towns and a yard
0. **Nether Wallop Lane** (sheds and back gardens, morning gold, allotments): the garden shed, the greenhouse, the outside privy and coal store, the double garage.
1. **Tanner's Row** (a brick terrace, wet slate, puddles after rain, chimneys): number 1 end house, the corner shop, two up two down pair, the chapel hall, the whole row.
2. **Saltby-on-Sea** (faded seaside, turquoise and cream, sea behind, sea mist, bulbs): the ice cream kiosk, the penny arcade, the boarding house, the lido, the Grand Hotel.
3. **Cold Ash Works** (power station, orange haze, sodium lamps, frost): the gatehouse, the brick chimney, the coal bunker, the turbine hall, the cooling tower.
4. **The City** (glass, storm light, night shifts, neon): the car park, the bank, the office block, the hotel sign building, **Meridian Tower**, a hundred storeys that takes all week: each day you work on a different height of it (crane goes up with you), Friday it all comes down at once.
5. **The yard**. The last job is your own yard. Every tool you own works at once. Then the hook goes on instead of the ball and you use everything you kept to put one thing up: a house, piece by piece, with the bench, the tree and the cat's window. The card says: *It has to be up by Friday.* Then credits. Then Overtime: endless buildings, no story, bigger every time.

Moving to a new town is the prestige. The old crane is scrapped except one part of your choice, which is melted into the new one and changes a rule for good (melted ball: every ball starts spiked and one size up; chain: never goes slack and starts with the winch; engine: the flywheel is always on; boom: starts tall; crew hut: Kev is good at it; sorting: the skips pay double). Money is re-based, stations go back to a head start (the first tier of everything you had is free). The old town keeps sending money: that is the time-away income, and comes back as a postcard with a choice.

## Money
Rubble pays by the tonne the moment it comes loose, merged into one popup per fall. One fall that brings down a lot pays more (the combo, "Timber"). Materials have prices; Sorting raises them. No other currency. Upgrades cost money only. First upgrade affordable within 30 s of play.

## The yard
A real place at dusk: the crane parked, a rack of balls, the chain spool, the engine on blocks, boom sections, the crew hut with a light on and Barbara the goose outside, the sorting shed with skips, and the shelf of keepsakes. You tap a station; the camera goes to it; two or three things are for sale there. What you buy is on the crane when you drive out.

People: Maureen (your aunt, on the radio, runs the office), Kev (apprentice), Barbara (goose), Mr Pell (council, worries), Dad (retired, writes on the backs of betting slips). Kev and Maureen are never seen, only heard in text; hi-vis jackets, a mug and a radio stand for them.

## Look
Colour script: 0 honey morning and green; 1 slate blue and wet brick with warm windows; 2 cream, turquoise, coral, sea mist; 3 rust orange haze and black steel, frost; 4 storm violet, sodium and neon; yard: dusk teal with one warm lamp; finale: the clearest evening of the year.
All twelve techniques, with on/off proof, in `docs/GRAPHICS.md`.

## One shader, one set of surfaces
Every solid thing is drawn by one lit shader with texture arrays baked in bloodshot. A model says what each part is made of by **glTF material name = layer name** and gives its colour in `baseColorFactor` (multiplies the layer), glow in `emissiveFactor`. Mapping is triplanar from rest position, so models need no UVs. Layers, in order:

`brick_red brick_stock brick_white plaster timber_raw timber_varnish timber_paint concrete concrete_wet steel_paint steel_rust steel_bare iron_cast brass slate tile_clay stone marble enamel glass fabric leather rubber paper wall_floral wall_stripe wall_damask wall_nursery wall_tile asphalt earth foliage`

(32 layers, index = order.) Tiles are 512x512 and cover 1.5 m (wallpaper and wall_tile 1.2 m; asphalt, earth, foliage 2 m). Files: `models/out/tex/<layer>_albedo.png` (sRGB), `<layer>_normal.png` (OpenGL, +Y up), `<layer>_mask.png` (R roughness, G AO, B height, A metal or translucency). Albedo is near neutral for tintable layers (steel_paint, timber_paint, plaster, fabric, enamel, rubber, paper, leather).

## Models
`models/out/<name>.glb`, metres, Y up, front facing glTF +Z (that is towards the player). Origin at the centre of the box for everything in `Props`, else as stated. The importer flips Z. Budgets: prop 300 to 2,500 triangles, crane parts up to 12,000 each, backdrops up to 6,000 each.

## Code
- `game/Assets/Sim` (assembly DBF.Sim, no engine references): physics, structure, blueprints. Contract in `Contract.cs`.
- `game/Assets/Rules` (DBF.Rules, no engine references): money, upgrades, jobs, story, save. Contract in `Contract.cs`.
- `game/Assets/Gfx`: shaders and render features. `game/Assets/Game`: the Unity side. `game/Assets/UI`: UI Toolkit.
- `headless/`: dotnet projects that compile Sim and Rules straight from the folders above: tests, the balance bot, a picture dump of any site.
