# Moonlit Hysteria — Seat 6: Balance & Playtest Plan

**Role:** Balance and Playtest Lead
**Last updated:** Planning Phase 0

This is the tuning bible. If a feature cannot be expressed in numbers, logged in a playtest, and turned off by a player, it does not ship in v1.

### Core Tuning Philosophy

1.  **Unreadable = Unfair.** Every raid must be telegraphed 10-20s in advance with a readable reason: "They learned your west gate is soft."
2.  **Adaptation counters *tactics*, never *identity*.** We counter "you always stand on the roof and snipe from the east." We never make a player's main weapon type useless, never make enemies immune to a damage class.
3.  **No HP/Damage Padding.** Difficulty scales count, composition, coordination, and timing. A Frenzy raid is 2x smarter and 40% more numerous than Calm. It is not 300% HP.
4.  **Death is Information, Not Punishment.** Losing should teach and relieve pressure. Winning should increase pressure.
5.  **Builder Immunity is Sacred.** The mod must never destroy blocks, chests, wiring, storage, or teleport pads. Entry points are *gaps in defenses*, not permission to grief.
6.  **Mod-Agnostic by Default.** We do not read other mods' HP, damage, or wealth values. We read only vanilla signals: kills, deaths, time, era progression, NPC count, and player self-reported Hysteria level. This is the only way to survive a 100+ mod stack.

---

### 1. The Attention System (The Brain)

A single global float: **Attention 0 - 1000**. This drives probes, raid frequency, and composition intelligence. It is *not* shown as a number. It's shown as Moon Phase icons in the corner: Calm -> Stirring -> Nervous -> Hunted -> Hysteria.

#### Gain Events

| Event | Gain | Notes |
| :--- | :--- | :--- |
| Kill a Probe enemy | +35 | This is the main loop. Probes are meant to be killed and studied. |
| Kill a Raid enemy | +8 | Raids finishing shouldn't spike attention further. |
| Kill a normal night enemy near town (within 80 tiles of a housing NPC) | +3 | |
| Kill a boss first time | +150 | Triggers era shift check. |
| Player death within town bounds | -120 | See Rubber-Banding. |
| Housing NPC death | -60 | Stacks, see below. |
| Raid repelled with <20% town NPCs damaged | +75 | A bloodless win is provocative. |
| Raid fails / enemies retreat alive | -40 | The world thinks it won by retreating. |
| AFK at town, no kills for 5 min | -5 / min | Prevents farming by doing nothing. Floor is 0. |

**Era Floors (Minimum Attention):** Attention cannot decay below a floor based on progression. This prevents hardmode players from steamrolling back to Day 1.
Era 0 (Pre-Eye): 0 | Era 1 (Pre-Hardmode): 100 | Era 2 (Early Hardmode): 250 | Era 3 (Mechs): 400 | Era 4 (Plantera+): 550 | Era 5 (Lunar+): 700

#### Decay
**Base Decay: -1.2 per second when no combat has occurred in town bounds for 30s.** (i.e., -72/min). This is the "they lose interest" timer.

**Decay Modifier by Hysteria Level:**
Calm: x1.5 decay | Stirring: x1.0 | Frenzy: x0.7 | Hysteria: x0.4

**Thresholds for State:**
0-149: Calm | 150-349: Stirring | 350-599: Nervous | 600-849: Hunted | 850-1000: Hysteria Peak

**Probe Trigger:** When Attention crosses *upward* through 150, 350, 600, 850, queue a probe wave within 60-180s of in-game time (not during boss fights/events). Probes do not repeat on re-crossing until Attention has fallen 100 points below that threshold.

#### Anti-Exploit Rules
*   Kills by passive traps/turrets count for **25% gain**. Kills by summons/pets count for **50%**. Kills by player direct weapon = 100%. This prevents a dart-trap farm from generating infinite Hysteria.
*   Same enemy type killed >20 times in 2 minutes has diminishing gain: 100%, 50%, 25%, 10%. Cap probe attention farming.
*   Attention gain is capped at +250 per in-game night.

