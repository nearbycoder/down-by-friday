# Trailer, 35 seconds

Cut to `mus_row` (84 beats a minute, four to the bar, one bar = 2.857 s). Twelve bars and a tail. The music comes in layers, as it does in the game: the bed alone, the rhythm on the first hit, the tune when the terrace starts to go. Everything on screen is the game. No speech.

Film at 1920x1080, 60 frames a second, interface hidden except where it says so. Put the clips in `scratch/captures/trailer/`, each at least a second longer than its slot. The moment in bold must fall on the **in** time given (seconds from the start of the clip); change the number in the table in `cut.sh` if yours falls somewhere else.

| Bar | Time | Clip | Picture | Card | Sound |
| --- | --- | --- | --- | --- | --- |
| 1 | 0.0 | `01-shed.mp4` | Nether Wallop Lane, honey light. A small shed. The ball hangs still in front of it, then the crane creeps left and it starts to lag. | You have one crane | Bed only. Engine idling |
| 2 | 2.9 | `02-swing.mp4` | Same view, closer. The ball swings away from us, reaches the top, hangs there. | And a very heavy ball | Chain |
| 3 | 5.7 | `03-hit.mp4` | **It goes through the shed wall on the first beat.** The shed thinks about it, then folds. | | Hit. Rhythm starts |
| 4 | 8.6 | `04-row.mp4` | Tanner's Row after rain, the whole terrace cut open: wallpaper, lamps, a piano upstairs, all of it again in the puddle. | Take out the right wall | |
| 5 | 11.4 | `05-wall.mp4` | **The ball takes the lower wall.** Cracks, dust from the joints, creaking. The camera does not move. | Then wait | Hit, then creaks |
| 6 | 14.3 | `06-fall.mp4` | **The house comes down in one piece and breaks where it lands.** The piano goes last. | | Fall. Tune starts |
| 7 | 17.1 | `07-yard.mp4` | The yard at dusk. One warm lamp. Something heavy is bolted on. | Spend it in the yard | Ratchet |
| 8 | 20.0 | `08-sea.mp4` | Saltby-on-Sea. Piano on the chain, **through the front of the boarding house.** Half a bar. | | Piano |
| 8.5 | 21.4 | `09-goose.mp4` | Barbara, walking away from something falling down. Half a bar. | This is Barbara | Honk |
| 9 | 22.9 | `10-works.mp4` | Cold Ash Works, frost and orange haze. **Dynamite at the foot of the chimney.** Half a bar. | | Boom |
| 9.5 | 24.3 | `11-tower.mp4` | The cooling tower starts to fold. Half a bar. | | |
| 10 | 25.7 | `12-city.mp4` | The City, storm light. Up the face of Meridian Tower to the crane at the top. | And they get taller | |
| 11 | 28.6 | `13-pause.mp4` | One hit, seen from far off. The tower stands. Music drops to the bed. Nothing moves but dust. | Friday (painted plate) | Creak |
| 12 | 31.4 | `14-end.mp4` | Late sun over a cleared site, the ball swinging to a stop. Not the ending of the game. | Down by Friday, Play it free, the address | Kettle, tail to 35.5 |

Shot 13 stops before the tower falls, on purpose. The last job, the yard coming down and what is built afterwards are not in the trailer and not on the website.

```sh
trailer/cut.sh            # needs all fourteen clips; says which are missing
trailer/cut.sh --draft    # a grey slate stands in for missing clips, to check the timing
site/build_media.sh       # then puts it on the website
```
