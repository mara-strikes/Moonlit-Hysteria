# Moonlit Hysteria - Lead Design Plan
**Internal name:** Hysteria
**Genre:** Vanilla+ adaptive world AI for tModLoader

## 1. Pillars

We are not a difficulty/scaling mod. We are a *learning world* mod.

**1. The Moon Remembers**
Kills, tactics, town layout, and victories are recorded per-world. Enemies change how they enter, what they bring, and when they quit. Change is telegraphed, never random punishment.

**2. Readable Adaptation, Always Counterplay**
Every adaptation has a visible tell and a player counter. If an enemy becomes resistant to swords, swordsmen see a tint/callout and can switch to bows, summons, traps, or movement. No invisible HP/damage padding. No hard immunities before late-game, and never total.

**3. Defense Is A Build Style, Not A Grief**
Raids test your town. They do not delete your town. Enemies never target storage, crafting stations, wiring, chests, or essential housing blocks. They target players, town NPCs, doors, lights, and beacons — and only doors/lights are damageable, and only by designated Breaker roles after a warning phase.

**4. Friendly AI Learns Too**
Town NPCs, pets, and summons are not passive. As eras progress they flee smarter, fight from cover, heal, scout, and hold formations you trained them into.

**5. Vanilla-First, Stack-Safe**
Must be fully playable, balanced, and fun with zero other mods. With 100+ mods it must degrade gracefully: respect modded NPC caps, modded bosses, modded damage classes, and never hard-reference any other mod. All cross-mod support is optional, reflection-based, and config-gated. Performance budget is non-negotiable (see §9).

**Non-Goals / Cut List (v1.0)**
- No tile-destruction sieges, no digging through player walls.
- No full GOAP planner. We use a blackboard + weighted role rosters. Cheaper, debuggable.
- No named persistent enemy commanders across sessions. Leaders are per-raid elites.
- No new progression bosses required to finish vanilla. We are a layer, not a gate.
- No player-vs-player adaptation in multiplayer PvP.

## 2. Core Loops

### A. Ambient Learning (Always On, Subtle)
Normal spawns in a 60-tile radius of a Town Center are observed and tagged to a faction.
- What killed them: damage class (melee/ranged/magic/summon/thorns/trap/environment), element if detectable, kill position (N/S/E/W/above/below), time (day/night/blood moon).
- What hurt them most: top damage source in last 10s before death.
- Town traits detected every 90s: light density, wall enclosure %, trap count, door count, NPC count, summon count, average player HP/defense.

No behavior change yet. This is memory formation. Players feel nothing except occasional scout behavior (below).

### B. Probing (The Test)
Small, low-stakes incursions to gather fresh data, triggered when Attention crosses thresholds (§3).

- **Scout Probe:** 2-5 fast, low-HP scouts from one faction, daylight or dusk. Goal: enter town, mark light/trap positions, leave alive if possible. Killing them all = data denied, Attention drops slower.
- **Composition Probe:** 5-10 mobs testing a hypothesis e.g. "player relies on summons" -> sends flying/summon-resistant infiltrators; "player camps rooftop" -> sends wall-climbers and ranged from above.
- Probes have a tan/amber banner icon. Codex logs: *"Crimson sent climbers from the east roof. They were hunting your summoner."*

Probes are teaching moments. They never target NPCs lethally — they wound and retreat at 30% HP.

### C. Raids (The Exam)
Night-only (18:30-04:30 in-game), calendar + trigger based. A raid is a composed wave from 1 primary faction (+1 ally faction in late eras) with a declared entry vector, roles, and a retreat condition.

Structure per raid:
1. **Warning (Dusk):** Moon icon, Codex alert, distinct music sting (vanilla track pitched/filtered, no new boss music dependency), beacons flicker. 1 in-game hour to prepare.
2. **Pressure:** Spawn in 3 pulses from 1-2 vectors. Cap concurrent raid mobs by Era/Difficulty (§4).
3. **Adaptation Mid-Raid:** If pulse 1 is wiped in <20s, pulse 2 changes vector/composition. If players play passively (no movement >40 tiles for 3 min), enemies flank and target lights/NPC houses.
4. **Resolution:** Dawn, or all attackers dead/retreated, or Town Heart falls to 0 (see below). Victory = rewards + Memory Shards. Defeat = NPCs injured (not permanently killed in Normal), Attention reset low, town debuff for 1 night. No permanent world loss.

