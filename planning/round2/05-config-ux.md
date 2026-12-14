# Seat 5 — Config and Settings Architecture
## Moonlit Hysteria (`Hysteria`)

Plain rule: **use tModLoader's built-in ModConfig. Build no menu of our own.**
If a setting needs a custom screen, a text field, or a per-enemy list, it does not go in config. It goes in code, fixed and tested.

Host sets the world. Each player sets their own handicap. The server has the last word in multiplayer. Nothing here stacks on top of Classic / Expert / Master. Nothing here makes a build dead just because the director guessed wrong.

---

## 1. Three Config Layers, No More

tModLoader `ConfigScope` gives us exactly what we need. Use all three, for different jobs.

| Layer | Scope in code | Stored in | Synced how | Who can change it |
|---|---|---|---|---|
| **A. World / Server** | `[ConfigScope(ConfigScope.ServerAndClient)]` | World file | tModLoader syncs server -> clients on join | Host / server op only. Greyed out for clients in MP. |
| **B. Local Client** | `[ConfigScope(ConfigScope.ClientOnly)]` | `tModLoader/ModConfigs/Hysteria_Client.json` on that machine | Never synced | The player at that keyboard. |
| **C. Per-Player Handicap** | *Not ModConfig. Custom `ModPlayer` data + packet.* | Character file (`.plr`) via `SaveClientPlayer`, copied to server on join/change | `SyncPlayer()` + one small packet on change | Player requests, server clamps and accepts or ignores |

Why C is not ModConfig: ModConfig is per-install or per-world. A character carried from a cozy solo world to a Frenzy server would drag the wrong pressure with them, and a second player on the same machine would share settings. Per-player belongs on the character.

**Server wins, always.** If the world says `AllowPerPlayerHandicap = Off`, C is ignored in that world. No argument, no crash, no desync.

Hard cap on exposed controls:

- **World: 11 sliders/toggles/enums. Client: 6. Per-player: 4.**
- If we hit the cap, a new knob replaces an old one. The list does not grow.

---

## 2. File Layout

```
Hysteria/
  Config/
    HysteriaServerConfig.cs      // A. ServerAndClient. Sets world mood.
    HysteriaClientConfig.cs      // B. ClientOnly. Warnings, noise, effects.
    HysteriaLocalDefaults.cs     // B copy used to seed C on a new character.
  Player/
    HysteriaPlayer.cs            // C. Per-player data, Save/Load, SyncPlayer.
    HysteriaPerPlayerPacket.cs   // C. Type 201 packet, send-on-change only.
  Systems/
    Presets.cs                   // Pure preset -> value tables. No UI logic.
    PresetApplier.cs             // Applies a preset once, then marks Custom.
```

No custom config UI. No `.json` editor in-game. tModLoader's slider, toggle, and dropdown rendering does the work, including greyed-out server values for clients.

Localization: every label/tooltip is an `hjson` key. No strings hard-coded in C# except fallback English keys.

---

## 3. A. World / Server Config

Class: `HysteriaServerConfig : ModConfig`

One section in the menu: `Tonight` — the world's mood. One section: `How the Director Learns` — memory and smarts. Two `Header` attributes, nothing deeper. Nested sub-pages bury settings and players never find the raid toggle again.

### 3.1 The settings

