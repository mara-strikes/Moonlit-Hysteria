# Moonlit Hysteria — Seat 1: Fleeing and Retreat

**Rule for the whole system:** Fleeing is information and a reward signal. It is never a punishment chase.

If a player has to run for two minutes to kill one wounded goblin, we failed. If a player has to stop farming because everything runs through the walls, we failed. If a player never gets to finish a mauled squad, we failed.

Fleeing should do three jobs only:

1. Tell the player a fight is won.
2. Let a scout or a leader live to come back with a grudge.
3. Make the next night raid smarter because of what got away.

Nothing else.

## 1. Who never flees

Default to no flee. Unknown enemies never flee. This is the safe fallback for the 100+ mod stack.

Classifier, in this order:

| Class | Examples | Flee? |
|---|---|---|
| Boss | Any `NPC.boss`, modded bosses | Never. No exceptions. |
| Event enemy | Goblin Army, Pirate Invasion, Blood Moon, Frost/Pumpkin Moon, Old One's Army, Martian Madness, Pillars | Never. They are already an invasion. Running breaks the event counter. |
| Ambient grind | Slimes, Zombies, Demon Eyes, Worms/segments, Bats, Jungle crawlers, most modded trash | Never. These are the player's regular income. Do not touch them. |
| Critters / already-fleeing | Bunnies, squirrels, etc. | Vanilla behaviour only. We add nothing. |
| Summoned / temporary | Minion fodder, biome spawns with a hard lifetime, enemies spawned by another enemy | Never. Owner death already handles cleanup. |
| Trapped / stuck | In lava range, in a box, hoiked, webbed, recently teleported by player gear | Never while trapped. See §6. |
| Story / quest-locked | Biome-key carriers flagged by other mods if detectable | Never. Do not eat another mod's lock. |

Roughly 70% of what the player kills in a normal night should be in this table. That is intentional. Grind stays grind.

## 2. Who may flee

Only enemies a player can believe would make a choice. Hands, a weapon, a brain. If it hunts by smell orook has no mouth, it does not run from a sword fight.

**May flee, low chance:** Goblin, Pirate crew, Skeleton Archer / Skeleton Gunner, Angry Bones, Cultist acolyte remnants, Clothier's skeletons, red/blue cultist fanatics outside Lunatic Cultist. Modded humanoids fall here only if the classifier sees a ranged weapon pattern or a known humanoid trait tag; otherwise ambient.

**May flee, high chance:** The Scout and the Leader. See §4.

Era scaling, not stat padding:

| Era | Flee chance multiplier |
|---|---|
| Pre-Hardmode | x0.5 |
| Hardmode | x1.0 |
| Post-Pillars | x1.25 |

Global difficulty layer multiplies again: Calm x0, Stirring x0.7, Frenzy x1.0, Hysteria x1.4. Calm means calm. Do not sneak flee back in on Calm.

## 3. Wounded behaviour — no instant turns on a dime

Enemies do not calculate morale at full HP while taking single hits. That reads as rage-quit AI.

Tick morale on a stagger: every 30 ticks, offset by `whoAmI % 30`. Cheap, invisible.

**Wounded tiers, based on local damage taken in the last 6 seconds:**

| HP left | Behaviour |
|---|---|
| >50% | Normal. No limp, no accuracy loss. |
| 25–50% | Hobbled. Move speed x0.85, jump height x0.8, ranged spread +30%. Still attacks. Still presses. |
| <25% | Panic check every 2 seconds. Roll: base 20% for may-flee class, +10% if 2 allies died nearby in 8s, +15% if 3+ allies died, -20% if player is stationary/farming (see §6), -20% if enemy is the last spawn of an event. Fail = keep fighting, hobbled harder: speed x0.7. Pass = flee. |
| <10% and panicked-pass | Also drops one “panic fumble”: 1 fewer projectile in next shot if it shoots while running. Ranged fleers shoot while running only 25% of the time at -40% damage. They are running, not duelling. |

**Squad mauling trigger, separate from personal HP:**

If 3+ may-flee allies die within 800px in 8 seconds, survivors within that radius roll once at +25% flee chance, even at 40–60% HP. The squad breaks. Individuals at full HP do not break alone.

If 1 ally dies, no squad check. One death is a bad day, not a rout.