**Town Heart:** Non-physical abstraction per town cluster (pylon zone / housing cluster). HP = 100 + 20 per housed NPC. Breakers attack it only after entering the town core. If it falls, raiddefeat. It regenerates next day. This avoids griefing builds while giving raids a win condition besides "kill player 5 times."

### D. Defense Building (The Player Loop)
Between raids, players invest in making adaptation harder/misleading:

- **Light grid:** Lanterns/Ward Lanterns reduce Breaker damage to Heart, reveal flying probes.
- **Watchtowers / Sightlines:** Open platforms where NPC militia gain range/accuracy (checked by tile scan, not requiring exact structure).
- **Doors & Gates:** Closed doors force enemies to choose Breaker behavior (slow, loud, vulnerable) or find another vector. Open towns get flanked more.
- **Traps & Decoys:** Trap kills teach enemies that vector is mined; they will probe a decoy entrance if you build a fake, poorly-lit side entrance with a Beacon.
- **Beacon network (new tile):** Player-placed Hysteria Beacon draws raid vectors toward it. Risk/reward placement and upgradeable.

Building is never mandatory for vanilla progression. A strong player with good gear can win raids with no beacons. Building makes raids *predictable and survivable* on Hysteria difficulty.

## 3. Attention System

A per-world 0-1000 scalar. We avoid the word "heat" in UI; call it **The Moon's Attention**.

**Gains:**
- Kill raid/elite mob: +12 to +30 by Era
- Kill boss (any boss, detected via vanilla Downed flags OR generic modded boss kill hook): +80 to +200 by Era
- Kill 100 ambient mobs from same faction in <10 min: +40 to that faction's sub-meter
- Prolonged night activity outside town (>15 min): +5/min
- Town wealth (sum of placed chest value proxy, NPC count, pylons): passive +2/hour per 10 NPCs — richer towns are more tempting, RimWorld-style rubber band. Capped.
- Let a Scout escape: +60 and faction gains 1 Intel Point (see §6)

**Losses / Decay:**
- Peaceful daytime, no kills: -15/hour
- Survive a raid: -250 (they respect you, temporarily)
- Raid defeat: -400 (they got what they wanted)
- Probe wiped instantly: -20

**Thresholds (tunable by Difficulty multiplier):**
- 0-199 Calm Skies: scout probes only, rare
- 200-449 Stirring: composition probes, first minor raid every 5-7 nights max
- 450-749 Frenzy: raids every 3-4 nights, 2 vectors, elites appear
- 750-1000 Hysteria: nightly pressure possible, retreats become regroups (see below), allied factions

Attention is *global*, Intent is *per-faction* (-100 to +100). A Crimson-heavy world can be in Hysteria globally while Hallow is passive.

**On/Off Phases:** After a raid, 1 full day of guaranteed no raid (except Blood Moon forced event, which counts as vanilla). Prevents exhaustion loops. Players can manually trigger a Raid by lighting the Moon Beacon at night to farm rewards — opt-in grinding.

## 4. Difficulty Layer (Independent of Journey/Classic/Expert/Master)

Set per-world at creation, changeable anytime by host/op. Scales *behavior*, not stats, except minor caps.

| Setting | Probe size | Raid cap alive | Vectors | Retreat | Elite chance | Reward mult |
|---|---|---|---|---|---|---|
| **Calm** | 2-4 | 8 | 1 | At 20% HP, singles flee | 0% | 0.7x |
| **Stirring** (default) | 4-7 | 14 | 1-2 | Squads at 25% | 10% | 1.0x |
| **Frenzy** | 6-10 | 20 | 2 | At 35%, regroups once | 25% | 1.5x |
| **Hysteria** | 8-14 | 28 | 2-3 | At 40%, regroups twice, suicide scouts | 40% | 2.2x |

