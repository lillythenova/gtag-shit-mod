# GTag Shit Mod

A BepInEx 5 mod for Gorilla Tag that lets you place buckets of shit around the map, scoop handfuls directly in VR, throw floppy physics-driven shit at surfaces and players, smear it across walls or faces, pile it up, and lick your dirty hands clean.

## Features

- **Bucket Placement & Persistence**
  - Curved VR placement laser with a full-bucket hologram, rotating floor footprint reticle, drop-in bounce animation, and automatic save/load (`BepInEx/config/ShitBucketMod_Buckets.txt`).
- **VR Hand Grabbing & Floppy Physics**
  - Scoop directly from any bucket (or pile) into your gorilla fist with soft-body flop physics, velocity-based throwing, and snowball pickup blocking while holding shit.
- **Dirty Hands, Smearing & Piling**
  - Touching buckets, stains, or wiping messes coats your gorilla hands in a skin-tight cutout texture.
  - Smear soft 3D shit streaks onto walls, floors, and other players' faces/bodies — smears stay until physically rubbed away or wiped clean.
  - Stacking throws on the same spot grows a grounded conical poop pile.
- **Licking & Wiping**
  - Bring dirty hands or held shit to your mouth to lick them clean (clean hands are ignored), or wipe stains directly with your hand (getting your hand dirty in the process).
- **20 Embedded Foley SFX**
  - All sound effects are embedded directly inside `ShitBucketMod.dll` (no extra audio folders required).
- **Ban-Safe Modded Lobby Sync**
  - Syncs placed buckets, throws, held shit, stains, smears, hand dirt, and licks with other mod users in **Utilla modded lobbies only** (0 packets ever sent in vanilla/public rooms; never touches Gorilla Tag RPCs or Photon CustomProperties).
- **Clean Mod Panel (`F8` / `Insert`)**
  - Compact draggable mod menu for placement, bucket size, saved buckets, and settings.

## Installation

1. Install **BepInEx 5** and **Utilla** for Gorilla Tag.
2. Download `ShitBucketMod.dll` from the latest [Releases](../../releases) page (or a GitHub Actions build artifact).
3. Drop `ShitBucketMod.dll` into `Gorilla Tag/BepInEx/plugins/`.
4. Launch Gorilla Tag.

## Controls

| Action | VR | Desktop |
|---|---|---|
| Toggle Mod Menu | — | `F8` or `Insert` |
| Toggle Placement Laser | `B + Y` | `P` |
| Place Bucket | Right Trigger or `A` (laser on) | `F9` |
| Delete Aimed / Undo Bucket | Left Trigger (laser on) | `Backspace` / `Delete` |
| Rotate / Resize Preview | Hold Left Grip + Left Stick | `Q`/`E` rotate, `[`/`]` resize |
| Scoop & Throw Shit | Grip (configurable in Settings) | — |
| Lick Dirty Hands / Stains | Bring to mouth | Hold `L` |

## Building From Source

### Local build (with Gorilla Tag installed)

```bash
./build.sh
```

Set `GORILLA_TAG_DIR` if your Gorilla Tag folder is in a custom location:

```bash
GORILLA_TAG_DIR="/path/to/Gorilla Tag" ./build.sh
```

### GitHub Actions

Every push and pull request automatically compiles `ShitBucketMod.dll` using GitHub Actions (`.github/workflows/build.yml`) and uploads the compiled DLL as a workflow artifact. Pushing a version tag (e.g. `git tag v2.7.0 && git push origin v2.7.0`) automatically publishes a GitHub Release with `ShitBucketMod.dll` and an extractable zip.

## License

MIT — see [LICENSE](LICENSE).
# gtagshitmod
