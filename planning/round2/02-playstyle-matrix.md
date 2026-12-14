# Moonlit Hysteria — Seat 2: Playstyle Matrix

## 0. Position

Hysteria does not add enemies, stats, or spawns from a list. It steers what the stack already spawned, when it shows up, in what mix, and whether it presses or pulls back.

That means the main risk is not difficulty. It is **bricking a playstyle by punishing its normal loop**:

- Builder gets raided mid-build
- Farmer gets adapted against for farming
- Summoner AFK farm gets camped while idle
- Boss rusher gets era-locked or diverted
- Speedrunner gets stopped by a director timer
- Weak player in multiplayer gets the strong player's budget

Every preset below exists to prevent one of those. No preset is a difficulty slider alone.

Hard rules, not settings:

1. **Bosses exempt.** No adaptation, morale, capability scaling, raid adds, or leader steering on bosses.
2. **No stat padding.** Adaptation changes composition, entry angle/timing, retreat, target choice. Never HP/damage multipliers.
3. **No playstyle lockout.** Eras are pacing guidance for the director, not hard gates on gear, bosses, or progression.
4. **No custom UI.** All tuning is tModLoader `ModConfig`. All behaviour is automatic in-world.

## 1. Config Split: Server vs Client

tModLoader built-in UI only. Sliders, toggles, and enums in the ModConfig screen. No in-game panel, no minimap widget invented for this.

### 1.1 ServerSide — the world/host's rules

`ConfigScope.ServerSide`. In multiplayer this is authoritative. Clients cannot override the ceiling.

| Setting | Type | Range / Options | Default | Purpose |
|---|---|---|---|---|
| `GlobalLayer` | Enum dropdown | `Calm / Stirring / Frenzy / Hysteria` | `Stirring` | Independent of Classic/Expert/Master. Master + Calm is legal. Expert + Hysteria is legal. |
| `Preset` | Enum dropdown | See §3 | `Standard` | One-pick starting point. Writes the values below. User can then tweak any slider; preset becomes `Custom` automatically in docs, values stay. |
| `DirectorPace` | `[Slider] [Range(50,200)] [Increment(10)]` | 50–200% | 100% | How fast probes/intensity ramps. Not spawn rate. 200% = faster ramp, same cap. |
| `NightRaids` | `[Slider] [Range(0,100)] [Increment(10)]` | 0–100% | 60% | Town raid frequency/intensity. 0% = no town raids. Probes in the wild continue. |
| `AdaptationMemory` | `[Slider] [Range(0,100)] [Increment(10)]` | 0–100% | 60% | How strongly the director rotates composition/entry against repeated counters. 0% = no memory, still has morale/retreat. |
| `FactionMemory` | Bool | On/Off | On | Grudge/fear/truce-lite per player + nemesis leaders. Off = director is amnesiac each night. |
| `SmarterFriendlies` | Bool | On/Off | On | Minions/summons/town NPC pets use spacing, target focus, and retreat-from-leader steering. |
| `AttentionGain` | `[Slider] [Range(0,200)] [Increment(10)]` | 0–200% | 100% | How fast loud activity (explosions, repeated weapon fire, boss kills, deaths nearby) feeds the director. |
| `CapabilityBudget` | `[Slider] [Range(50,200)] [Increment(10)]` | 50–200% | 100% | Scales the era-capped, log-scaled equipped-gear sell-value budget. Higher = director assumes you are stronger sooner. |
| `EraCaps` | Bool | On/Off | On | Off removes pre-Hardmode / pre-Mech etc. budget caps. For OP-fast mod stacks that blow past vanilla eras in 10 minutes. |
| `PerPlayerPressureAllowed` | `[Slider] [Range(50,200)] [Increment(10)]` | 50–200% (max deviation) | 200% | Server ceiling for client handicap/challenge. See §2. |

Deliberately **not offered**: enemy HP/damage sliders, spawn-rate sliders, boss scaling toggles. They fight the locked design and other mods' balance.

### 1.2 ClientSide — the local player's own pressure

`ConfigScope.ClientSide`. Stored on that player's machine. This is where per-player handicap lives.