Stat scaling: None by this setting. Enemies use vanilla spawn stats for Era. Adaptation gives them *resistance tints* max -30% damage taken from overused class (§6), reduced by Difficulty: Calm max 10%, Hysteria max 30%.

Vanilla difficulty still applies for loot/damage as normal. We do not double-punish.

## 5. Eras (Progression by Vanilla Milestones, Mod-Agnostic Fallback)

Era is derived from highest vanilla milestone reached OR a Power Score fallback for modded playthroughs that skip/replace vanilla bosses. Power Score = max player HP/20 + best defense + distinct boss-kill tags from any mod via generic hooks + player gadget count. This prevents Era 5 raids spawning in a modded Pre-Hardmode world run because a modded boss was killed early — and prevents soft-lock if vanilla bosses are disabled.

| Era | Trigger (any) | Factions Active | Raid Themes |
|---|---|---|---|
| **1. Curious** | World creation, Wall of Flesh not dead | Surface, Cavern, Corruption/Crimson (local evil only) | Probes only. Teach Codex, Beacons. |
| **2. Pressing** | EoW/BoC or Skeletron dead | + Dungeon, Jungle, Snow, Desert | First raids. Breakers appear. NPC militia unlocks. |
| **3. Hard Times** | Wall of Flesh dead | + Hallow, Underground Hallow/Corruption, Ocean | Flying/roof raids, light-targeting. Summon formation orders. |
| **4. Frenzy** | Mech bosses (any 1) or Plantera | + Mushroom, Sky, Space (martian-adjacent generic), Temple | Allied factions, mid-raid adaptation, decoy beacons. |
| **5. Moonlit** | Golem / Duke / Lunatic Cultist | All + Night Alien (generic "Moon Court") | 3-vector sieges, Intel Points spent aggressively, elite leaders with auras. |
| **6. Aftermath** | Moon Lord dead | All, scaled by player Power Score | Endless opt-in raids, prestige cosmetics. No forced nightly raids — player choice. |

Era never goes backward. Faction activation requires that biome exists in world / evil chosen at creation. No Hallow raids in a world pre-Hardmode evil choice.

## 6. Factions, Roles, and Adaptation Memory

### Factions (by biome/evil, not by mod)
Each faction is a roster of vanilla enemy types mapped to roles, plus 2 custom elite variants per faction in v1.0 (recolors + behavior tweaks, not resprites where possible).

- **Local Evil (Corruption/Crimson):** Ground rush, focus low-HP, burrowers from below in Era3+. Leader death causes nearby grunts to panic-retreat 3s.
- **Hallow:** Fast, bright, ranged-heavy. Targets lights to dim town. Retreats at dawn honestly.
- **Surface/Cavern:** Generalists, probe specialists. Most likely to escape with Intel.
- **Jungle:** Climbers, ambush from trees/vines, poison (vanilla debuff only).
- **Snow/Desert/Ocean:** Weather-flavored vectors: sinkholes edges, sand flies, pirates (vanilla pirate roster reuse) in Era2+.
- **Dungeon:** Door-seekers. Perfect pathing to closed doors, high Breaker priority.
- **Moon Court (Era5+):** Mixed elite, ignores first retreat threshold, applies pressure to Warden NPC.

Faction sub-meter decides which faction probes/raids. Player actions in a biome raise that faction.

### Roles (assigned on spawn, not by enemy type alone)
Any vanilla mob can be promoted to Probe/Scout. Role changes AI weights, not base stats.

1. **Scout:** Fast, flees at 50%, goal is survive 30s inside town radius. Escape = Intel.
2. **Probe:** Tests a tactic, fights to death to gather data.
3. **Raider:** Standard pressure.
4. **Flanker:** Spawns opposite vector after 60s, targets Beacon/town rear.
5. **Breaker:** Slow, high knockback resist, only role that can damage Doors/Beacons/Heart. Loud audio cue, takes +20% damage from traps.
6. **Skirmisher:** Ranged, kites, targets lights and militia.
7. **Brute:** High HP pool via vanilla enemy choice (not buffed), frontline, panics squad if killed quickly.
8. **Adept:** Caster, applies vanilla debuffs, prioritizes healers/pet summons.
9. **Sap... no — Assassin:** Era4+, targets Warden and injured NPCs, never players hiding in houses. Leaves if Heart >80% and dawn near.

