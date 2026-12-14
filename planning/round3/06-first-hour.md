# Moonlit Hysteria — Seat 6: The First Hour

**Scope:** Fresh vanilla world, new player, single-player first. No Calamity, no Thorium, no wiki open. It has to just *work* without bricking the wooden bow they spawned with.

**My take:** The first hour is not a tutorial level. It's a weird neighbor moving in. The player should finish night 1 thinking "huh, the game reacted to me?" not "a mod gave me homework." No modal tutorial boxes. No forced pauses. The Guide talks like a person who lives there and is slightly worried about you.

Everything in-game is lowercase, conversational, and a little funny. Numbers/specs stay exact. Prose in your chat log sounds like chat.

Bad: `Something was watching the town. It ran.`
Good: `uh, something was just watching the town from that tree?? it bolted the second you got close lol`

---

## 1. Core Rules for Hour 1

1.  **No new enemies.** Scout = a vanilla Zombie / Demon Eye / Slime with a director behavior override. Probe = a small vanilla night group the Director sends on purpose. If we can't do it with vanilla sprites, we don't do it in hour 1.
2.  **No punishment raids on night 1.** First probe is capped, telegraphed, and survivable with a wooden sword + torches + a door. Gear Score is measured, we scale to what they actually have.
3.  **No hard adaptation yet.** No immunities, no "your bow does 0 now." First adaptation is a *nudge* (max 15% dodge/speed change) that the game warns about in plain language *before* it matters, and mixing weapons/tools fixes it.
4.  **The player fights normal Terraria first.** Hysteria is background pressure. In the first 10 min we should do almost nothing visible. Let them chop trees.
5.  **Death is vanilla death.** No extra loot loss, no permadeath nemesis in hour 1, no "you failed to stop the scout" game over. Failure just makes the Director back off and later gossip change.
6.  **Every system teaches itself in this order:** See it happen -> NPC says something human about it -> one-line journal entry unlocks -> that's it. No wiki needed.

---

## 2. When Systems Unlock by Era

Don't unlock by real-time clock. Unlock by world milestones the player can feel. Per-player pressure is always capped at the player's *personal* era (see §7 Multiplayer).

| Era | Trigger (world) | What turns ON | What stays OFF / capped |
| :--- | :--- | :--- | :--- |
| **Era 0: Arrival** | World fresh, before Eye of Cthulhu is defeated | 1 Scout only, Journal, Guide gossip, pity timers, light failure grace | No raids, no adaptation evasion, no faction memory beyond "they noticed you're here" |
| **Era 1: Stirring** | Eye defeated OR 3rd night survived, whichever first | First Probes (real directed groups), first light Adaptation telegraph, town pressure memory | Probes still capped at 70% of a normal night wave. No nemesis-lite yet. |
| **Era 2: Established** | Wall of Flesh defeated | Full raids (still capped by town gear), faction memory (towns remember you helped/hurt), friendly AI starts helping hold doors/revive basics | No hard counter-adaptation to a single playstyle. Soft counters only. |
| **Era 3: Hardmode Push** | 1 Mech boss defeated | Nemesis-lite (a vanilla enemy that remembers killing you 2+ times), per-player Director targeting | Still no immunity bricks. Counters are positioning/speed, not "immune to your class." |
| **Era 4: Moonfall** | Moon Lord spotted / late progression | Aggressive director, era identity, all memory systems full | Anti-masochism caps remain. Director never sends a probe it knows will instakill your current gear. |

**Opinionated call:** Era 0 should last a full first hour for a normal new player, and that's fine. Don't rush to Era 1 just because they speedran a shelter. The weirdness is the hook, let it breathe.

---

## 3. Minute-by-Minute: Hour 1, Fresh Vanilla World

Terraria day is ~9 real minutes, night ~7. Assume a normal newbie pace. Times are real-world estimates, not in-game clocks. The triggers are game-state based (`firstTorchPlaced`, `homeTileCount >= 20`, `firstNightApproaching`), not "at 12:34 do X."

