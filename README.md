# The Warden's Dungeon

A Zelda-style top-down dungeon crawler built on **Unity 6** (URP 2D) — with a twist:
**every asset is generated from code.** Sprites, animations, tiles, the entire dungeon
scene, all 19 sound effects, and both music tracks are synthesized by a single editor
script. Delete everything generated, press one menu item, and the whole game rebuilds
itself deterministically.

**The game:** fight through torch-lit halls and four monster chambers, dodge spike traps
and patrolling flames, smash pots to fund the shop, bomb open a secret vault for
legendary gear, claim the boss key, and slay **the Warden** — then defend your spot on
the local leaderboard.

## Download & play

**[➡️ Get 1.0 for macOS or Windows on the Releases page](https://github.com/morgang213/the-wardens-dungeon/releases/latest)** — no Unity required, just unzip and run.

*Heads up: the builds aren't notarized/signed. On macOS, **right-click the app → Open** the first time to clear Gatekeeper. On Windows, click **More info → Run anyway** on the SmartScreen warning.*

## Features

- 9-room dungeon: hub, trapped hallways, 4 combat chambers, a hidden vault, and a boss lair
- Sword (sweeping arc), bow, dodge-dash with i-frames, and placeable bombs
- 5 enemy behaviors: melee grunts, line-of-sight archers, telegraphed chargers, a brute,
  and a multi-phase boss with radial volleys, charges, and a minion summon
- Coin economy: pots, drops, a pressure plate, and a push-block puzzle fund heart
  containers, swift boots, and bombs
- Room-locked camera, doors that slam during fights, pseudo-3D walls, dynamic torchlight
- Generated chiptune SFX + two synthesized music beds with event-driven crossfades
- Hit-stop, screen shake, death poofs, pickup magnetism, and a proper boss death sequence
- Title screen, pause menu, run timer, lives-lost counter, persistent top-10 leaderboard
- PlayMode physics regression tests; one-command headless rebuild of scene and macOS app

## Getting started

1. Open the project in Unity 6 (6000.3+) via Unity Hub.
2. Open `Assets/_Project/Scenes/Dungeon.unity` (built automatically; rebuild any time via
   **Tools > TopDownRPG > Build Dungeon Scene**).
3. Press Play.

## Controls

| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Sword (2 dmg, short range) | Space / left mouse | West button (X/Square) |
| Bow (1 dmg, long range) | E / right mouse | East button (B/Circle) |
| Dodge dash (brief i-frames) | Left Shift | Right shoulder / South button |
| Place bomb | Q | North button (Y/Triangle) |
| Pause (R abandons run) | Esc | Start |

Smash pots for coins and hearts, then spend coins at the Great Hall pedestals: a
**Heart Container** (+2 max HP, 8 coins), **Swift Boots** (+15% speed, 12 coins), and
restockable **Bombs** (5 coins). Bombs hurt everything in range — and rumor has it one
wall in the Guard Hall looks... cracked. Behind it: the **Hidden Vault**, with the
**Master Sword** (+2 sword damage) and **Golden Bow** (faster, stronger arrows).
The minimap (top-right) tracks visited, cleared, and boss rooms (secrets only appear
once found). A title screen starts each run; the top-center HUD shows your run timer
and lives lost, both persisting through deaths until you win. All sound effects AND the
music (ambient dungeon loop + boss battle track, crossfaded by `MusicManager`) are
WAVs synthesized by the bootstrap (`Assets/_Project/Audio`).

## The dungeon

```
[Archers' Gallery] [Warden's Lair 👑] [War Room   ]
[Guard Hall      ] [Great Hall  🗝️  ] [Charger Pen]
```

- You start in the **Great Hall**. Doors slam shut when you enter an uncleared room and
  reopen when every enemy in it is dead. The camera is room-locked, early-Zelda style.
- Clear all **four chambers** and the boss key appears in the Great Hall. The gold door
  to the north opens only with the key.
- **Enemies**: grunts (melee chase), archers (keep distance, shoot bolts — use the
  pillars as cover), chargers (telegraphed dash), a brute (slow, hits hard), and
  **The Warden** — radial bolt volleys, charge attacks, and a minion summon at half
  health.

## Playing without the editor

A standalone macOS build lives at `Builds/TopDownRPG.app` — rebuild it any time via
**Tools > TopDownRPG > Build macOS Player**. Your fastest clears are kept on a local
top-10 leaderboard (top 5 shown on the title screen; the victory banner shows your
rank). Press **M** in game to mute/unmute audio.

## Tests

PlayMode physics regression tests live in `Assets/_Project/Tests/PlayMode` (walls and
pillars must be solid at runtime — scene YAML alone can lie about this). Run headlessly:

```
Unity -batchmode --burst-disable-compilation -projectPath <project> \
  -runTests -testPlatform PlayMode -testResults /tmp/results.xml
```

## How it fits together

- `Scripts/Core` — `GameEvents` (static events wiring gameplay to UI), `GameManager`
  (restarts after player death), `TorchFlicker` (Light2D torch ambience).
- `Scripts/Player` — `PlayerController` (movement), `PlayerCombat` (sword hitbox),
  `PlayerRangedAttack` (bow), `PlayerInventory` (coins + boss key).
- `Scripts/Combat` — shared `Health` / `Knockback` / `Hitbox` / `Projectile` /
  `IDamageable`. The same components run on the player, every enemy, and the boss.
- `Scripts/Enemies` — `EnemyBase` (shared targeting/attacks/drops) with behaviors
  `EnemyAI` (melee), `EnemyArcher`, `EnemyCharger`, `BossAI`. Tunables live in
  `EnemyStats` ScriptableObjects (`_Project/Data`) — a new enemy variant is a data
  asset, not new code.
- `Scripts/Dungeon` — `Room` (spawn-on-entry, door locking, clear detection), `Door`
  (open / combat-locked / key-locked), `DungeonManager` (clear count, key spawn,
  room-locked camera, victory restart).
- `Scripts/UI` — hearts, coins, key icon, transient messages, boss health bar.
- `Editor/SceneBootstrap.cs` — generates all placeholder sprites, tiles, prefabs, the
  animator, and the entire dungeon scene from code. Safe to re-run.

## Credits & license

Designed and directed by Morgan Gamble; engineering and generated art/audio built with
[Claude Code](https://claude.com/claude-code). MIT licensed — see [LICENSE](LICENSE).

## Replacing placeholder art

All sprites are generated PNGs in `Assets/_Project/Sprites`. Characters use directional
frame sets (`<Name>_Down0..2`, `_Up0..2`, `_Side0..2` = idle + 2 walk frames; left is
side flipped) driven by `CharacterSpriteAnimator` from rigidbody velocity — replace the
PNGs with real art at the same names/sizes, or assign new frame arrays on the prefabs in
`Assets/_Project/Prefabs`. The player also keeps an Animator with `MoveX` / `MoveY` /
`Speed` parameters wired, if you prefer blend trees for fancier sheets later.