### 2. Probes: The Learning Mechanic

Probes are small, obvious, non-lethal test groups. 3-7 enemies. Defined by purpose, not just spawn.

**Probe Types (rotate, do not repeat same type twice in a row):**
1.  **Vector Probe:** Spawns from one side only. Tests which direction player kills from first.
2.  **Altitude Probe:** One grounded group, one flying/wall-climbing group at different heights.
3.  **Range Probe:** Mix of melee rushers and ranged enemies staying at max range. Logs average player kill distance.
4.  **Target Probe:** Enemies ignore player for 5s and path toward nearest housing NPC. Logs NPC defense response time.
5.  **Retreat Probe:** 1 enemy takes 50% damage, then retreats / despawns at map edge. If it "escapes," next raid where it appears gets +15% move speed and others follow it.

**What We Log Per Probe (the Blackboard):**
*   Time to first kill, time to clear
*   Spawn side of 80% of player kills (N/E/S/W/Above/Below)
*   Player damage source category of killing blow: Melee / Ranged / Magic / Summon / Trap / Other (from vanilla damage class, modded classes fall to "Other")
*   Did player use a mount / grapple / teleport away? (Y/N)
*   Did a town NPC deal >20% of probe damage? (Y/N)

We store the last **5 probe results** in a rolling memory. Adaptation uses the majority/interquartile trend, never a single outlier.

### 3. Raids: Size & Frequency

#### Raid Points (RP) Formula
We do NOT use player wealth or gear score. Modded players break this instantly.

`Base RP = Era Base (see table)`
`+ (Housing NPCs - 3) * 4` (more town = bigger target, cap +60)
`+ (Attention / 10)` (0-100 bonus)
`x Hysteria Multiplier`

Cost per enemy: Crawler 1 RP, Flyer 1.5 RP, Ranged 2 RP, Elite/Adapted 3 RP, Mini-Boss (1 per raid max) 8 RP

**Raid Size Table (Base RP before NPC/Attention bonuses):**

| Era | Calm (x0.6) | Stirring (x1.0) | Frenzy (x1.3) | Hysteria (x1.7) |
| :--- | :--- | :--- | :--- | :--- |
| 1: Pre-Hardmode | 12 | 20 | 26 | 34 |
| 2: Early Hardmode | 20 | 34 | 44 | 58 |
| 3: Mechs | 30 | 50 | 65 | 85 |
| 4: Plantera+ | 44 | 72 | 94 | 122 |
| 5: Lunar+ | 60 | 100 | 130 | 170 |

For reference: Era 3 Stirring at 150 Attention with 8 NPCs = 50 + 20 + 15 = 85 RP = roughly 40-50 basic enemies. That's a real night, not a bullet sponge.

**Hard Caps:** Max simultaneous raid enemies on screen = Era Base Cap (Era1: 15, Era2: 20, Era3: 25, Era4: 30, Era5: 40) x Difficulty who-cares, this is a performance cap. Ultra-modded stacks already push entity limits. We never exceed vanilla cap +10.

#### Frequency & Pacing
No raid may trigger unless ALL are true:
1.  Nighttime (after 7:30 PM vanilla time)
2.  No boss fight active, no lunar portal, no invasion event (Blood Moon counts as a 50% chance to *replace* raid, not stack)
3.  Player is within 100 tiles of at least 1 housing NPC (it attacks towns, not random surface camps)
4.  Cooldown elapsed

**Cooldown (in-game nights):**
Calm: 4-6 nights | Stirring: 3-4 nights | Frenzy: 2-3 nights | Hysteria: Every night possible, but max 2 nights in a row, then forced 1 night off.