| Time | Vanilla Moment | What Player Is Probably Doing | Hysteria Silently | What Player Sees / Hears | What They Learn Without Wiki |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **0:00 - 2:00** Spawn | Guide spawns nearby, player has copper shortsword + guide book | Punching trees, reading controls, dying to a green slime | Nothing. Literally nothing spawns extra. We log: `sessionStart`, `firstKill`. Personal grace timer starts. | Guide idle chatter only if talked to. | This is normal Terraria. Mod isn't grabbing the wheel. |
| **2:00 - 6:00** First Shelter | Crafting bench, wooden sword/bow, torches | Building a box house, maybe a dirt hut, lighting it up | We start counting: lit tiles, enclosed tiles, workbench placed, door placed. No events. If they place 10+ torches, we mark `townRecognized = true` for later. | Nothing new. Guide might wander in. | Lighting/enclosure is registered. No message needed yet. |
| **6:00 - 8:00** Dusk 1 Approaches | Sky goes orange, Guide stops wandering | "oh crap it's getting dark", frantically placing torches, maybe making arrows | `firstNightApproaching` triggers at ~75% day progress. Director picks ONE scout candidate: a vanilla Zombie already spawned by vanilla night logic, or a Demon Eye at night. We do NOT spawn a bonus enemy. | Guide, if player is near home: see script A. | Someone/something is aware the town exists. Normal enemies aren't enough anymore. |
| **8:00 - 9:30** First Scout | Night 1, player inside/near lit shelter | Hiding, peeking out, shooting arrows from doorway | Scout spawns/marks at 42-48 tiles away, on a tree/platform, in light radius edge. It has a behavior: stand still, face player/home, occasionally look around. If player gets within 18 tiles, it flees at +30% speed, despawns at 60 tiles. Drops nothing. Logs `scoutSeen`. | Player sees a normal zombie just... standing there and staring? Or hear Guide say something. Journal unlocks. See Script B. | **Core lesson:** Enemies can watch, flee, and report back. Approaching makes it run. You don't have to kill it. |
| **9:30 - 15:00** Rest of Night 1 | Normal zombies/eyes bang on door | Fighting vanilla night spawns, maybe dying once | Scout is gone. Director is in cooldown. No probe. We count vanilla kills by source (bow vs sword vs fall) for later, but NO adaptation yet. If player died, we set `pityTimer = 1 night`. | Guide morning-after line at dawn if they survived. | Night 1 was vanilla night, plus one weird moment. Death wasn't special. |
| **15:00 - 22:00** Day 2 Morning | Looting, expanding house, maybe spelunking a bit | Normal Day 2 Terraria | Journal entry for Scout is readable now. Guide gossip variant based on outcome: chased it off / ignored it / it fled on its own. (See §5 Failure States). No new spawns. | Guide: "yeah that thing's been telling its friends where you live probably lol" | Your actions yesterday are remembered, at least conversationally. |
| **22:00 - 28:00** Day 2, Prepping | Player has iron/copper armor maybe, a better bow/sword, platforms | Exploring, maybe a tree farm, chest on surface | Director preps First Probe but does NOT fire it yet. It calculates Gear Score: e.g., Wooden Bow (4) + Wooden Arrows = Probe Budget Tier 1. It also checks playstyle mix: if 80%+ kills were bow, it pre-selects a light adaptation telegraph for later. Player sees nothing. | The Guide might drop a casual hint about night 2 if player talks to him at dusk-ish. Nothing forced. | (Silent) They're being measured, kindly. |
| **28:00 - 35:00** First Probe (Night 2) | Night 2 falling, player in shelter | Expecting a normal night | **First Probe fires at ~40% night progress, only if:** player is home/in lit area (>15 lit tiles), not underground, alive, and has at least a workbench + torches. If conditions aren't met, it delays to next night or fires during Day 2 zombie trickle. Size: **Max 3 vanilla enemies** (e.g., 2 Zombies + 1 Demon Eye, or 3 Slimes if day-prone biome). HP scaled to their gear, never above vanilla night HP +10%. They spawn at normal night spawn distance, not on top of the house. | Chat warning from Guide *before* they arrive, with lead time: see Script C. Enemies arrive as a loose group from same direction, which reads as "sent" not "random spawns." | **Core lesson:** Sometimes the night sends a small group on purpose. You get a warning. You can prep. It's not a boss fight. |
| **35:00 - 45:00** Aftermath / Dawn 2 | Player killed probe, or died, or ran inside and waited | Looting, talking to Guide, checking Journal | Journal: Probe entry. Guide reacts to outcome (won / died / hid). Director sets cooldown: no second probe for at least 1 full day+night. If player died to probe, pity timer suppresses next probe until they have better gear or another dawn. | Guide post-fight line and Journal one-liner. | Probes are tests, not punishments. Dying teaches, doesn't spiral. Hiding in a lit house worked and is a valid playstyle, we don't brick it. |
| **45:00 - 55:00** Day 3, Fiddling | Player experimenting, maybe making a bow-heavy loadout | Mining, building farm, shooting slimes | We now have enough kill data. If one damage source is >70% of kills over last 40 kills, we queue **First Adaptation Telegraph** for tonight, but we do NOT apply it yet. We just warn. | Guide/Nurse/Merchant gossip at dusk: see Script D. Journal gets a "heads up" entry. | **Core lesson:** The night notices habits. It'll try to make your favorite trick less free. You should probably mix it up a little. |
| **55:00 - 65:00** First Adaptation Night | Night 3 | Expecting normal night | Light adaptation applies, capped: e.g., if bow-main, night Zombies get **12% chance to sidestep a projectile** (visible flinch animation), *not* immunity. If sword-main, Zombies get **+8% move speed** when in melee range. If magic/torch-main, Eyes dive slightly less predictably (wobble amplitude +20%). Only ONE adaptation per player, only on normal night mobs, only until dawn. Resets if player mixes damage sources next day. | Player sees the dodge happen, Guide comments in chat the first time it triggers: see Script E. | It learned a little, you can adapt back by switching tools for a bit. No playstyle is bricked. Wooden bow still kills, just sometimes misses a dodgy zombie. |