| Display label | Field | Type / Range / Step | Default | Why it exists |
|---|---|---|---|---|
| Tonight's Mood | `WorldMood` | Enum: `Calm / Stirring / Frenzy / Hysteria` | `Stirring` | The independent difficulty layer. See §5. |
| How Hard the Night Pushes | `DirectorIntensity` | int slider 0–100, step 5 | 45 | One master pressure knob. Everything else derives from this. |
| Night Raids on Town | `NightRaids` | Enum: `Off / Rare / Regular` | `Regular` | Raids are the headline feature. A builder must be able to turn them fully off. |
| Give Enemies a Memory | `AdaptationMemory` | Toggle | On | Composition/entry/timing memory. Soft version, see defaults §7. |
| Enemies Tire, Panic, and Fall Back | `MoraleAndRetreat` | Toggle | On | Leader/morale/retreat. Off = old vanilla charge-to-the-death. |
| Friendly Fighters Think Ahead | `FriendlySmarts` | Toggle | On | Steer-don't-drive PostAI bias for town NPCs / summons. Never hard-paths. |
| Match the Night to Your Gear | `CapabilityCompensation` | Toggle | On | Log-scaled sell-value proxy, era-capped. Off = vanilla spawn tables, untouched. |
| Loud Nights Draw Attention | `Attention` | Toggle | On | Loud activity raises pressure, decays over time. |
| Quiet Work Settles a Town | `BuildingRelief` | Toggle | On | Peaceful building lowers pressure. The builder's counterpart to the line above. |
| Let Players Set Their Own Pressure | `AllowPerPlayerHandicap` | Toggle | On | Gates layer C. Host can lock a server to one mood for everyone. |
| Preset | `Preset` | Enum, see §6 | `Custom` | One-shot apply. Resets itself to `Custom` after applying. |

That's the whole server menu. Eleven rows. A new player reads it top to bottom in ten seconds.

### 3.2 Example copy — label and tooltip

Write like a person talking across a fence. Short sentences. Say what the slider does, say what zero does, stop.

> **Tonight's Mood** *(enum)*
> `Calm` — Quiet nights. Raids off, memory soft, spawns near vanilla.
> `Stirring` — The normal night. Things remember you. Towns get hit now and then.
> `Frenzy` — Busy nights. More raids, faster learning, less slack.
> `Hysteria` — The hard road. Still fair. Never a bullet-hell mod.

> **How Hard the Night Pushes** *(0–100)*
> Low, and the night mostly leaves you be. High, and it keeps finding your town, your rhythm, and your gear.
> 50 is the middle of the road. This does not stack with Expert or Master. It replaces slack, it does not multiply damage.

> **Night Raids on Town** *(Off / Rare / Regular)*
> Off: no raids, ever. The director still changes spawn mix out in the wild.
> Rare: a raid some nights, with warning.
> Regular: expect company most nights once the town is worth hitting.

> **Give Enemies a Memory**
> On: if you always enter ground fights from the left at moonrise, they start coming from the right. If you farm one kind of enemy all week, they stop sending that kind.
> Off: every night starts fresh. No grudges, no lessons.

> **Match the Night to Your Gear**
> On: the director looks at what you're wearing — rough sell value, kept low with a log curve and capped by where you are in the game — and sends nights you can actually fight.
> Off: spawn pressure ignores your gear. A pre-hardmode town gets the same night as a post-Moon-Lord town.
> Your chests and storage are never counted. Only worn and held gear.

> **Loud Nights Draw Attention**
> Explosions, boss fights, long fights in one spot — the night notices and presses harder for a while. It fades if you lay low.
> Off: noise does nothing. Spawn pressure only follows the clock and the mood.

> **Quiet Work Settles a Town**
> Building, fishing, farming, minding your own business — a town doing quiet work feels safer, and the director eases off there.
> Off: only fighting moves the needle. Builders get no relief.

Note on `CapabilityCompensation` tooltip: it says "log curve" and "capped by where you are" in plain words and then moves on. The curve, the coin cap, and the era budget table stay in code (§8). Players need to know their storage is safe and the effect is bounded. They do not need the formula.

---

## 4. B. Client Config and C. Per-Player Handicap

### 4.1 Client-only (`HysteriaClientConfig`)

Per machine, never synced, safe to change mid-session. This is where taste lives, not balance.

| Label | Field | Default |
|---|---|---|
| Raid Warning Sound | `RaidWarningSound` toggle | On |
| Show Why the Night Pressed You | `ShowDirectorReasons` toggle | On — small line in chat: *"They came from the treeline. You fought there last night."* |
| Dim Extra Effects | `ReduceEffects` toggle | Off — trims our own flashes/particles on weak machines |
| Warning Text Size | `WarningTextScale` slider 80–130, step 10 | 100 |
| Music Follows the Mood | `MoodMusicDucking` toggle | On — quieter music during a raid, back up after |

Six rows, all cosmetic. A client can turn the sound off without touching world balance, and the server neither knows nor cares.

### 4.2 Per-player handicap (`HysteriaPlayer`)