Morale: Squad of 5+ sharing a leader elite. Leader dies -> 40% chance grunts flee (Halo grunt panic equivalent). Brute dies fast (<10s after spawn) -> squad retreat check.

### Adaptation Memory (The Blackboard)
Per Town, per Faction, decay half-life 3 in-game days:

- `ClassKills[melee/ranged/magic/summon/trap/thorn]`
- `VectorDeaths[N/S/E/W/Above/Below]`
- `TimeKills[night/day]`
- `LightKills`: deaths within 8 tiles of light vs dark
- `TrapHits`, `DoorBreaks`, `ScoutEscapes`
- `PlayerDominantClass` (rolling 50 kills)
- `SummonUptime`, `PetPresence`

**How memory becomes behavior (examples, all readable):**
- >60% kills by melee in last 30 faction kills: next raid spawns +40% Skirmishers, Brutes get -30% melee damage tinted blue "wary of blades", Codex tip: "Bring a bow."
- >60% kills from above: next raid +Climbers/Flyers, enters from below/doors.
- Traps killed 80% of east vector: east vector weight -50%, west +50%, unless player builds visible Beacon east (decoy works).
- Summons >50% damage: Adepts prioritize summons, Assassins target summoner.
- Scout escapes twice: faction spends Intel to spawn veiled entry (despawn/respawn 30 tiles inside town, once per raid, Era3+). Player counter: Ward Lanterns reveal veiled spawns.

Resistances are capped, tinted, and listed in Codex. Decay prevents permanent lock-in. If modded damage classes exist, they bucket into closest vanilla class unless mod provides a ModCall tag.

**Retreat/Regroup:** Below morale threshold, squads retreat 120 tiles, heal over 20s out of town sight, then either leave (Calm/Stirring) or re-enter new vector (Frenzy/Hysteria) once. Telegraphed by horn + banner.

## 7. Friendly AI

**Town NPCs:**
- Era1: Flee to houses, lock doors.
- Era2: Injured NPCs crawl to nearest door, heal over day. No permanent death from raids on Stirring (they become "Injured" for 1 day, shop closed). On Hysteria, death possible but respawn is faster and Codex warns.
- Era3: Militia — NPCs you gave a vanilla weapon (via existing town NPC armament mods or our Warden system) take tower/door positions, do not chase, retreat at 30ta HP. Accuracy capped below player.
- All Eras: NPCs avoid Breaker vectors learned from last raid ("they remember the east door broke").

**Summons/Pets (player-owned):**
- Pet scouts: Pet flies to town edge at dusk warning, barks (vanilla sound) indicating vector on minimap ping. Cosmetic + info, no combat buff.
- Summon formation toggle (keybind, default hold): Summons hold within 12 tiles of player vs free chase. Prevents summoner AFK trivializing probes. Learned: if summons wipe a probe in <15s twice, next probe brings anti-air.
- No friendly AI will auto-farm off-screen or break modded progression. Max militia DPS capped at ~15% of a same-Era player.

## 8. Content To Add

### Items
- **Moonlit Codex** (crafted: 10 Lens + 1 Book at Work Bench, Era1): Opens journal UI. Logs probes, adaptations, faction meters, tips. No stats.
- **Hysteria Beacon** (Tile, 8 Wood + 2 Lens + 1 Torch): Placeable. UI-less: right-click cycles Draw (attract raid) / Ward (reduce Breaker dmg in 30 tiles if powered by light) / Off. Can be destroyed by Breakers only.
- **Ward Lantern** (Tile, placed light): Vanilla light + reveals veiled enemies +25% Heart defense aura. Stack-safe, uses vanilla light system.
- **Moonlit Essence** (currency drop from raid mobs/elites, unstackable vanilla trash conversion): Spent at Warden.
- **Memory Shard** (drop from Elites, 1 per elite): Crafting component.
- **Adaptation Shrouds / Cloaks (cosmetic + minor):** Cape variants tinted per faction with small passive: e.g. Crimson Shroud -5% damage from Evil faction only. Fashion-first, not BiS.
- **Probing Banners:** Decorative banners per faction, placeable, show current Intended Vector if scout killed that day (intel reward).
- **Warden's Rifle / Staff (militia weapons):** Low-tier vanilla-stat weapons buyable for NPCs/pets, not strong for players.

