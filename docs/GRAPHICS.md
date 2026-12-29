# Twelve techniques, on and off

Every pair below is the same frame of the running game, frozen, photographed twice: once with the technique switched off in the graphics lab, once with it on. Nothing was retouched. Small effects are shown as a crop of a 4K frame, because that is where they live.

You can do the same yourself: **Pause, Graphics lab**, in the browser or in any download. "Hold to look" hides the menu while you hold it.

The world is drawn by one lit shader ([DBFWorld.hlsl](../game/Assets/Gfx/World/DBFWorld.hlsl)) with 32 painted surfaces in texture arrays, plus a few of its own for ground, sea, air and dust ([Place](../game/Assets/Gfx/Place)). The switches are three global vectors, `_LabA`, `_LabB` and `_LabC`.

| | Off | On |
| --- | --- | --- |
| **1. Procedural noise**<br>Soot, damp, moss, rain streaks and wear are worked out from noise at the place where each brick stands, so no two walls repeat. The dust, the clouds and the patches in the road come from it too. | ![Procedural noise off](graphics/01-noise-off.jpg) | ![Procedural noise on](graphics/01-noise-on.jpg) |
| **2. Normal mapping**<br>Mortar joints, grain and chips catch the light on walls that are flat. The maps were made from modelled surfaces, not from photographs. | ![Normal mapping off](graphics/02-normal-off.jpg) | ![Normal mapping on](graphics/02-normal-on.jpg) |
| **3. Roughness map**<br>Wet cobbles shine, dry ones do not, and one roof can be both. Without it the whole street has the same dull skin. | ![Roughness map off](graphics/03-roughness-off.jpg) | ![Roughness map on](graphics/03-roughness-on.jpg) |
| **4. Ambient occlusion**<br>Three kinds together: measured with rays at every corner of every model, painted into the surfaces, and worked out on screen. It holds the dark under the eaves and behind the piano. | ![Ambient occlusion off](graphics/04-occlusion-off.jpg) | ![Ambient occlusion on](graphics/04-occlusion-on.jpg) |
| **5. Soft directional shadows**<br>Nine samples in a turning disc, wide enough to blur with distance. When you take out a wall the sun comes in through the hole. | ![Soft directional shadows off](graphics/05-shadows-off.jpg) | ![Soft directional shadows on](graphics/05-shadows-on.jpg) |
| **6. Subsurface scattering**<br>Leaves, curtains, washing and lampshades let light through and take on its colour. Look at the leaves against the sun. | ![Subsurface scattering off](graphics/06-subsurface-off.jpg) | ![Subsurface scattering on](graphics/06-subsurface-on.jpg) |
| **7. Planar reflection**<br>A second camera under the street draws the scene again, upside down. Puddles, wet road and sea read from it, and ripples bend it. | ![Planar reflection off](graphics/07-reflection-off.jpg) | ![Planar reflection on](graphics/07-reflection-on.jpg) |
| **8. Water caustics**<br>Threads of light thrown up by moving water. They crawl over the promenade in Saltby, and over any wall when you burst a water main. | ![Water caustics off](graphics/08-caustics-off.jpg) | ![Water caustics on](graphics/08-caustics-on.jpg) |
| **9. Fresnel rim light**<br>A thin edge of sky and sun where a surface turns away. It keeps the ball readable against dust. | ![Fresnel rim light off](graphics/09-fresnel-off.jpg) | ![Fresnel rim light on](graphics/09-fresnel-on.jpg) |
| **10. Volumetric fog**<br>Haze that thickens with distance and thins with height, with shafts marched through the shadow map, so dust shows where the sun comes in. | ![Volumetric fog off](graphics/10-fog-off.jpg) | ![Volumetric fog on](graphics/10-fog-on.jpg) |
| **11. Emissive bloom**<br>Lamps, neon and windows are brighter than white and spill a little past their edges. | ![Emissive bloom off](graphics/11-bloom-off.jpg) | ![Emissive bloom on](graphics/11-bloom-on.jpg) |
| **12. ACES filmic tone mapping**<br>The film curve. Bright sky keeps its colour, dark rooms keep their detail. | ![ACES filmic tone mapping off](graphics/12-aces-off.jpg) | ![ACES filmic tone mapping on](graphics/12-aces-on.jpg) |

## What each quality level does

| | Low | Medium | High | Ultra |
| --- | --- | --- | --- | --- |
| Picture size | 80 % | 100 % | 100 % | 100 % |
| Edge smoothing | none | 2x | 4x | 4x |
| Shadow map | 1024 | 2048 | 4096 | 4096 |
| Shadow samples on buildings | 5 | 8 | 16 | 24 |
| Street mirror | a third, no shadows in it | a third, no shadows in it | half | half |
| Light shafts | off | 14 steps at a third | 26 steps at half | 40 steps at half |
| Far blur, film grain | off | grain | both | both, finer |

"Auto" picks a level when the game starts. Every technique stays on at every level except the light shafts, which Low leaves out.
