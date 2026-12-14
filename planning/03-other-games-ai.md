# Seat 3: Systems Researcher — Steal List for Hysteria

Internal research only. None of these names, mechanics labels, or source games ship in-product copy. What we steal is *behavior*, reskinned entirely in Terraria terms.

## Framing Opinion

We are not building smarter enemies one-by-one. Terraria with 100+ mods already has enemies with HP/damage padding, extra projectiles, hyper speed, and 70 modifiers. If we just add per-enemy brains, we will: A) collapse under modded bosses/zombies with custom AI we don't own, B) tank performance, C) be unreadable.

**The steal that matters is the layer above the enemy: a Director + Town Memory + Squad Blackboard.** Vanilla/modded NPCs keep their attack patterns. We control *when, where, in what mix, for how long, and what they learned*. That's fun, readable, mod-agnostic, and cheap.

Do NOT steal full GOAP, full Nemesis army, or a mandatory calendar horde night. They are expensive, anti-builder, and will break in multiplayer / modded spawns.

---

## 1. Left 4 Dead — AI Director (Intensity Graph)

**Mechanic:** Director tracks player stress / recent damage / kills / downtime. Builds intensity: Build-Up -> Peak -> Relax -> Build-Up. It spawns *more often*, not *stronger*, during peaks, and deliberately leaves lulls so players loot, heal, rebuild town. It also varies Horde / Specials / Wanderer events.

**Why it's fun:** Pacing. Terraria nights are binary: nothing, then endless zombie drip. A director creates stories: "we held the west wall, then silence, then they came from the tunnels."

**Terraria translation:**
- Global `HysteriaIntensity 0-100` per player party / per valid Town cluster, *not* per world second.
- Inputs: damage taken in last 60s, kills, NPCs endangered, player underground vs. surface town, time since last raid, progression era.
- Outputs: spawn weighting and raid trigger checks only. We never touch HP/damage. Peak = spawn interval halved, composition shifts to probing mix. Relax = suppress *event* spawns for 90-180s, keep ambient biome spawns.
- Visual language vanilla-readable: wind picks up, music-adjacent cues via particles/sound at Town Heart, enemies get a visible "probing" vs "raiding" state tint? No — use behavior: probing enemies peek, shoot doors, retreat. No UI bar needed, maybe a subtle moon phase icon at town.

**Cost: Low. This is THE core.**
Implementation: One GlobalPlayer + Town tracker ticking 1/sec, modifies spawn rate via `Player.Zone` checks / custom spawn attempts. Syncs easily. Works with modded enemies because we don't rewrite them, we schedule generic spawn attempts in slots near town perimeter.
Risk: Modded spawn blockers / Calamity biome locks. Mitigate: director is advisory; if custom spawns are blocked, fall back to vanilla pool. Never force-spawn inside walls/housing.

**Verdict: S-Tier. Build first.**

## 2. RimWorld — Storyteller + Raid Points

**Mechanic:** Raid Points calculated from colony wealth + population, modulated by storyteller personality (Cassandra = spikes and calm, Phoebe = long calm, Randy = chaos). Enemies arrive with points budget, pick composition, sapper vs frontal, can retreat if beaten. Colonists learn, get traumatized.

**Why it's fun:** Rubber-band without cheating. Rich/powerful towns get *interesting* threats, poor towns aren't stomped. On/off phases make rebuilding nodes matter.

**Terraria translation:**
- `TownPressure` = sum over valid Housing: NPC count + placed "defensive value" is a trap. Do NOT count chest wealth, wiring, or furniture value — that punishes builders and looters, and 100-mod stacks make wealth meaningless.
- Instead: Pressure = Town NPCs present + Bosses defeated (era) + Nights survived in era + recent player deaths avoided? Classic formula.
- Storyteller personality per world seed, selectable at world creation secretly: **Calm / Classic / Chaotic** — but this maps to our Difficulty layer Calm/Stirring/Frenzy/Hysteria separately for *behavior*. Keep two axes: Storyteller = pacing (how often), Difficulty = adaptation depth (how smart).
- Enemies spend points on *roles*, not stats: 1 Probe Zombie, 3 Skeleton Archers, 1 Flying Harpy (entry test), etc.

**Cost: Low-Medium.**
Wealth calculation must be dirt-cheap: snapshot at dawn/dusk, never tick per item. Per-Town, not global, so a player base in jungle doesn't punish a beach town.
Risk: Modded NPCs count as population. Cap effective NPC count at, say, 12 for points math. Modded bosses advancing eras early — use vanilla progression flags + difficulty mode flags, take the *earlier* era, never later.