**Intensity Pacing (within a night):** Wave system. Wave 1 = 40% of RP. If Wave 1 cleared in <45s, Wave 2 arrives in 20s and is +20% RP (they're emboldened). If Wave 1 takes >3min, Wave 2 arrives in 90s and is -20% RP (they're hesitant). Next raid's cooldown adjusts +/- 1 night based on this.

**Early Warning:** 15s before Wave 1 spawns, screen edge arrows + distinct audio cue + text: "The Hysteria gathers to the East..." This is non-negotiable for accessibility. Raid spawning silently in your house is a fun-killer.

### 4. Adaptation: Speed, Decay, and Limits

Adaptation is stored in 3 slots. The world can only exploit **one major adaptation at a time** in a raid.

**Learning Speed:** An adaptation is only applied after **2 probes** show the same pattern. Minimum 1 in-game day between learning and applying. This prevents instant hard-countering.

**Adaptation Pool (counterplay-first):**
*   **They learned you camp the roof:** +30% more flyers/wall-scalers, spawn at roof level.
*   **You always fight from the West:** Next raid spawns 70% West, but the *following* raid flips East. Telegraphed.
*   **You burst down melee rushers fast:** Next raid leads with 5s of ranged suppression from max range, then rushes. Counters burst, rewards positioning.
*   **Summons are doing most of the work:** Enemies split focus: 30% target summons minions specifically to try to break formation. We never hard-nerf summon damage.
*   **NPCs are undefended:** Target Probe becomes Raid priority: 3 rushers rush nearest housing NPC house.
*   **Player teleports away from probes:** Enemies learn to cut off teleport pad area (spawn *around* it, not on it) and one flyer camps.

**Adaptation Decay / Forgetting:**
Every adaptation has a **Memory Strength 0-100**, starts at 60 on learned.
*   Decays -10 per in-game day with no relevant probe.
*   Decays -25 instantly if the raid that used it is repelled with >70% enemies killed quickly (<2 min Wave 1).
*   At <20 strength, adaptation is forgotten and removed from slot.
*   Player can force forgetting by *changing tactics* for one probe: e.g., if camped-roof is learned, fight the next probe on the ground. We log this and accelerate decay.

**Hard Limit:** Adaptation can modify composition by max +/-40% and spawn position by max 70/30 split. It can NEVER increase enemy speed >+20%, damage >+15%(in Frenzy/Hysteria only), or HP at all. That last rule is locked.

### 5. Rubber-Banding: Death & NPC Loss

We will tune this to be *felt* but not *exploitable*.

**Player Death (in town bounds during probe/raid):**
*   Attention -120 (see above)
*   **Grace Period: 1.5 in-game days** (36 min real time approx) with no new raid. Probes also paused for 1 day.
*   Next raid RP -25%, rounded down.
*   This is a *one-time* relief. Chain-dying cannot stack grace beyond 2 days total. Suicide-farming to keep attention at 0 is defeated by Era Floors.

**Player Death (outside town):** Attention -40. No grace period. Dying in the caves shouldn't save your town.

**Housing NPC Death during Raid:**
*   Attention -60 per NPC, Grace +0.5 day per NPC death (max +2 days).
*   **Town Morale Effect (visible):** Surviving NPCs get a "Shaken" buff for 1 in-game day. They stay indoors longer in the day and move 20% slower. Friendly AI adaptation is paused. This is readable feedback without killing town function.
*   If 3+ housing NPCs die in one raid: **Immediate Retreat.** Remaining raid enemies flee. Next raid is delayed 3 nights, RP -40%. The town is functionally broken; the world gloats and goes home. This prevents death spirals.

**Win Rubber-Band (the other direction):**
Repel a raid with zero NPC deaths and zero player deaths: Next cooldown -1 night (min 1), next probe is a Vector Probe from the side you *didn't* defend. Success breeds faster, harder tests.

### 6. Rewards (Must Not Be Power Creep)

Raid rewards are about *information and breathing room*, not gear that bypasses progression.