By 60 minutes a normal player has seen: 1 Scout, 1 Probe, 1 warned-about Adaptation. That's the whole first-hour vocabulary. Everything else is just Terraria.

---

## 4. Scripted Moments (Copy Ready To Ship)

All in-game text below follows the voice rule: lowercase, contractions, sounds like a person typing in chat. No fortune-cookie lines.

### Script A — Dusk 1, Guide senses something (only if player is near home)

Trigger: 75% day progress, player within 30 tiles of Guide or home.
Frequency: Once per world, Night 1 only.

> **Guide:** oh you're gonna wanna get inside soon lol night's coming and uh... zombies are already kinda sniffing around?? just make sure you got torches and a door i guess

**Why it works:** It's not a tutorial popup. It's a roommate being like "hey barricade the door."

### Script B — First Scout Seen

Trigger: Scout in view or within 48 tiles for 2 seconds. Scout flees when player approaches to 18 tiles.

Chat (not a popup, appears in chat log + Guide speech bubble if nearby):

> **Guide:** uh?? there's a zombie just standing on that tree staring at us?? okay it just ran off lol guess it didn't like being looked at back

Journal entry unlock (title: `the watcher`):

> ok so one of them showed up, stood there being weird, then bolted when you walked over. pretty sure it was just checking the place out. rude but... noted i guess

**If player kills the scout instead of scaring it:**
> **Guide:** oh wow you just killed the one that was watching?? bold lol hope he wasn't the messenger or something

No loot from scout. Killing it gives same vanilla zombie loot (e.g., shackle chance) — we don't reward or punish specially.

### Script C — First Probe Warning (30-45 seconds before spawn)

Trigger: Probe conditions met (see table). Warning fires, then probe spawns at vanilla distance from same direction.

> **Guide:** hey heads up, there's like a small group headed this way?? not a huge swarm or anything, just... feels different? like they actually came here on purpose?? get your sword ready i guess lol

If player is bow-only so far, add a tailored line (pick ONE):

> **Guide:** also they're coming from the left so maybe don't just stand in the doorway shooting arrows straight out lol just saying

**Design intent:** This is a friend warning you, not a system message. It's in chat, you can miss it and still survive because probe is capped at 3.

### Script D — First Adaptation Telegraph (Dusk, Day 3-ish, BEFORE it applies)

Trigger: One damage source >70% of last 40 kills. Fires at dusk, before night mobs get the buff.

> **Guide:** ngl the zombies have been getting kinda used to you huh?? like every time you shoot em they kinda... dodge a bit?? might wanna hit em with something else tonight or they're gonna keep doing that lol

Journal (entry: `they're learning your tricks`):

> if you only use one thing, they start figuring it out. nothing crazy yet, just a little dodge/speed stuff. swapping weapons for a night usually resets it. you don't have to, it'll just be a bit annoying lol

**No mechanic applies yet.** This is pure telegraph. Player can prep a sword, a yo-yo, flaming arrows, whatever they have.

### Script E — First Time Adaptation Actually Triggers

Trigger: First successful dodge/speed-up from adapted enemy. Fires once per night, in chat.

For bow:
> **Guide:** SEE?? that one just dodged your arrow lol told you they're learning!! he's not immune or anything it just moved, shoot again or stab him idk

