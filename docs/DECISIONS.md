# Decisions

- 2D physics, 2.5D picture. The simulation knows only X and Y. Rendering real depth (instead of flat sprites with normal maps) gives true sun shadows, reflections, ambient occlusion and light through rooms from the same light, and every piece still comes from bloodshot.
- Own rigid-body and structure solver in plain C# instead of Unity's 2D physics: the same code runs in the game, in the tests and in the balance bot, gives the same result everywhere, and joints can carry load.
- The working day is the run timer, shown by the sun. Nothing is lost when it ends.
- One currency. Keepsakes are things, not numbers.

## 29 December, on the Mac
- **Buildings hold up.** The bot measured half an hour of game, because a swinging ball carries more energy than any wall can take. What carries load now has a grade: weak things still burst at the first touch, a pier takes several good swings, a lazy one only bruises it. The length comes from reading the building again after every fall, not from prices.
- **The towns are set with models.** Every layer behind the building has two to four variants that take turns, starting with a different one on each job. Grass, wires, hills on the horizon and bunting are still made by the game, since they bend, sag and fill the view.
- **The sun always casts shadows, lamps never do.** The shaders say so instead of asking, which leaves a sixth of the variants to build. The shadow switch in the graphics lab is a number in the shader.
- **The yard got wider**: 41 m, so the long shelf of kept things stands in the row between the crew hut and the sorting shed and can be seen from the gate.
- **The packed models and surfaces are not in git.** They are made from `models/out` by the setup step in a minute; the scene and the render settings are in git so the project opens ready to play.
- **A joint that is about to give uses up a "bite" first.** Each building has its own number of good swings (`Hits`) and its own bite (`Blueprints.Tune`), fitted by a bot that plays the real simulation. Tools are paid in good swings too, so a stick of dynamite is worth a few swings and not a building.
- **A building that outlasts its week gets tired** and gives up sooner. Nobody can get stuck.
- **A ball that jams on a wall top works itself free.** That was most of what looked like an impossible week.
- **About every second shift has a condition** (wind, frost, a half day, a wedding), shown a day ahead in the yard, so the same building is read twice.
- **The sea lights the front.** Caustics lie on everything along the promenade in daylight, not only round a burst pipe.
- **Trees keep their faces to the street.** Their leaves are only modelled on the side that is seen.
- **The browser gets lighter music and coarser surface masks** than the downloads, and models are stored so that zip can halve them. The first download matters more there.
- **1.0.1: the browser starts with one town's music.** The other towns' music and air come two seconds after the start, in a file of their own. If it never arrives the game plays on without them.
- **Two sets of textures for the browser**, one for computers and one for phones. The page picks. The wrong set still works, but takes about twice the memory.
- **Cooling towers are bare concrete inside.** No skirting boards, no rugs.
- **1.0.2: nothing but the browser can reach the network.** The code that fetches the later music is compiled for the web only, because Android asks for internet access as soon as such code exists anywhere.
- **A cooling tower is open to the sky.** Closed rooms keep out four fifths of the sky's light, the tower only a quarter.