**On Repel:**
*   **Moonshard:** Crafting material used *only* for Hysteria-specific town utilities: warning bell (increases warning to 30s), sentry totem (summons a town pet that does 1 damage but logs probes even if AFK), warding lantern (blocks raid spawns from one side, recharges daily). No weapons/armor.
*   **Coin Purse:** Scales with Era (Era1: 5g, Era3: 25g, Era5: 150g) * Difficulty multiplier (0.5/1/1.5/2). Flat, predictable, not wealth-based loot explosions.
*   **Guaranteed Drop:** 1x Healing Potion variant or 1x Town Healing item (buffs NPC regen for a day). Counters attrition.
*   **Reputation:** Town NPC happiness +2 for 1 day. They feel safe.

**On Retreat / Failure:** No loot. Enemies that escape grant the world an "Escaped Survivor" memory (see Retreat Probe). This makes failure *create* smarter enemies next time, which is our core loop.

**First Repel Per Era:** Unlocks a cosmetic banner / town decoration. Pure vanity, zero stats. Playtesters need a trophy that doesn't break balance in a 100-mod stack.

**Cut in v1:** Unique raid-only weapons/armor. In a modded ecosystem, they either are useless or become mandatory. Both are bad.

### 7. Difficulty Presets: Calm / Stirring / Frenzy / Hysteria

Player-selectable globally, changeable anytime via in-game UI (not world-locked). Default = Stirring.

| Setting | Raid RP x | Cooldown | Decay x | Probe Frequency | Adaptation Speed | Damage Mod |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Calm** | 0.6 | 4-6 nights | 1.5 | Rare (every 3-4 days) | Needs 3 probes | 0.85x |
| **Stirring** | 1.0 | 3-4 nights | 1.0 | Normal (every 2 days) | Needs 2 probes | 1.0x |
| **Frenzy** | 1.3 | 2-3 nights | 0.7 | Frequent (daily chance) | Needs 2 probes | 1.1x |
| **Hysteria** | 1.7 | 1-2 nights | 0.4 | Constant (probe after every raid) | Needs 1 probe if trend is strong | 1.15x |

**Design Intent:** Calm is for builders and first-time players. It should feel like occasional Blood Moon lite. Hysteria is for veterans who want a nightly war and *fast* learning. The difference is primarily frequency and intelligence, so a Calm player who cranks to Hysteria mid-raid will instantly feel the world get smarter, not just tankier.

### 8. Accessibility & Builder-Friendly Options

All toggles in the mod config, effective immediately, no world reset.

1.  **Builder Mode: [Off / On]** When ON, raids cannot trigger if the player has been in the Builder/placing blocks state for >80% of the last 3 minutes, or if player is AFK in a safe house with no kills. Probes are replaced by a text log entry. This is separate from AFK detection.
2.  **Raid Warning Time: [10s / 20s / 45s]** Default 20s. 45s is for builders who need to get to their arena.
3.  **Disable Targeting NPCs (Hardcore Townsfolk):** Default OFF. When ON, enemies never intentionally target housing NPCs. Raids are player-only. For players who hate escort/defense frustration.
4.  **Reduce Flashing / Screen Shake:** Removes red vignette at Hysteria Peak, reduces persistent audio drone.
5.  **Colorblind Spawn Icons:** Direction arrows use shape + icon (sword/flyer/ranged) not just color. Each raid wave announces composition in text chat (can be toggled to log only).
6.  **Pause on Boss:** Default ON. No raid/probe spawns during any boss fight. Non-negotiable. Can be turned off by maniacs.
7.  **No Surprise Spawn in Houses:** Default ON. Enemies get vanilla pathfinding and will not teleport inside player-placed blocks, use wiring, or break doors. They spawn outside and enter through legitimate gaps. This prevents storage griefing entirely.

**Town Defense Assistance (Friendly AI tuning):**
Town NPCs and pets get smarter *only* in these safe ways: They retreat inside houses earlier when a raid warning sounds, they cluster healers near housing, and pets prioritize attacking flyers if player is grounded. They do NOT pathfind through complex player bases, use teleport pads, or trigger traps on their own. Smarter = better positioning at spawn, not AI heli-drops.