Four fields, stored on the character, seeded on first load from Client config defaults under `HysteriaLocalDefaults` (local JSON in the Mods folder, written by us — this is data, not a menu):

| Label (in tModLoader menu via Client config mirror, see below) | Field | Range | Default |
|---|---|---|---|
| My Pressure Offset | `PressureOffset` | −50 to +100, step 10 | 0 |
| Take Night Raids Personally | `PersonalRaidWeight` | Enum `Same as Town / Extra / Leave Me Out` | `Same as Town` |
| Warnings Aimed at Me | `PersonalWarnings` | Toggle | On |

Wait — the menu problem: per-player fields must be editable somewhere readable. **Opinion: mirror them in the Client config as editable local defaults, then copy into `ModPlayer` on character load and on every client-config change while in-game.** Player edits the slider they can see; we push it to the character and packet it. The character stays the source of truth on the server. Two players sharing one machine get separate characters and separate offsets, which is the entire point.

Reading of the fields:

- `PressureOffset` is **additive points on the 0–100 intensity, clamped to 0–100 after adding.** A −50 makes Frenzy feel like Stirring *for that player*. It never touches other players, never touches the world mood.
- `PersonalRaidWeight = Leave Me Out` requires `AllowPerPlayerHandicap = On` on the server, and it only removes that player as a raid anchor. The town still gets raided. A player cannot opt the town out unilaterally.
- Server clamps every incoming value to the ranges above and ignores unknown packet fields. Client cannot send `WorldMood = Hysteria` for themselves; there is no such field to send.

Sync rules:

1. Send on join (`SyncPlayer`) and on change only. No per-tick sync. Bandwidth is one 20-byte packet per slider move.
2. Server stores per-player values in a `RemotePlayer` lookup by player index. On disconnect, drop the entry. Nothing persists server-side beyond the character file.
3. If the server has handicaps locked, it replies with the locked values once; client applies them locally for that session without overwriting the character file.

---

## 5. Global Difficulty Layer: Calm / Stirring / Frenzy / Hysteria

Independent of Classic / Expert / Master, and **never multiplied with them.** Expert already scales enemy health and damage. If Hysteria multiplies again, a Master world with an OP stack hits a wall that no build survives. That bricks playstyles, which is the one thing we don't do.

`WorldMood` sets a pressure ceiling and a behaviour set. `DirectorIntensity` moves pressure inside that ceiling.

| Mood | Raid frequency cap | Adaptation speed | Compensation factor range (hidden) | Intensity ceiling |
|---|---|---|---|---|
| Calm | None (NightRaids forced to Off behaviour regardless of toggle) | Slow, soft | 0.8× – 1.1× | 40 |
| Stirring | Rare–Regular per toggle | Normal | 0.9× – 1.3× | 75 |
| Frenzy | Regular | Fast | 1.0× – 1.6× | 100 |
| Hysteria | Regular, back-to-back allowed | Fastest in the set, still capped (§8) | 1.1× – 1.8× | 100 |

The factor ranges and ceilings are **not sliders.** They are the mood. Exposing them would be exposing eleven more numbers that all mean "difficulty" and contradict each other.

Master-mode worlds: mood still works, compensation factor still applies, but spawn-count and damage multipliers from Master are left exactly as vanilla left them. We steer *which* enemies, *from where*, and *when* — PostAI velocity bias, not extra stats.

---

## 6. Presets

A preset is a named row in a table in `Presets.cs`. Selecting one in the server config applies its values once, then the enum snaps back to `Custom` so the host can tweak from there. Players' per-player offsets are never touched by a world preset.

Application mechanics: `PresetApplier` runs on world load and on config change. If `Preset != Custom` and `PresetVersion != LastAppliedPresetVersion` (a hidden int in server config that we never show), copy the preset's values into the fields above, bump `LastAppliedPresetVersion`, set `Preset = Custom`. Idempotent, no loop, survives save/load.

### 6.1 The five presets