For melee:
> **Guide:** whoa that zombie sped up?? yeah they've seen that sword swing like a thousand times, they're just... ready for it now i guess

**Intent:** Player laughs, sees the flinch animation, understands it's a nudge not a wall.

---

## 5. Failure States in Hour 1 (Anti-Masochism)

We need explicit, boring, forgiving outcomes. Masochism is when failure compounds. Here it de-compounds.

| Situation | What Happens | What DOESN'T Happen |
| :--- | :--- | :--- |
| **Player ignores Scout entirely** (stays inside, never looks) | Scout watches for 60s, leaves at dawn. Journal still unlocks with variant: "it watched for a bit then left, weird." Guide: "did you see that thing?? it was just staring?? nevermind lol" | No raid triggered by ignoring. No penalty. |
| **Player kills Scout super fast** | Guide jokes about messenger. Director marks `scoutKilled = true`. Next probe is delayed by 1 extra night (you bought time). | No revenge raid. No bonus boss. |
| **Player dies to normal Night 1 mobs** | Vanilla death screen. Guide at respawn: "oof lol you good?? that zombie had your number huh" Pity timer: Scout won't reappear for 1 night, Probe delayed until after next dawn. | No extra monster health. No "nemesis" targeting a fresh spawn. |
| **Player dies to First Probe** | Vanilla death drops (keep settings). Guide: "okay that group actually got you?? sorry lol they were kinda coordinating and stuff" Director backs off: Next probe won't fire until player has +1 Gear Tier (better armor/weapon) OR 2 dawns pass. Journal notes probe type that killed them. | No-loss-of-progress raid chain. No immediate re-probe at spawn. No loot theft. |
| **Player hides inside all night during Probe** | Probe enemies bang on door / wander lit area edge, despawn at dawn. Guide: "they kinda gave up lol guess the torches and walls worked huh" Journal counts as `probeSurvivedByShelter`. Sheltering is a valid outcome, logged positively. | We do NOT spawn enemies inside walls, underground, or through doors. Shelter playstyle is not bricked. |
| **Player is underground / spelunking all night** | Probe delays. Scout doesn't spawn underground. When player surfaces at dawn, Guide: "you missed all the weird night stuff lol lucky you i guess" | No surface raid teleported underground. No punishment for caving. |
| **Player does zero damage / pacifist-ish run** | Director measures 0 kills. Probe still summons vanilla night mobs, but they prioritize wandering the lit area over attacking (vanilla AI limits). Guide comments they seem confused. Adaptation never triggers (no habit to learn). | We don't force kills. You can hide/cower/build and progress to Day 2. |
| **Player has 100+ mods with crazy weapons** | Gear Score is normalized by damage-per-second relative to vanilla tier for their progression stage, NOT raw modded DPS. Probe budget caps at vanilla-equivalent tier. A modded endgame bow on Night 2 still triggers a Tier 1 probe, not a Tier 9 probe. | We don't scale director to modded numbers and instakill vanilla teammates. Lightweight checks only: weapon id tier lookup + armor defense sum, clamped. |

**Pity / Cooldown Rules (Exact):**
- After any player death: `directorCooldown = 1.5 nights`, `scoutCooldown = 1 night`.
- After a probe where player died: `probeCooldown = 2 nights` AND requires Gear Score increase OR dawn survived without death.
- Maximum consecutive probes: 1. Never chain.
- First hour total Hysteria-triggered enemies: Scout (1 vanilla mob reused) + Probe (max 3) = **4**. Everything else is vanilla spawning.

---

## 6. What They Learn (Without Wiki) — Hour 1 Curriculum

By end of hour 1, without opening the Journal/wiki, a player should be able to say:

1.  "That zombie was watching our house and ran when I got close." -> **Scouts exist, they flee, they're reporting.**
2.  "The Guide warned me a little group was coming on purpose." -> **Probes are sent, warned, small.**
3.  "My arrows sometimes miss now because that zombie dodged." -> **Adaptation is a habit counter, capped, reset by mixing.**
4.  "Hiding in my lit house actually worked last night." -> **Shelter / light / doors matter, and Director respects built defenses in Era 0-1.**

If they open the Journal, they get *one* entry per system, written like field notes, not a manual:

> **journal - stuff i've noticed so far**
> - sometimes one of them just watches then runs. probably telling the others where we are lol
> - every few nights they send a tiny group at us on purpose. guide usually sees them first
> - if i only use my bow they learn to dodge. it's annoying but not impossible, just swap to sword for a bit