**Verdict: S-Tier. Steal points + personality, reject wealth.**

## 3. Halo — Species Identity, Morale, Squad Blackboard

**Mechanic:** Elites are proud leaders, Grunts panic if leader dies, Jackals shield, Hunters are slow tanks. Shared squad blackboard: leader dies -> morale drop -> flee/berserk by type. Combat identity is readable in 2 seconds.

**Why it's fun:** Counterplay is identity-based. You don't need a tooltip; you see a shield wall and flank, you kill the banner carrier and the horde breaks.

**Terraria translation:**
This is where 2D shines over porting GOAP.
- Each vanilla enemy *family* gets one readable identity trait layered on top: Skeletons hold formation / target NPC housing first; Zombies push doors / grapple furniture (no destruction); Flying = roof testers only; Worms = ground penetration testers only; Casters hang back and take 2-tile high platform routes.
- **Leader flag:** One spawned "standard bearer" per raid wave (visually: carries campfire/torch, vanilla item draw, no new sprite needed v1). While alive, squad Cohesion high: they advance together, don't retreat early. On death: nearby squad checks morale — low-morale types scatter/retreat, high-morale (Veteran skeleton) berserks. Immediate, readable payoff for sniping.
- Retreat is not defeat: retreating enemies run to spawn edge, despawn, *remember* route. Feeding the memory system.

**Cost: Medium.**
Per-wave/per-town blackboard object in ModSystem (not per-NPC GOAP). Enemy hooks: `GlobalNPC` for retreat AI override only when flagged by a raid. Must whitelist behaviors by NPC type family via `TryGetInStandardNPCTypeArray` patterns, else modded enemies just ignore morale — fine, degradation is graceful.
Risk: Modded enemies with hard-set AI paths fighting our retreat override. Only apply to vanilla IDs in v1; modded enemies get composition pressure but not morale control.

**Verdict: S-Tier. This is our readable adaptation.**

## 4. FEAR — GOAP-lite Emergent Flanking (Cut Full GOAP)

**Mechanic:** Enemies pick goals (close distance, take cover, flank, suppress) based on squad + environment, reuse plans, radio callouts. Flanking emerges, isn't scripted waypoint.

**Why it's fun:** Enemies feel like a team reacting to *your* wall, not teleporting behind you.

**Terraria translation (cut 80%):**
No goal planner. 2D platforming makes pathfinding brittle, and tModLoader NPC pathfinding is already Tile-scan-hell.

Steal only: **Entry Point Memory per Town.**
- Town divided into 3-4 arcs: West Surface, East Surface, Above (platforms/ropes), Below (tunnels/caves), Interior (through doors).
- When a probe dies, blackboard increments that arc's `TriedAndFailed` + what killed it (player melee, NPC arrow, trap dart, lava, fall).
- Next raid composition weights arcs that succeeded / were untested. If player built a roof and killed all fliers, fliers drop <20% next wave — adaptation is visible.
- Callouts steal: Enemy "shout" particles / chat line? V1: no text. Use sound cue + banner bearer points direction. Cheap audio readability.

**Cost: Medium.** Entry arc detection = spawn quadrant + tile check at death. Trap/lava kill attribution is flaky with 100 mods — use last-damage-type heuristic, never perfect.
Risk: Players feel telepathic spawning. Counterplay signal is mandatory: Probes always precede a raid by one night. You *saw* them test the roof.

**Verdict: A-Tier for Entry Memory. CUT full GOAP / cover / suppress planning.**

## 5. Valheim — Boss-Gated, Base-Triggered Raids

**Mechanic:** Raid list unlocked by boss kills. Trigger is being in your base area. Raids are thematic to boss/biome next progression. You choose to be home or not.

**Why it's fun:** Consent + progression logic. No ambush during boss prep in another biome.

**Terraria translation:**
- Perfect fit. Era gates our raid pools: Pre-Eye, Pre-EoW/BoC, Hardmode, Mech, Plantera, MoonLord. Enemy families unlock per era, never early.
- Trigger: Raid only targets a Town with >=2 valid NPC Housing occupied at dusk, player within ~80 tiles of Town Heart. If player is mining underground, raid becomes a Probe only — they poke NPCs, don't full invasion.
- Thematic pool: Corruption town gets corruption probes, Snow gets ice, etc. If town is in Hallow, they still adapt but composition changes.

**Cost: Low.** We already need era flags. Town Heart = center of most housing tiles, recompute nightly.
Risk: Multiple bases grief formula. Pick *active* town (player + NPCs present), ignore empty houses.

