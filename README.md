# Down by Friday

![A crane, a wrecking ball and a brick building with its front wall off, in late sun](docs/cover.jpg)

The building has to be down by Friday. You have one crane and a very heavy ball.

**[Play it in your browser](https://nearbycoder.github.io/down-by-friday/play/)** · **[Website and trailer](https://nearbycoder.github.io/down-by-friday/)** · **[Downloads](https://github.com/nearbycoder/down-by-friday/releases/latest)**

You are the daughter in Halloran & Daughter, Demolition. Swing the ball, take out the right wall, and the rest does itself. Every wall, floor and joint in a building carries a real load, so each one has to be read before it is hit. Rubble pays by the tonne. The money goes on the crane, the crew and one goose. There are five towns, one yard and an ending.

Miss Friday and nothing is taken away. It only changes Monday.

## Download

| | File | For |
| --- | --- | --- |
| Windows | [down-by-friday-1.0.1-windows.zip](https://github.com/nearbycoder/down-by-friday/releases/download/v1.0.1/down-by-friday-1.0.1-windows.zip) | Windows 10 or 11, 64-bit |
| Mac | [down-by-friday-1.0.1-mac.zip](https://github.com/nearbycoder/down-by-friday/releases/download/v1.0.1/down-by-friday-1.0.1-mac.zip) | Apple silicon, M1 or newer |
| Linux | [down-by-friday-1.0.1-linux.zip](https://github.com/nearbycoder/down-by-friday/releases/download/v1.0.1/down-by-friday-1.0.1-linux.zip) | 64-bit x86 |
| Android | [down-by-friday-1.0.1-android.apk](https://github.com/nearbycoder/down-by-friday/releases/download/v1.0.1/down-by-friday-1.0.1-android.apk) | 64-bit phones and tablets |

It is free, with no account, adverts or purchases. None of the files has a paid certificate, so Windows, macOS and Android warn you the first time. The README in each zip says what to click, and so does [the website](https://nearbycoder.github.io/down-by-friday/#dockets). `SHA256SUMS.txt` in the release has the checksums. On an iPhone or iPad, play it in the browser.

## Controls

| | Mouse | Keyboard | Gamepad | Touch |
| --- | --- | --- | --- | --- |
| Move the crane, swing the ball | Move | A and D, or left and right | Left stick | Drag |
| Winch, once you have one | Pointer height | W and S, or up and down | Right stick | Drag up and down |
| Let the ball go, once you can | Hold | Hold Space | Hold the bottom button | Hold the button on screen |

Everything else is introduced when you buy it. The full list, for whatever you are holding, is in the pause menu.

## How it is made

- **Unity 7000.0.0b2** with the Universal Render Pipeline and UI Toolkit.
- **Its own physics and structure solver** in plain C# ([`game/Assets/Sim`](game/Assets/Sim)), with no Unity types in it. Buildings are boxes joined by bonds, and the bonds carry load. Take one away and its load moves to its neighbours, which is where the pause before a fall comes from. The physics is flat. The picture is not.
- **The rules** (money, upgrades, the calendar, the story, the save) are plain C# too ([`game/Assets/Rules`](game/Assets/Rules)), so the same code runs in the game, in the tests and in the bot that checks the balance.
- **Every 3D model and surface** is written as text in [`models`](models) and built with [bloodshot](https://github.com/anomalyco/bloodshot).
- **Music and sound** are synthesised by the Python in [`audio`](audio).
- **Twelve graphics techniques**, each with a switch in the game's settings. The proof is in [`docs/GRAPHICS.md`](docs/GRAPHICS.md), on and off; the design is in [`docs/DESIGN.md`](docs/DESIGN.md).

## Building it

You need Unity 7000.0.0b2 with the modules for the platforms you want. Open the `game` folder in the editor and press Play, or from a shell:

```sh
tools/build.sh linux              # or windows, mac, web, android
tools/release.sh                  # every platform, packed into dist/
```

The rules and the simulation build and test without Unity, with a .NET 10 SDK. `tools/dotnet.sh` finds one:

```sh
tools/dotnet.sh build headless/lib -c Release
```

The website is plain HTML in [`site`](site). `site/build_media.sh` turns captures into its pictures and films, and `node site/check.mjs` opens it in headless Chrome at four sizes and looks for faults. The trailer is cut by [`trailer/cut.sh`](trailer/cut.sh) from the list in [`trailer/shots.md`](trailer/shots.md).

## Licence

[MIT](LICENSE). Fonts and tools are listed in [CREDITS.md](CREDITS.md).