| Setting | Type | Range / Options | Default | Purpose |
|---|---|---|---|---|
| `MyPressure` | `[Slider] [Range(50,200)] [Increment(10)]` | 50–200% | 100% | Personal handicap/challenge multiplier. 50% = lighter probes against me. 200% = I want trouble. Never affects loot or other players' budgets directly. |
| `TownRaidOptOut` | Bool | On/Off | Off | My home/base is skipped for night raids. Probes in the wild still find me. Server `NightRaids` must be >0 for anyone to be raided. |
| `IdleFarmProtection` | Bool | On/Off | On | Caps attention while truly idle. See Summoner AFK row. |
| `QuietTelegraphs` | Bool | On/Off | Off | Longer raid warning, no flash/sound surge. Accessibility and builder comfort. On by default in Calm preset clients. |
| `ShowAttentionCues` | Bool | On/Off | On | Whether I get the plain vanilla-style cues (npc banner text / sound) that pressure is rising or ebbing. No new HUD element. |

**Sync rule (opinionated):** ClientSide config is not visible to the server in tModLoader. So `MyPressure`, `TownRaidOptOut`, and `IdleFarmProtection` are pushed to the server by a small `ModPlayer` sync packet on join and on change. Server clamps `MyPressure` to the server's `PerPlayerPressureAllowed` window (e.g. server allows 50–200%, host can set 80–120% for a locked co-op run) and stores it per-player for director targeting. No world-save persistence of one player's choice onto another's character. Same character on a new machine = re-pick in config, default 100%.

This keeps it honest: you can ask for less pressure, the host can refuse to allow it, nobody can silently crank someone else's budget.

### 1.3 How pressure is calculated, per player

```
FinalPressure(player) =
    GlobalLayerBase            (Calm 0.5 / Stirring 1.0 / Frenzy 1.4 / Hysteria 1.8)
  × DirectorPace               (server, clamped ramp)
  × MyPressure                 (client, clamped by server)
  × CapabilityFactor(player)   (era-capped, log-scaled equipped sell value; storage/piggy ignored)
  × AttentionFactor(player)    (loud activity, decays over time, lowered by peaceful building)
  clamped to [0, EraCapForThisStage]
```

- Capability uses a **log curve with hard era caps**. A stack with 100 mods and a 50M-coin sword does not get 500x budget. It gets capped at the era it is actually in, times `CapabilityBudget`.
- Multiplayer blend: `0.7 × individual capability + 0.3 × party-max capability`. The strong player still draws heat when they lead. The weak player standing next to them does not inherit the full budget.
- Attribution matters: probes target the player who triggered them (last damager, loudest recent actor, home owner for raids), not whoever happens to be nearest.

## 2. Presets

Preset is a server enum. Picking one sets the server sliders. Picking `Custom` by moving any slider afterwards is fine — values are what run.

| Preset | GlobalLayer | DirectorPace | NightRaids | Adaptation | FactionMemory | AttentionGain | CapabilityBudget | PerPlayerAllowed | Client-side suggestion shipped in docs |
|---|---|---|---|---|---|---|---|---|---|
| **Calm / Builder** | Calm | 50% | 20% | 30% | On | 50% | 70% | 50–150% | `QuietTelegraphs On`, `TownRaidOptOut` available |
| **Standard** (default) | Stirring | 100% | 60% | 60% | On | 100% | 100% | 50–200% | defaults |
| **Frenzy** | Frenzy | 130% | 80% | 80% | On | 130% | 120% | 50–200% | — |
| **Hysteria** | Hysteria | 160% | 100% | 100% | On | 160% | 150% | 50–200% | For players who asked for it. Not a kaizo mode; bosses still exempt. |
| **Spice the Boring Stack** | Frenzy | 100% | 70% | 90% | On | 60% | 150% | 50–200% | For OP-fast 100-mod stacks. Raises adaptation/capability so the director keeps up, keeps attention low so it does not spam. |
| **Rebalance the OP Stack** | Stirring | 80% | 40% | 50% | On (lite) | 70% | 60% | 80–120% | For stacks that melt vanilla pacing. Lowers assumed capability so probes don't pile on a player who is actually fragile in that mod's midgame. |
| **Clean Run / Speedrun** | Stirring | 100% | 0% | 0% | Off | 50% | 100% | 100–100% (locked) | No raids, no memory carryover, no per-player variance. Predictable. |

Opinion: ship five presets in the config dropdown — `Calm, Standard, Frenzy, Hysteria, Clean Run`. Put `Spice` and `Rebalance` as documented slider recipes in the workshop description, not extra enum clutter. Fewer choices, clearer intent.

## 3. Playstyle Matrix

Default behaviour column = what happens with zero config changes: `Standard` preset, Stirring, 100% personal pressure.

### 3.1 Builder