**Verdict: S-Tier. Steal gate + trigger wholesale.**

## 6. Vermintide / Darktide — Role-Based Specials & Patrols

**Mechanic:** Distinct specials each demand a different answer: Disabler (pounce/grab), Assassin (jumps backline), Tank (armored frontal), Horde (swarm). Patrols are avoidable wandering death squads.

**Why it's fun:** Composition is a puzzle you solve with weapons/positions, not a DPS check.

**Terraria translation:**
- Map vanilla enemies to 5 roles: **Pusher** (Zombie), **Shooter** (Skeleton Archer / Goblin), **Flier** (Harpy / Demon Eye), **Tunnel** (Worm / Antlion), **Disabler-lite** (only via grapple-free knockback varients — never hard CC player in PvE mod chaos).
- Patrol steal: Pre-raid "Patrol" wandering just offscreen, shown by dust particles. Skilled player can pick off Banner Bearer early to lower raid Cohesion. Avoiding them = they become the probe.
- Never create a new Hard-CC special. With Fargo/Calamity accessories that break on CC, disabling = grief.

**Cost: Low.** Just a classification table + composition picker. Patrol = normal enemy with blackboard flag.

**Verdict: A-Tier. Roles yes, new specials no.**

## 7. 7 Days to Die — Horde Night + Heat

**Mechanic:** Calendar game stage scales horde strength. Killing/looting generates Heat; screamers spawn if heat too high. Base design is tested on fixed night.

**Why it's fun:** Anticipation loop around building defense for a known test.

**Terraria translation (partial steal, major cut):**
- **Steal Heat, cut Calendar.** Heat = noisy actions near town at night: loud weapon kills, explosions, many lights? Explicitly NOT chest opening, wiring, storage sorting. Those are QoL player sin taxes.
- Heat decays, summons a *Screamer-equivalent*: a single fast probe that flees if not killed, then reports to Director (+intensity, +entry memory). Killing it silently = no report. Noisy kill = full report.
- **CUT mandatory Horde Night.** Terraria players progress at wildly different speeds, are underground for weeks, play modded progression that stretches 300 hours. Forcing a night punishes exploration and will be disabled by everyone. Our raids are dusk-triggered by town presence + director peak, announced by a Probe night before. Anticipation without calendar tyranny.

**Cost: Medium.** Heat attribution with modded AoEs is messy. V1 heat only from vanilla-tagged loud events: explosives, boss spawns near town, >X kills in 60s near town. Keep it forgiving.

**Verdict: B+ Heat/Screamer. CUT calendar.**

## 8. Alien: Isolation — The Stalker Director

**Mechanic:** Two AIs: Director Alien that knows-ish where you are, and Alien that investigates noise/last known position, learns your hiding spots, becomes more reactive, can't be killed — only delayed.

**Why it's fun:** Horror of being learned. Your safe loop stops working.

**Terraria translation (steal concept, reject form):**
- **Steal:** One persistent "Hunter" per era per town — a normal enemy with bonus memory weight. It remembers player's hiding arc (above/below roof), returns next night from that arc, flees to heal when <30% HP. Killing it doesn't end it; it retreats and Director swaps its role (flier -> tunnel).
- **Cut:** Unkillable stalker. Terraria is a loot shooter; unkillable invulnerable enemy will be hated and impossible to balance with modded DPS. Our Hunter is killable, drops nothing special, and its return is the reward / threat.

**Cost: High.** Persistent NPC identity across despawns, multiplayer sync of memory, modded enemy replacement table. Defer to v2 / post-Hardmode era only.
Risk: Becomes a hated HP sponge if we give it stats. We must *not*.

**Verdict: B-Tier. Concept in v2, stats never. CUT invulnerability.**

## 9. Shadow of Mordor — Nemesis Vendettas (Mostly Cut)

**Mechanic:** Enemies who survive you get promoted, remember how you killed their captain, gain traits / immunities, return named for revenge. Army hierarchy.

**Why it's fun:** Personal grudges make the world feel like it remembers *you*.

**Terraria translation (cut to memory only):**
- **Steal:** Survivor memory at *squad* level, not named individual. "West Tunnel Squad knows: player uses arrow traps. Next probe from west carries shielded enemies / flies over." That's our adaptation loop in one sentence.
- **CUT:** Named captains, promotion hierarchy, trait immunity lists, revenge speeches. With NPC cap mods and 100 mods spawning hundreds of enemies, tracking individual nemesis will desync, bloat save, and create Fargo-style modifier hell we explicitly don't want. Immunity traits also kill build diversity — player who finally got a trap working gets told "immune, sorry."
- Counterplay rule: Adaptation must always leave an opening. If they learned traps, they are weaker to direct combat. If they learned roof, ground pushers are thin.