| | **Vanilla Night** (safe default for new worlds) | **Cozy Builder** | **Big Stack, Fair Fight** (hyper-modded / OP) | **New Teeth** (boring playthrough spice) | **Hard Road** (hardcore) |
|---|---|---|---|---|---|
| Mood | Stirring | Calm | Stirring | Frenzy | Frenzy |
| Intensity | 40 | 15 | 50 | 65 | 80 |
| Night Raids | Rare | Off | Regular | Regular | Regular |
| Adaptation Memory | On | Off | On | On | On |
| Morale & Retreat | On | On | On | On | On |
| Friendly Smarts | On | On | On | On | On |
| Capability Compensation | **On** | On | **On** | On | On |
| Attention | On | Off | On | On | On |
| Building Relief | On | **On** | On | On | On |
| Per-Player Handicap | On | On | On | On | Off |
| Intended for | First install, unknown stack | Builders, town projects, relaxed servers | 50–100+ mod packs, OP gear | Second playthrough, vanilla boredom | Groups who asked for it |

Notes the table can't hold:

- **Vanilla Night is the default for a brand-new world with no preset chosen.** Host who never opens the menu gets Stirring, 40, Rare raids, memory on but soft. Playable in a 100-mod stack without touching anything. This is the "safe in the wild" default, §7.
- **Cozy Builder turns raids and attention fully off and memory off.** A builder who wants the town-NPC smarts and nothing else gets exactly that. Building Relief stays on because there's little pressure left to relieve — harmless.
- **Big Stack, Fair Fight** leans on `CapabilityCompensation` and era caps. The point is not to punish OP gear with stat padding — we never pad stats — it's to stop sending pre-hardmode spawns at a post-Moon-Lord stack and vice versa. Era cap does the heavy lifting; the log curve keeps a 1-trillion-coin sell value from becoming a 1-trillion-coin problem.
- **New Teeth** is for the veteran on their fourth vanilla run. No stat changes, no damage multipliers. New entry points, named returning leaders, grudges. The spice is *where and when*, not bigger numbers.
- **Hard Road locks per-player handicap off.** A group that picks this preset picked *one* shared difficulty. They can still switch mood mid-world; they just can't each carry a private dial. This stays challenging, not kaizo: compensation factor is capped at 1.6× under Frenzy and adaptation has hard caps (§8).

Workshop copy for presets, one line each, plain:

- Vanilla Night — *"For a first world. Quiet enough to learn on."*
- Cozy Builder — *"No raids, no grudges. Build your town in peace."*
- Big Stack, Fair Fight — *"For mod packs where the gear got out of hand. The night keeps up, fair."*
- New Teeth — *"For the fifth playthrough. Same enemies. New habits."*
- Hard Road — *"One mood for the whole table. No private dials."*

---

## 7. Defaults That Are Safe in a 100+ Mod Stack

Defaults are chosen for the worst case we can't see: 120 mods, half of them adding weapons, three of them adding whole classes, one of them adding a boss summon item to a shop for 1 copper.

1. **Default preset = Vanilla Night, applied silently on first world load.** Stirring / 40 / Rare. If the host never opens config, the mod is present but gentle.
2. **Trait classifier falls back to "no trait" on anything unknown.** A modded enemy whose damage type we can't classify gets no adaptation bonus and no morale quirks beyond vanilla. Unknown = vanilla behaviour. Never guess, never throw.
3. **Capability proxy reads worn/held gear only, log-scaled, era-capped, coin contribution capped hard** (hidden numbers, §8). Storage ignored, piggy bank ignored, money trough ignored. A rich player's hoard does not summon a harder night.
4. **Director probe interval is low-frequency by design** (hidden, §8) and probes are capped per tick. In a stack with 40 other GlobalNPC mods, probes never become the lag.
5. **Adaptation memory is an LRU capped at 32 entries per player** (hidden). No unbounded growth, no saving a novel per character.
6. **Morale/retreat and friendly smarts are PostAI velocity bias only.** We nudge velocity; we never set position, never hard-path, never override another mod's AI hook. If our bias fights theirs, their velocity wins next tick because we re-read, not re-assert.
7. **Bosses are exempt from adaptation, morale, and compensation-driven composition changes.** A director that decides a boss should "come from the left this time" is a director that breaks a boss fight. Exempt, always, no toggle to un-exempt.
8. **`BuildingRelief` and `Attention` default On together.** In an unknown stack, a builder who generates no combat gets relief and a loud modded boss arena gets attention. They cancel toward the middle, which is where we want an unknown stack to sit.
9. **Per-player handicap defaults to 0 offset.** A character joining a server for the first time changes nothing until its player moves a slider.

