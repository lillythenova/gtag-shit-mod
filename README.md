# GTag Shit Mod

A BepInEx 5 mod for Gorilla Tag.

## Latest release

**v1.0.0** — GTag Shit Mod release with updated VR bucket controls, multiplayer sync fixes, and a clean native UI. Download `GTagShitMod.dll` from [Releases](../../releases).

## Features

- Place, save, and load buckets.
- Scoop, throw, and stack objects with physics.
- Leave stains and smears on surfaces and players.
- Clean dirty hands by licking or wiping.
- Sync mod activity in Utilla modded lobbies.
- Open the mod menu with **F8** or **Insert**.

## Install

1. Install BepInEx 5 and Utilla for Gorilla Tag.
2. Download `GTagShitMod.dll` from [Releases](../../releases).
3. Put the DLL in `Gorilla Tag/BepInEx/plugins/`.
4. Start the game.

## Controls

| Action | VR | Desktop |
|---|---|---|
| Open menu | — | F8 / Insert |
| Toggle placement | B + Y | P |
| Place bucket | Right Trigger + A | F9 |
| Delete bucket / undo | Left Trigger + X | Backspace / Delete |
| Rotate / resize preview | Left Grip + Left Stick | Q / E and [ / ] |
| Scoop / throw | Grip | — |
| Clean hands | Bring hands to mouth | Hold L |

## Build

Building requires a local Gorilla Tag installation with BepInEx and Utilla installed.

```bash
./build.sh
```

If the game is installed somewhere else:

```bash
GORILLA_TAG_DIR="/path/to/Gorilla Tag" ./build.sh
```

The script writes the compiled DLL to `bin/Release/GTagShitMod.dll` and copies it into the game's BepInEx plugins folder.

## License

MIT. See [LICENSE](LICENSE).