- **What Hysteria gives:** Peaceful building actively lowers pressure. Placing blocks, hammering, wiring, and wiring-adjacent work without weapon fire feeds `AttentionFactor` down. The director backs off a builder. Towns feel defended rather than just populated: night raids telegraph early, smarter friendlies hold entries, morale breaks when a raid leader retreats.
- **What could brick them:** A raid landing mid-build with no warning; probes spawning inside a superstructure or farmhouse; builder with endgame gear in storage (correctly ignored) but a strong pickaxe equipped getting a Master's budget.
- **Protection:** `Calm / Builder` preset (NightRaids 20%, AttentionGain 50%). Per-player: `TownRaidOptOut On`, `QuietTelegraphs On`. Server rule shipped in Standard too: raids stage outside the home perimeter and give a dusk warning; no steering a mob into a closed, lit, NPC-occupied house interior.
- **Default behaviour:** Standard already gives the building decay and the dusk warning. Raids at 60% will visit a town occasionally — that is the point of the feature — but a player placing blocks for an hour will see pressure fall, not rise.

### 3.2 Grinder / Farmer

- **What Hysteria gives:** Variety without punishment. Adaptation rotates entry/timing/composition against the *tactic* that keeps working, then stops. Fear/truce-lite means a farm spot that has been cleared repeatedly gets easier visits, not endless escalation.
- **What could brick them:** Classic anti-farm rubber-banding — clear the same spot 10 times, get a permanent elite wall. Or adaptation learning "this player farms worms, spawn only flyers forever."
- **Protection:** Adaptation caps at two rotation steps per tactic per era, then the grudge decays. `AdaptationMemory` slider down to 0–30% turns memory off while keeping morale/retreat. AFK/idle cap (below) also covers active grinders who stop moving.
- **Default behaviour:** First few clears: normal. Repeated identical clears: director tries a different angle/mix. Then it lets up. Farming the same biome all night gets calmer, not harder. That is intentional.

### 3.3 Explorer

- **What Hysteria gives:** Reasons to change route. Probes test a new cave/sky/biome first and report back; a scout that gets driven off makes the next probe elsewhere. Underground and deep-cavern work gets *less* town-raid pressure and more local, readable pushback.
- **What could brick them:** Director teleporting the fight to the explorer mid-loot, or punishing depth progress with era-inappropriate composition.
- **Protection:** Era caps apply to exploration budgets too — a pre-Hardmode explorer in the Caverns does not draw Hardmode composition because they found a good pickaxe. `Calm` or `DirectorPace 50%` for a pure spelunk run. Steer-don't-drive only: no forced spawns on top of the player, only bias on mobs already loaded nearby.
- **Default behaviour:** New area = a probe or two, readable and escapable. Backtracking through a cleared route = quieter. The world feels like it notices *where* you go, not just *how strong* you are.

### 3.4 Boss Rusher

- **What Hysteria gives:** A world that notices the rush. Boss kills raise attention and faction grudge briefly, so the night after a boss has teeth. Nemesis-lite: the faction that lost a leader remembers the player who did it.
- **What could brick them:** Era gates locking boss order, adds stealing boss aggro, adaptation stat-padding a boss mid-fight, raid interrupting an arena fight.
- **Protection:** Bosses exempt, full stop. No adds redirected into boss arenas, no raids during an active boss fight within the arena/zone, no era lock on gear or summons. `Clean Run` preset if they want zero world interference at all.
- **Default behaviour:** Rush freely. The bill comes after the boss dies — that night's probes and raid mix remember you. Next boss is unaffected mechanically.

### 3.5 Summoner / AFK Farm

- **What Hysteria gives:** Smarter friendlies are the headline. Minions space out, focus a marked target, and pull back from a leader instead of feeding morale breaks. An AFK farm that works in vanilla works here, calmer.
- **What could brick them:** Punishing idle play with scaling pressure until the farm gets overrun; counting minion kills as "loud activity" at full weapon-fire rate; adaptation specifically countering minion AI until summons feel useless.
- **Protection:** `IdleFarmProtection On` (client default): if the player has given no movement/weapon input for ~30s, personal attention caps at 60% of its would-be value and decays; minion-only kills feed attention at a fraction of direct weapon fire; a pending raid against an idle player delays up to 2 minutes or until they take damage/move. Server `AttentionGain` down for farm-heavy worlds. Trait classifier fallback: unknown minion mods are classified as "friendly, steer lightly," never as a boss or a leader.
- **Default behaviour:** AFK farm runs. It runs a little quieter over time, not louder. The moment the player engages directly, attention resumes normal gain.