No new damage classes. No new boss weapons that out-scale vanilla/modded loot. Rewards are utility, cosmetics, and town tools — avoids power creep in 100-mod stacks.

### Tiles
- Hysteria Beacon, Ward Lantern (placed), Moon Dial (shows Attention phase by hand position).
- No functional storage tiles.

### NPCs
- **The Warden** (1 new town NPC): Unlocked after surviving first Composition Probe. Sells Beacons, Ward Lanterns, Codex upgrades, militia training (one-time purchases that improve NPC flee/militia behavior). Sells Moonlit cosmetics for Essence. Has unique house requirement: any valid house + Beacon placed within 50 tiles after unlock (soft requirement, tutorialized). Warden is a raid target (Assassin role) but is Injured, not killed, below Hysteria — prevents shop-lock frustration.
- No new shop NPC spam. Modded players already have 30 NPCs; respect cap.

### Enemies (Custom, Minimal)
- 2 elites per major faction (Evil, Hallow, Dungeon, Moon Court) = 8 elite variants: vanilla sprite recolor/tint + aura/banner + role-locked behavior. Uses vanilla AI templates with Blackboard weights. No bespoke boss AI (that's other mods' job).
- 0 new normal mobs. We promote vanilla mobs to roles. This is stack-safe and beachhead-fast.

### UI
- Moon icon top-right (vanilla-map style, not overlapping modded bosses): Attention phase word only (Calm Moon / Stirring / etc.), click opens Codex.
- Raid warning banner center-screen once.
- Minimap pings for pet scout / probe escape. No new minimap replacement.

## 9. Economy & Rewards
- Raid victory: Essence scaled by Era/Difficulty/mobs killed (Era2 Stirring raid ~40-80 Essence). Elite: +1 Memory Shard.
- Warden prices: Beacon 50 Essence-equiv craft + buy upgrade tiers. Cosmetics 100-500 Essence. Militia training 1 Shard each.
- Essence also converts: 10 Essence = 1 Gold Coin equivalent at Warden sell-back (capped daily) to avoid breaking vanilla economy for pure players.
- Adapted elites drop faction banners the first time per faction (collection).
- No locked vanilla loot behind raids. All rewards are on top. A player who disables raids loses nothing essential.

## 10. Config, Multiplayer, Compat

**Config (tModLoader ModConfig, server-synced where relevant):**
- Global: Enable Hysteria raids / probes only / off per world
- Difficulty layer (default Stirring)
- Raid frequency multiplier 0x-2x
- Allow NPC injury/death from raids (default: injury only)
- Allow Breaker tile damage (default: doors/beacons only, never essential blocks)
- Max concurrent raid mobs (performance)
- Blacklist: per-enemy-type disable (for modded bosses/minions that misbehave)
- Compat toggles: Respect modded NPC cap, Use modded boss detection, Bucket modded damage classes

**World vs Player memory:** Memory is *world* (town) level. In multiplayer, it's server authoritative. Clients send only player actions; server spawns/AI/blackboard ticks. No client-side raid spawning. Join-in-progress syncs Codex summaries, not full blackboard history (recomputed from decayed aggregates + summary flags).

**Multiplayer rules:** Raid cap scales sub-linearly: +2 mobs per extra player, max +8. Vectors +1 per 3 players. Retreat thresholds use squad leader. If host disconnects, raid pauses/despawns safely. PvP damage from adapted resistances does not apply player-to-player.