Flee direction: away from the nearest threat player, biased 30° toward the nearest ally cluster or away from town centre at night raid. PostAI velocity bias only — nudge velocity, never teleport, never override tile collision, never drive through walls to escape. If it cannot run, it stays and fights.

## 4. The two that matter: Scouts and Leaders

### Scout

Director-spawned, using a vanilla enemy the stack already has. Pre-Hardmode: a Goblin or Skeleton Archer. Hardmode: Pirate or Skeleton Gunner. No new enemy type.

Sequence: spawns off-screen at the world edge nearest the town, approaches to 35–45 tiles, stops, observes for 4 seconds, then flees back to despawn range.

- If killed while observing: drops are normal for its type, plus the director marks the night raid one step weaker. Player was alert.
- If it escapes: no drops (it carried its gear home), director marks the night raid one step smarter — entry point shifts, timing moves 30–60 seconds earlier, composition gains one may-flee type. Not more HP, not more damage.
- If it escapes 3 nights in a row in the same town: that town gets a named nemesis-lite leader see below. The player had warnings.

Scout never spawns if the town has been quiet for a full night or if farm detection is active (§6). Do not send a scout to watch a lava pit.

UI text, house voice: `Something was watching the town. It ran.`

### Leader (nemesis-lite)

One may-flee enemy per town per era gets a name, a grudge per player, and a scar flag. Pirate Captain, Goblin Warlock, a modded humanoid captain — whoever the director already pointed at the town.

Leader flee rules are stricter so it feels earned:

- Flee check only below 40% HP, and only once per 6 seconds.
- At 40% it loses its minions' morale bonus — minions roll their own squad checks without it.
- On pass: it limps (speed x0.75), drops nothing, retreats to despawn range. Player keeps the field.
- On return (next raid in that town, 2–4 nights later): +1 grudge with the player who wounded it most. It spawns with the may-flee class at x1.4 flee chance, -15% ranged accuracy vs that player only, and a visible scar tint flag if the mod can tint cheaply. No stat padding. It remembers who hurt it, not how to tank a Zenith.
- Killed: grudge cleared, normal drops, plus its carried loot pouch: coins capped by era budget (log-scaled, existing capability proxy), never a farmable unique. Do not make leader-killing a coin printer.
- Escapes 3 times: truce lite. It stops bringing raids to that town and sends only scouts. The player bullied a captain into leaving the valley alone. That is a win state, not a failure.

Never more than 1 leader per town. Never a leader during a boss fight. Bosses exempt, always.

## 5. Loot, chase fatigue, and the 15-second cap

**Loot rule, plain:**

- Killed while fleeing: full normal drops. Plus, if HP was <25% when the chase started, a small “dropped in panic” bonus: 15% chance at one extra consumable worth under the era cap. Reward the finish.
- Escapes despawn range: no drops. It took them.
- No drop penalty for the squad. No “it got away so you lose rewards” beyond the enemy itself.

**Chase fatigue, numbers:**

Flee speed is capped relative to the threat player, estimated from that player's recent ground speed sampled every second. We do not outrun the player on purpose.

| Time fleeing | Speed cap vs player sprint |
|---|---|
| 0–6s | 92% |
| 6–12s | 78% |
| 12–15s | 60%, heavy limp, stumble every 2–3s (velocity x0.4 for 0.4s) |
| 15s | Flee ends. If beyond 70 tiles from the threat player, it despawns off-screen as vanilla despawn would. If still close, morale resets and it turns to fight at <25% HP. Player earned the corner. |

Absolute cap: flee speed may never exceed vanilla player sprint + 1 tile/s. Dash gear, mounts, and grapples are the player's answer to a runner. Do not make a goblin faster than a player on a horse.

**Tracking aid:** A fleer leaves a faint 3-second trail puff, config-off by default. Default is no trail — the limp and the direction are enough. If the player cannot find it in 15 seconds, it is gone. That is the cost of letting it go, and it is capped at 15 seconds of the player's time.

## 6. AFK farms and grind playstyles — the load-bearing section

Farms must keep working. No negotiation. A player who built a lava pit, a hoik box, a statue farm, or a honey trap has already paid the build cost. Fleeing must not refund that as “now your farm is empty.”

### Stationary player detection

Sample every player's position every 2 seconds. If position delta over 10 seconds is <2 tiles, and the player took or dealt damage in that window (or dealt damage via minions/sentry/name tags, which we see as NPC deaths credited nearby), the player is **stationary-engaged**.