### 9. Metrics to Log in Playtests

We log to a local CSV per session. No telemetry in shipped mod without opt-in.

**Per Probe/Raid Event:**
`timestamp, era, hysteria_level, attention_start, attention_end, probe_type, rp_budget, enemies_spawned_by_type, spawn_sides[], wave_clear_times[], player_deaths, npc_deaths, player_damage_dealt_by_class%, summon_damage%, trap_damage%, adaptation_applied, adaptation_strength, player_position_avg_height, retreats_escaped`

**Per Session:**
Total playtime, nights survived, raids triggered/skipped (and why - boss fight? cooldown?), build-mode triggers, time-to-clear distribution, most common fun-killer survey response (1-5 rating after each raid via in-game popup - optional).

**Successor Metrics We Watch:**
*   **Time to First Raid:** Target 30-50 min in Era 1 Stirring for a normal player. <15 min = too aggressive. >90 min = invisible mod.
*   **Probe Clear Rate:** Target 85% clear for Stirring Era 1-2. If probes are wiping new players, numbers are wrong.
*   **Raid Clear Rate:** Target 70-80% for Stirring matched era. 95%+ = too easy or farmable. <50% = oppressive.
*   **Death Location:** If >60% deaths are during Warning phase or Wave 2 surprise, our telegraphing is broken.

### 10. Playtest Scenarios

We do not "just play around." Every test has a pass/fail criteria.

**A. Vanilla Progression (3 testers, solo, Stirring)**
Full playthrough Era 1 to Era 3 (Mechs down). Extreme focus: Did raids interrupt boss prep? Did adaptation feel fair? Pass if: tester can name *why* the last raid composition changed without looking at logs.

**B. The Builder (1 tester, Calm, Builder Mode ON)**
Spends 3 in-game days building a large town, no fighting. Pass if: Zero raids trigger during building, probes are logged silently, town is intact. Fail if any block/chest is disturbed.

**C. The Fortress (Traps/Turrets)**
Town is 90% automated lava/trap killbox. Player stands AFK. Pass if: Attention does NOT farm to 1000. Trap kill gain at 25% + diminishing returns must keep it below 400 over 3 nights. Raid fails to learn a cheap exploit because trap damage logs as "Other."