**100+ Mod Stack Safety — Hard Rules:**
1. No hard references. All hooks via ModCall / reflection / optional weak types, wrapped in try/catch with blacklist fallback.
2. Enemy promotion: whitelist vanilla + modded types that inherit vanilla enemy AI classes or are flagged by ModCall `RegisterEnemy`. Default-deny unknown modded bosses/minions/pets (config: "Promote modded mobs" off by default).
3. Respect NPC cap mods (Many More Mobs style): query cap via hook, never assume 20. Town clusters defined by pylon/housing proximity, not NPC count alone.
4. Performance: Blackboard tick 1x/sec per town, AI role decisions throttled to 0.5s staggered, max 28 raid mobs server-alive, probes despawn after 90s. No per-frame scans for traps/lights — 90s cache.
5. Never move/delete player tiles except Doors/Beacons under Breaker rules. Never touch wiring/chests/autosorters. If a mod provides a "protected tile" tag via ModCall, obey it.
6. Damage buckets: unknown modded damage -> "Other", never blocks adaptation; adaptation cap still applies, just less targeted.
7. All custom content uses vanilla rarity tiers matching Era, so modded loot tier lists (e.g. rarity sorting mods) don't break.

## 11. Phased Roadmap: v0.1 to 1.0

### v0.1 Foundation (Ship Alone)
Blackboard skeleton, Town detection (housing cluster + pylon), Scout/Composition probes Era1-2, Codex UI (log only), Attention meter, Config (on/off, difficulty), Calm/Stirring only. Promote vanilla mobs only. No raids yet — probes teach.

*Exit criteria: 20h vanilla playthrough with no errors, probes readable, multiplayer spawn sync works.*

### v0.2 First Raids
Night raids Era2+, roles Raider/Flanker/Breaker/Scout, Town Heart, retreat, rewards Essence, Beacon tile (Draw mode only), Ward Lantern. Warden NPC (basic shop).

### v0.3 Learning Loop
Full adaptation memory (class/vector/trap), resistance tints capped 20%, mid-raid pulse adaptation, Intel Points / scout escapes, decoy beacon logic, Codex tips. Morale/panic on leader death.

### v0.4 Eras 3-5 + Friendly AI
Hallow/Dungeon/Jungle factions, veiled spawns + Ward counter, NPC injury + militia positions, pet scout pings, summon hold formation, elite variants (4). Allied factions Era4.

### v0.5 Steam/QoL + Stack Hardening
ModCall API doc, blacklist UI, modded boss/power fallback refinement, performance profiler pass, localization-ready strings (no hard-coded faction names referencing other mods), config presets (Vanilla / Hardcore Town Defense / Relaxed).

### v0.7 Content Era
All 8 elites, Moon Court, cosmetics/shrouds, Probing Banners, Moon Dial, beacon upgrades, Aftermath endless opt-in raids Era6.

### v0.9 Balance & Accessibility
Difficulty tuning with vanilla-only speedruns, colorblind-safe tints (icon + text, not color alone), reduced-motion warning banner option, "Probes Only" mode polish.

### v1.0 Ship
Full Mod Workshop page, in-game tutorial quest chain via Warden, achievement hooks (vanilla achievements only), final compat test matrix: vanilla-only, QoL stack, large boss/rework stack, high-NPC-cap stack. Performance budget certified: <2ms/frame server tick on raid peaks.

**Cut triggers:** If v0.3 adaptation reads as opaque in playtest, cut resistances entirely and keep composition/vector only. If Breaker tile damage causes grief reports, ship v1.0 with Beacon-only damage. If modded promotion causes instability, ship vanilla-only promotion and keep API for other mods to opt-in.

## 12. Top Risks

1. **Opacity:** Adaptation must be seen, not felt as cheating. Mitigation: Codex tips before raid, tints, callouts, decay.
2. **Grief perception:** Any tile damage = distrust. Mitigation: whitelist doors/beacons, never essentials, config off.
3. **Stack perf/desync:** Mitigation: server cap, throttling, default-deny modded promotion.
4. **Raid fatigue:** Mitigation: guaranteed rest day, manual trigger, probes-only mode.
5. **Summoner/magic trivializing:** Not a bug — adaptation is the answer, with caps so it never hard-counters.

**Design intent in one line:** Build a town worth probing, survive its exams, read what the Moon learned, and change one thing before the next night.
