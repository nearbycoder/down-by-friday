# Decisions

- 2D physics, 2.5D picture. The simulation knows only X and Y. Rendering real depth (instead of flat sprites with normal maps) gives true sun shadows, reflections, ambient occlusion and light through rooms from the same light, and every piece still comes from bloodshot.
- Own rigid-body and structure solver in plain C# instead of Unity's 2D physics: the same code runs in the game, in the tests and in the balance bot, gives the same result everywhere, and joints can carry load.
- The working day is the run timer, shown by the sun. Nothing is lost when it ends.
- One currency. Keepsakes are things, not numbers.