That's it. No stats screen in hour 1. Numbers like "12% dodge" live in the wiki / config, not shoved in face.

---

## 7. Multiplayer Join-Late Experience

This is where most directors die. A new player joining a Day 47 Hardmode world should NOT get instantly probed by Moon Lord-tier enemies at spawn.

**Personal Era Lag Rule:**
- World Era teaches the *world* systems (Guide gossip is world-aware).
- **Personal Pressure Era = min(World Era, Player Personal Era)**
- Personal Era starts at Era 0 on join, advances by: surviving 1 dawn (+1 step, max World Era), OR defeating a boss with the group in range (+1).
- A late joiner will hit Personal Era 1 after their first dawn in the world. Era 2 after their second dawn or a boss kill together. They catch up in ~2 nights, not instantly, not never.

**Exact join sequence (concrete example: join a Hardmode world, Day 47, 2 other players):**

| Time After Join | What Happens |
| :--- | :--- |
| **0:00 Join** | Player spawns at their host's bed / spawn point. `personalGrace = 10 minutes OR until next dawn, whichever first`. No scout, no adaptation applied to *their* kills. World raid timer paused for them individually. |
| **0:30 Guide catch-up** | If they talk to Guide, Guide gives a 2-line human summary (not a lore dump): `Guide: oh hey you're new huh?? yeah nights here are kinda rough lately lol the mech bosses woke everything up... just stick near the house at night and you'll be fine probably` That teaches World Era without a cutscene. |
| **First night after join** | Director may send a normal world raid/probe for the *group*, but enemies targeting the new player are capped to Personal Era 0-1 budget (max 3, vanilla HP for pre-hardmode tier). If new player is far from group (different biome/cave), no probe targets them personally. Their kills don't count toward Adaptation until Personal Era 1. |
| **They die first night** | Pity timer standard. Guide: "yeah first nights here are brutal lol sorry about that, it'll be easier once you gear up a bit" No nemesis-lite marks them yet (nemesis requires 2 personal deaths to same enemy type *after* Era 2 personal). |
| **Dawn 1 survived** | Personal Era -> 1. Journal unlocks with catch-up entries: Scout, Probe, Adaptation — but marked as "stuff that's been happening while you were gone lol". Guide gossip becomes personal from now on. |
| **They rush to a boss with group** | Boss kill grants +1 Personal Era instantly. Catching up by playing together is rewarded, not required. |

**Host / split-screen edge cases:**
- If 4 players, Director picks at most 1 Personal Probe per night total in Era 0-1. It rotates to the player who hasn't been probed longest. No one gets double-probed.
- If late joiner has modded endgame gear from another world: Gear Score for *their* personal probes is clamped to `World Gear Median - 1 Tier` for their first night. Prevents both extremes (naked target getting Hardmode raid, or gigachad triggering everyone else's scaling).
- If player toggles `Hysteria: Per-Player Pressure OFF` in config, they fall back to World Era only. We support it, we just default to per-player because it's kinder.

**Anti-brick multiplayer rule:** A veteran's adaptation (e.g., their bow-main dodge) NEVER applies to enemies fighting the new player. Adaptation is per-player memory. Factions remember the town, but habits are personal.

---

## 8. Implementation Guardrails (Lightweight, Mod-Compatible)

So this first hour doesn't become a second Calamity:

1.  **No new enemy types, no new projectiles, no new tiles.** Scout = vanilla AI state override (idle stare > flee). Probe = vanilla spawns with a group spawn point + chat warning.
2.  **No per-frame heavy checks.** Tick Director at 1Hz (once per second). Count kills via existing damage hooks. No scanning 100+ mods' items — lookup table for vanilla tiers + fallback "unknown modded item = tier of the boss it likely needs" via simple name/heuristic clamp.
3.  **Config escape hatches (exact, player-facing):**
    - `First Hour Scare Level: Chill / Normal / Spicy` — Chill delays first probe by 2 nights; Spicy fires probe Night 1 but still caps at 3.
    - `Adaptation Strength: Off / Light (default) / Normal` — Light caps at 12% dodge / 8% speed. Off disables hour-1 adaptation entirely.
    - `Per-Player Pressure: On (default) / Off`
4.  **Telemetry we can verify in testing:** Time to first scout seen, % players who kill vs flee scout, probe death rate Night 2 (target: 20-35% — some deaths are fine, 80% means too hard, 0% means invisible), adaptation trigger notice rate (did Guide