Rule of thumb for any future default: **if the mod is wrong about an unknown enemy, the fallback is vanilla behaviour.** Every default above points that way.

---

## 8. What NOT to Expose

These stay in code as constants with test coverage. Exposing any of them either bricks a playstyle, invites a config-war between mods, or hands players eleven extra "difficulty" dials that all contradict each other.

**Never a slider:**

- **Stat padding of any kind** — no enemy damage multiplier, no health multiplier, no "director damage bonus." We don't do it, so there's nothing to expose. If a future system needs it, it needs its own design review, not a slider.
- **Spawn caps, probe interval (ms), probe budget per tick** — performance internals. A player setting probe interval to 1 tick will lag the server and blame the stack. Fixed, capped, LRU-bounded.
- **Steer strength / PostAI bias force** — a feel constant. Exposed, it becomes a "make summons useless / godlike" dial that fights every other mod's AI.
- **Trait classifier thresholds and weights** — internal categorisation. Wrong values produce enemies that fall back or retreat nonsensically, and players can't diagnose that from a menu.
- **Sell-value log curve, coin cap, era budget table** — the capability proxy internals. Players get one toggle ("Match the Night to Your Gear") and a plain sentence about storage being ignored. The numbers are ours to balance per era, and era caps move as we tune.
- **Compensation factor ranges and mood ceilings** (§5) — the mood *is* the setting. Duplicating it in numbers defeats the enum.
- **Memory decay half-life, grudge/fear/truce decay rates, leader return cooldown, memory LRU size (32)** — adaptation internals. Exposed, they'd be tuned to zero by anyone who finds them annoying for one night, and the nemesis-lite leader system collapses into "that guy never comes back," which is a broken feature, not a preference.
- **Per-enemy, per-biome, or per-faction toggles** — the combinatorial explosion. Forty toggles for forty enemy types is a mod config nobody reads and every pack breaks differently. The director's composition memory is the feature; hand-picking it in a menu replaces the feature with homework.
- **A blacklist / whitelist editor for modded enemy types** — mod-internal IDs in a player-facing config is a support nightmare and a desync source in MP. Unknown types fall back to vanilla (§7.2); that's the whole mechanism.
- **Expert/Master multiplier stacking toggle** — there is no toggle because there is no stacking. §5 is the contract.
- **Director RNG seed, probe debug overlay, internal pressure values** — debug surface. Ship the chat line "They came from the treeline" (`ShowDirectorReasons`, §4.1) and nothing more numerical. A debug slider becomes a balance argument in every bug report.
- **Volume/brightness/colour controls beyond the one text-size slider** — tModLoader and Terraria already own display settings. Duplicating them is reinventing config UI, which §1 forbids.

**Also not exposed, by design:**

- No "disable this mod for this enemy type" — see blacklist above.
- No per-player world-mood override — §4.2's offset is additive points inside the host's mood, full stop.
- No preset that turns adaptation to maximum with no cap. Hard Road's caps are the feature, not a limitation to option away.

---

## 9. Opinionated Closing Calls

1. **Eleven world rows, six client rows, four per-player rows. Hard cap.** A setting that can't displace an existing one isn't a setting; it's a code constant.
2. **One difficulty word per job:** Mood (enum) for the ceiling, Intensity (slider) for where you sit under it, Pressure Offset (per-player) for your personal nudge. Three words, three jobs, no overlap.
3. **The preset list is the onboarding.** Vanilla Night is what a new world gets without anyone asking. Every other preset is a sentence a host can read out loud to their table before picking.
4. **Defaults assume an unknown 120-mod stack and fall back to vanilla on every unknown.** If we are ever unsure whether a default is safe in the wild, the default is the gentler option and the toggle to sharpen it is one row down.
5. **If a player needs a custom screen to understand a setting, the setting is wrong.** See §8.