**D. The Summoner Stack (Ultra-Modded Simulation)**
Simulate 100+ mod stack by: max NPCs (25+), player with high summon count, weapons with 50k+ DPS vs vanilla bosses, insane mobility items. Pass if: Raid size is *not* scaled by DPS/wealth, probe takes >10s to clear (summons don't instant-delete it), performance stays <5ms AI tick overhead, no crashes from unknown damage classes.

**E. The Speedrunner / Death Loop**
Kill yourself repeatedly in town to farm grace periods. Pass if: Era floor prevents easing below Era-appropriate pressure after 5 suicides. Grace does not stack beyond 2 days.

**F. Multiplayer Chaos (2-4 players)**
One builder, one fighter, one AFK. Pass if: Attention is global (not per-player), raid targets housing area not a specific player, warning goes to all players, builder triggering Builder Mode does not fully disable raid if fighter is actively fighting in town.

**G. The Boss-Block Test**
Start a boss fight 2 minutes before raid warning. Pass if: Raid is postponed, not stacked, and rescheduled the *next* night, not immediately after boss dies (prevent post-boss ambush).

### 11. Fun-Killer List & Early Warning Signs

Ranked by "will cause uninstall in one session."

**1. The Unfair Ambush**
*Raid during boss, during event, or spawning inside your house/storage.*
Warning sign in test: Tester says "where did they come from?" or reports deaths with no warning logged. **Fix:** Hard rule #3, +20s warning. No exceptions in v1.

**2. The Hard Counter Lockout**
*Adaptation makes your build useless (e.g., all flyers vs. grounded melee, all ranged vs. short-range).*
Warning sign: Player damage-by-class in logs shows one class dealing <10% in 2 raids in a row. **Fix:** Composition cap +/-40%, adaptation needs 2 probes, player can fight probe differently to decay it. Monitor in Scenario A.

**3. Nightly Weariness / No Breathing Room**
*Raids every night become a chore, player can't expore/build/grind.*
Warning sign: Cooldown logs show 3 raids in 3 nights on Stirring, or tester turns mod difficulty to Calm mid-session. **Fix:** Cooldown table, max 2 nights in a row on Hysteria, forced off-nights.

**4. Probe Insta-Delete (Invisible Learning)**
*Summons/traps/modded AoE deletes probe in 2 seconds before it can log anything useful, adaptation becomes random.*
Warning sign: Median probe clear time <15s in modded test (Scenario D). **Fix:** Probes spawn spread out over 10s at map edge, not clumped. Logging uses spawn-side and player position even if kills are instant. If still <5s, we log "Overwhelming Force" and apply a milder composition adaptation instead of position.

**5. NPC Death Spiral**
*Raids kill NPCs -> town morale crashes -> more deaths -> player quits.*
Warning sign: >2 NPC deaths per raid on Stirring. **Fix:** 3-death retreat rule, NPCs retreat earlier on warning, Disable Targeting NPCs option. NPCs are morale meters, not damage sponges. Also, town NPCs get a *vanilla* respawn timer check - we don't accelerate it.

**6. Rubber-Band Rewarding Death**
*Dying on purpose feels better than winning.*
Warning sign: Any tester suicides intentionally during test D/E. **Fix:** Era floors + grace cap. Dying should feel like relief, not a strategy.

**7. Readability Failure**
*Player can't tell why they're being punished. Feels like random difficulty spikes.*
Warning sign: Post-raid survey <3/5 on "I understood why that raid happened." **Fix:** Every raid announces its adaptation in chat on spawn if applied: "They remember you sniped from the west roof..." This text is our #1 fairness tool. Ship it.

**8. Performance Death on Modded Stacks**
*Our blackboard + pathfinding checks lag a 100-mod game to slideshow.*
Warning sign: AI tick >8ms in profiler during raid with max entity cap in Scenario D. **Fix:** Logic ticks every 15 frames for adaptation checks, probes capped, no per-enemy pathfinding queries. We cut features before we cut performance.

### 12. What We Cut for v1 (Flagged Risks)

To ship a fun, stable core, we are explicitly cutting:

1.  **Morale/Panic Systems for Enemies:** Leader death panics, squad retreats based on HP%. Too complex to tune, too easy to cheese with AoE. Replace with simple Wave Pacing (above).
2.  **Wealth/Population-based Raid Points:** Broken by modded stacks. We use Era + NPC Count (capped) + Attention. That's it.
3.  **Learning Player Builds:** We do NOT scan chests, storage, or wiring to find weaknesses. That is griefing-adjacent and terrifying to players. We learn from *combat behavior only*.
4.  **Persistent World Memory Across Worlds:** Learnings are per-world, stored in WorldData. No cross-world meta-progression in v1.
5.  **Friendly NPC Offensive AI Rework:** Town NPCs will position and retreat smarter. They will not become combat units with complex GOAP. Pets get targeting priorities only.
6.  **Dynamic Boss AI:** We never touch boss encounters. Raids pause during bosses. Boss reworks belong to other mods, and stacking them is where balance goes to die.

**v1 Ship Criteria:** Scenarios A-G pass, Raid Clear Rate in target band for Era 1-3 Stirring, zero storage/block griefing reports, median probe clear >20s in both vanilla and modded tests, and 80% of playtesters can correctly guess the adaptation reason after a raid.

If we hit those, we have a mod that feels smart, fair, and alive — without punishing the builder who just wanted a quiet night in their town.