**Cost: If full = Very High. If squad memory = already counted in #4.**

**Verdict: CUT as system. Keep squad memory.**

## 10. Others Worth Mining

**Don't Starve — Hound Waves by Day Count:**
Escalating composition, not just numbers, with warning howl. **Steal:** Warning phase audio/particles one in-game hour before raid. Cost: Low. **A-Tier.**

**Minecraft Mods (Infernal Mobs / Epic Siege) — Negative Lesson:**
Random stat modifiers (speed, regen, explosion) on enemies. Fargo's Enemy Modifiers owns this space already. We must not add modifier RNG. Our adaptation is *tactical and predictable*, theirs is *statistical*. Differentiation. **CUT.**

**Dwarf Fortress / RimWorld Colonist Learning — Friendly AI:**
Steal opposite: Town NPCs learn too. Healer NPC moves toward wounded at dusk (within housing security), Archer NPC repositions to arc that was probed, Merchant locks door. Friendly adaptation mirrors enemy adaptation — story becomes town vs world learning race. Cost: Medium-High, needs NPC movement whitelist, never path through player builds / locked doors. **B-Tier v1.5.**

**Kingdom Two Crowns — Reprisal Waves:**
Destroying a monster portal spawns a revenge wave next night. **Steal directionally:** Destroying a raid's Banner / killing Hunter early triggers a smaller reprisal probe same night. Reward aggression with risk. Cost: Low. **B+**

---

# Ranked Steal-List (Opinionated Build Order)

## S-Tier — Build v1, Non-Negotiable

1. **L4D Director Intensity Graph** — Build-up/Peak/Relax pacing. Mod-agnostic, cheap. The spine.
2. **Valheim Era-Gated Town Trigger** — Boss-gated pools, only when player+NPCs in town. Prevents unfairness.
3. **Halo Morale + Banner Bearer** — Readable squad identity, snipe-the-leader payoff, retreat = memory.
4. **RimWorld Points (Reformed)** — NPC+Era budget for *composition*, storyteller pacing personalities. No wealth punishment.

## A-Tier — Build v1 if time, v1.1 otherwise

5. **FEAR-lite Entry Arc Memory** — West/East/Above/Below/Interior. Tis is our "world learns" promise to player.
6. **Vermintide Role Composition** — Pusher/Shooter/Flier/Tunnel picker. No new CC specials.
7. **Don't Starve Warning + Probe Night** — Always telegraph adaptation 1 night ahead. Readability rule.

## B-Tier — v2 / Era-Late

8. **7DTD Heat + Screamer Probe** — Forgiving heat only, never from storage/wiring/loot. Silent kill = no report.
9. **Alien Isolation Hunter (Killable)** — One persistent-returning role swapped per era. No stat padding, no invulnerability.
10. **Friendly NPC Learning** — Healers/archers reposition to threatened arc. Only safe movement, never break housing.

## CUT — Explicitly Reject

11. **Full GOAP / Cover / Suppression Planning** — Brittle in 2D, perf killer with modded AIs.
12. **Mordor Nemesis Army** — Named captains, immunities, promotions. Replaced by squad memory.
13. **Mandatory Horde Night Calendar** — Punishes explorers/builders/modded progression lengths.
14. **Stat Modifiers / HP-Damage Inflation / Wealth Scaling** — Owned by Fargo/Calamity space, violates our behavior-not-padding pillar.

## Risks Flagged for Seat Leads

- **Multiplayer:** All blackboard state (Director, TownPressure, Entry Memory, Banner) must live in ModSystem with NetMessage sync at dawn/dusk, not per-client GlobalPlayer. Probe/Hunter identity is the desync risk — defer Hunter if needed.
- **Modded Enemies:** Whitelist vanilla families for morale/retreat overrides in v1. Modded enemies participate via composition/points only. Graceful degradation is a feature.
- **Builder Grief:** Hard rule: Never spawn inside housing, never destroy tiles, never target storage/wiring/doors as objectives. Enemies test *entry*, they don't break *builds*. Push doors (vanilla behavior), don't grief.
- **Readability:** Every adaptation must be tellable in one sentence the next morning: "They stopped coming from the roof — the harpies are gone, bone archers from the west instead." If we can't say it, cut it.

**Bottom line:** Steal directors, budgets, morale, and memory. Cut planners, calendars, nemeses, and stat sticks.