### 3.6 Casual

- **What Hysteria gives:** A world with a pulse but no homework. Clear telegraphs, retreats you can watch, truces after a bad night. Death drops attention sharply so a bad death isn't followed by a gang-up.
- **What could brick them:** Systems they have to learn to not be punished by. Any config that *requires* attention management to survive ruins the pitch.
- **Protection:** `Calm` preset is the casual preset, full stop. Per-player `MyPressure 50–70%` is the intended casual knob — one slider, in the normal config screen, no UI to learn.
- **Default behaviour:** Standard is already tuned so a casual player who ignores every system still has a vanilla-shaped game with better nights. Hysteria layers on top; it does not replace the base difficulty they picked.

### 3.7 Hardcore (character death / high-stakes runs)

- **What Hysteria gives:** Memory that means something *because* the run can end. A nemesis leader who drove you off owns that grudge until you settle it or the era turns.
- **What could brick them:** Permanent grudges transferring in a way that soft-locks a fresh start, or death-state bugs carrying faction memory onto a new character.
- **Protection:** Faction memory is per-player-character (ModPlayer), dies with the character. New character = clean slate, era resets to fresh-world values on a new world. `FactionMemory Off` (server) for a permadeath run that should stay purely mechanical.
- **Default behaviour:** Standard memory applies while you live. Death ends it. No punishment carried past the grave.

### 3.8 Mixed-Skill Multiplayer

- **What Hysteria gives:** Each player gets a world tuned to them. The veteran draws probes and leads raids; the new player gets scouted gently and mostly sees the veteran's fight from a distance. Truce/grudge are per-player, so being the strong player's friend doesn't make you their target.
- **What could brick them:** Team-average budgeting (one OP player makes the whole night lethal for everyone), shared grudges, or the strong player griefing a weak player's `MyPressure` by proxy.
- **Protection:** The 70/30 individual/party-max blend (§1.3), per-player attribution (§1.3), and server clamp on `MyPressure` (§1.2). Host sets `PerPlayerPressureAllowed` narrow (80–120%) for a locked co-op progression; wide (50–200%) for a drop-in server. Strong player on 200% + weak player on 50% in the same house = raid stages expecting the strong player, weak player's base stays soft.
- **Default behaviour:** Standard, wide allowance. Works on a public server with strangers and on a kitchen-table co-op with the same sliders.

### 3.9 Speedrunner

- **What Hysteria gives:** Almost nothing, on purpose — and that is correct. A predictable, interruptible director is the feature.
- **What could brick them:** Night raids forcing detours, nemesis leaders persisting across resets, adaptation making a route frame-dependent, attention punishing an optimized (loud) route.
- **Protection:** `Clean Run` preset: NightRaids 0%, Adaptation 0%, FactionMemory Off, per-player locked at 100%. Director RNG seeded from world seed + era tick so a given seed behaves the same in practice runs. No timers run while in menus/inventory pause states the game already provides.
- **Default behaviour:** Standard will add a raid night and post-boss attention to a run. Speedrunners should use Clean Run. The workshop copy says this plainly rather than pretending Standard is run-friendly.

## 4. Defaults Summary (out of the box, vanilla or 100 mods)

- Server: `Standard` preset — Stirring, DirectorPace 100%, NightRaids 60%, Adaptation 60%, FactionMemory On, SmarterFriendlies On, AttentionGain 100%, CapabilityBudget 100%, EraCaps On, per-player allowance 50–200%.
- Client: `MyPressure 100%`, `IdleFarmProtection On`, `ShowAttentionCues On`, telegraphs normal.
- Bosses exempt. Unknown-mod enemies get the safe trait fallback (steer lightly, never a leader, never adapted against specifically).
- Death of a player: their attention halves, their probes stand down. No corpse-run punishment layered on top of vanilla's.

## 5. What to say in workshop copy

Plain frontier voice, matching the systems:

> Hysteria watches the night, not your build. It remembers what worked on you, sends probes before raids, and backs off when a fight goes bad. Build in peace and the pressure drops. Farm the same cave all night and it tries a different door, then leaves you alone. Bosses are never touched. Turn it down to Calm, turn my pressure to 50, or turn night raids off — your call, in the normal settings screen.

That is the whole promise. The matrix above is just making sure it holds for the nine ways people actually play.