This is not AFK-idle detection. It is “player is holding a position.”

### Farm rules

1. **Within 25 tiles of a stationary-engaged player, flee checks are disabled.** Wounded limp still applies (speed x0.85, accuracy -30%). Enemies press into the farm exactly as vanilla. The farm works.
2. **No scout spawns at a farm town** where stationary-engaged has been true for >60 cumulative seconds that night. Director instead raises pressure elsewhere or waits.
3. **Farm kills build no grudge and no fear.** Adaptation memory decays for kills credited while the killer player is stationary-engaged. A farm is not a rival gang. Do not punish the setup by making the next wave flee the lava.
4. **Trapped enemies never flee through the trap.** If a fleer moving <1 tile in 2 seconds while fleeing (blocked by hoik, wall, box, lava edge), cancel flee, reset morale, resume attack. PostAI steer only means a trapped enemy physically cannot path out; forcing it would look like cheating and break player builds.
5. **Lava and pit enemies:** If the enemy is within the farm's kill zone (taking environmental damage or within 6 tiles of lava/honey/fire block), flee is cancelled outright. It is already committed.

Default toggles, shipped farm-friendly:

- `Flee in Farms: Off` (default). On = brave players can test it. Default off is the shipped experience.
- `Flee Intensity: 60` slider, 0–100. 0 disables may-flee and scouts. Leaders still retreat at 0? No. 0 means nobody runs. Respect it.
- `Scout Escapes Strengthen Raids: On`. Off = scouts are flavour only.

Use built-in ModConfig sliders. Do not build a menu.

### Spawn behaviour near farms

- Director spawns flee-capable enemies at the same vanilla spawn ranges as everything else. We do not spawn may-flee types inside a detected farm box to “test” it.
- Reinforcements for a mauled squad arrive from off-screen as vanilla would, 40–60 tiles out. They do not spawn behind the farm.
- If a may-flee enemy somehow spawns within 25 tiles of a stationary player (other mod's spawn table, event), it is treated as ambient for that encounter: no flee, normal drops.

Acceptance test: build a standard surface lava farm, leave a player standing in the box for 10 minutes of a Blood Moon. Kill rate and drops must be within noise of vanilla. If they are not, ship is blocked.

## 7. Multiplayer

- Flee rolls are per-enemy, based on the nearest threat player. A leader's grudge is per-player, stored in the existing per-player memory struct. Player A who shot the captain gets the -accuracy and the revenge focus. Player B who never met it gets neutral behaviour.
- Per-player handicap sliders apply first: a player on reduced pressure does not cause flee checks against them at all. Do not make the casual player's enemies braver out of spite.
- Stationary detection is per-player. One player farming in a box does not disable flee for the player out hunting in the jungle 500 tiles away.

## 8. Config summary (ModConfig only)

| Setting | Type | Default |
|---|---|---|
| Flee Intensity | Slider 0–100 | 60 |
| Flee in Farms | Toggle | Off |
| Scout Strengthens Raids | Toggle | On |
| Flee Trail Puffs | Toggle | Off |

Server scope for Intensity and Scout Strengthens. Client scope for Trail Puffs.

## 9. What we will not do

- No enemy flees at >50% HP alone.
- No ambient grind target flees, ever.
- No fleeing during boss fights, events, or pillars.
- No flee speed above player sprint. No infinite chases. 15 seconds, hard cap.
- No grudge or fear built from farm kills.
- No stat padding on returning leaders. Behaviour and targeting only.
- No new enemy types. Scouts and leaders are hats on existing enemies.

If a playstyle is bricked — farm, summoner swarms, melee face-tank, ranged kiting, yoyo — the flee rule loses and the playstyle wins. That is the whole point of a systems layer.

## 10. Ship checklist

- [ ] Classifier fallback test: unknown modded enemy = never flee.
- [ ] Farm test: 10-minute stationary lava farm, drops within noise of vanilla, zero flees inside 25 tiles.
- [ ] Chase test: panicked goblin caught or despawned inside 15s every time, never outruns sprint +1 tile/s.
- [ ] Scout test: 3 escapes → leader; leader killed → grudge cleared; leader escapes 3x → truce lite, scouts only.
- [ ] Calm test: zero flees at Calm, zero scouts.
- [ ] Boss/event test: zero flees, zero morale ticks wasted on bosses.
