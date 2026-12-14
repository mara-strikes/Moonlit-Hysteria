# Seat 2: Critter Behaviour — Deep Design

## TL;DR verdict

Don't build a Valheim ecosystem sim. Terraria's engine, critter AI, and 100-mod compat will punish you for it.

Build a **sheepdog layer**: vanilla critters stay vanilla underneath, we just bias their velocity in `PostAI` based on a cached threat vector, stagger-tick them, and cap how many we touch per frame. Players learn to read critters the way they learn to read music — herd direction = danger direction, sudden silence = something big is near, birds exploding up = boss/raid inbound.

That gets us 80% of the Valheim feel for about 2% of the cost of real flocking/navigation/pathfinding. Everything else is garnish sorted by fun/cost below.

**Hard rules for this system:**
- No new enemies. Ambient birds/fireflies reuse vanilla critter types or are pure visual, no hitbox interaction.
- Critters are *telegraphs only*. Ignoring them never adds bonus damage, spawns, or loot penalties. The raid/boss is already the consequence — critters just warn you earlier. Anti-masochism, anti-brick.
- Never set `npc.target`, never teleport critters, never override their AIStyle. We bias velocity *after* vanilla runs, in `PostAI`, and we let vanilla clamp us. If we break a critter mod, that's a compat bug, not a feature.
- No sound spam. Max 1 critter sound per type per player per 5 seconds, and only for town pets barking at raids.

---

## Ranked by fun/cost

| # | Feature | Fun | Cost | Verdict |
|---|---|---|---|---|
| 1 | Directional flee bias (PostAI velocity) | 10 | 2 | **MVP, ship first** |
| 2 | Raid / blood moon / boss scatter + pre-spawn bolt | 9 | 2 | **MVP** — comes free from #1 |
| 3 | Alert freeze → look → then run | 8 | 3 | MVP, this is the readable language |
| 4 | Fish scatter + surface jump | 7 | 3 | Phase 2, cheap, very readable |
| 5 | Town pets cower / run home / bark once | 8 | 4 | Phase 2, players love pets |
| 6 | Birds burst skyward before boss spawns | 9 | 4 | Phase 2, big moment, cheap trigger |
| 7 | Fireflies dim/scatter near threats, brighter in calm eras | 6 | 3 | Phase 2, visual only |
| 8 | Rain worms surface, butterflies hide in rain | 5 | 2 | Phase 3, flavour, near-free |
| 9 | Fake distant bird flocks (ambient carriers) | 7 | 6 | Phase 3, only if perf allows |
| 10 | Biome idle quirks (penguins slide, owls hoot at night) | 5 | 5 | Phase 3 / cut if time |
| 11 | True flocking / boids / ground navigation | 6 | 9 | **Cut.** Wrong engine for it |
| 12 | Critters that lead player to secrets/loot | 4 | 7 | **Cut.** Becomes mandatory homework |

---

## 1. Core system: the threat vector

We don't compute per-critter danger. We compute a **cached threat vector per 128px cell** (4 tiles), refreshed every 30 ticks, staggered. Critters read the cell they stand in. That's the whole trick that makes this lightweight and multiplayer-safe.

**Threat sources, in priority order:**
1. Active boss NPC (within ~1200px / 75 tiles of cell)
2. Active raid/event NPCs from the Director (`raid`, `probe`, invasion tagged NPCs)
3. Blood moon: global flag, no direction — makes everything skittish, fireflies dim, critters flee *toward* lit houses / player torches instead of away from a point
4. Era state from Director: `savage` era = critters notice threats at 60 tiles; `calm` era = 30 tiles. Same events, earlier warning when the world is on edge. No new mechanics.

**Per-cell vector = direction away from nearest threat + strength 0..1.** Strength falls off with distance. A bunny 10 tiles from a raid mob gets strength 1.0. A bird 50 tiles away gets 0.4 — alert, not panic.

Combat NPCs we *don't* react to: normal zombies/skeletons wandering surface. If bunnies bolt for every zombie, players learn to ignore them, and the signal dies. Only Director-tagged threats, bosses, and blood moon count. Critters stay chill for normal trash mobs. **This restraint is what makes the warning mean something.**

## 2. PostAI velocity bias — what's actually feasible

```csharp
// GlobalNPC.PostAI, vanilla critter types only (see compat allowlist)
if (!IsEnhancedCritter(npc) || !DirectorSystem.CritterBudget.Allow(npc)) return;
if (!StaggerGate(npc, interval: 15)) return; // whoAmI % 15 == tick % 15

ThreatCell cell = ThreatGrid.Sample(npc.Center); // cached, recomputed every 30t
if (cell.Strength < 0.05f) { /* vanilla only, zero touch */ return; }

// Alert freeze first: 20-40 ticks standing still, facing threat
if (cell.Strength < 0.45f && npc.velocity.Length() < 0.2f) { npc.direction = -cell.DirX; return; }

Vector2 flee = new Vector2(cell.DirX, cell.DirY * 0.4f); // bias horizontal, 2D world
npc.velocity.X = MathHelper.Lerp(npc.velocity.X, flee.X * MaxFleeSpeed(npc), 0.25f);
if (npc.type is flying critter && !npc.onGround) npc.velocity.Y = MathHelper.Lerp(npc.velocity.Y, flee.Y, 0.15f);
```

Key feasibility facts, learned the hard way in Terraria:

- **Ground critters** (bunny, squirrel, mouse, crab, frog, duck, penguin): horizontal bias works great. Vertical bias does nothing — gravity wins, and trying to force hops looks janky. Let vanilla hop AI handle Y. We only push X and let them hop *in the flee direction* because their own hop impulse gets our X velocity. Feels organic for free.
- **Flying critters** (birds, butterflies, fireflies, owls): full 2D bias works, they're velocity-driven already. Cap it — butterflies at mach 3 look wrong. Scale by type in a small table.
- **Fish** (goldfish, etc.): they're in water tiles, velocity-driven, bias X away + slight down. If near surface, add a small upward pop every ~40 ticks → the jump. Check `Collision.IsPV` / water tile at center before applying, or fish on land (rare, modded) will do weird stuff.
- **Worms** (earthworm, enchanted night crawler): they're basically surface-crawlers with no legs. Bias X slowly, and during rain raise surface spawn chance — that's a spawn tweak, not PostAI, keep it tiny.
- **Town pets** (dog, cat): they're TownNPCs with housing. Do **not** velocity-bias them across the map. Instead: if threat cell strong, set their `HomeTile` behaviour as vanilla — they leave player vicinity and head home, cower (vanilla idle), one bark. We just nudge them to startle *toward home* by biasing X toward home direction when they're far from it. Never override their housing/target logic.

**What PostAI velocity bias cannot do:** pathfind around walls, climb, swim properly, flock, or make a bunny intelligently run to its burrow. Don't try. Directional + vanilla hop/fly is enough readability. Players fill in the rest.

## 3. Behaviour matrix (the readable language)

Players should learn this in one blood moon without a tutorial. Three tiers everywhere:

**Calm** — vanilla behaviour, untouched. This matters: if critters are always nervous, there's no baseline to read.

**Alert** (threat 30–60 tiles, strength <0.45) — critter stops, faces the threat, ears up / wings half-open. Bunnies freeze. Birds stop hopping and stare. Fish go still near the bottom. This freeze is the tell players learn first.

**Panic** (threat <30 tiles or boss roar) — directional flee at capped speed, away from threat. Birds burst upward. Butterflies scatter. Fish dart and jump. Squirrels climb?? No — squirrels just run fast and despawn properly per vanilla if they hit range. Don't invent climbing.

**Per-type flavour, all cheap PostAI tweaks:**

| Critter | Alert | Panic | Special |
|---|---|---|---|
| Bunny / squirrel / mouse | freeze, face threat | hop/run away fast | — |
| Bird (blue jay, cardinal, gold) | stop, look up | burst up + away | pre-boss bolt (see §4) |
| Butterfly / firefly / lightning bug | slow flutter toward light | scatter, dim (fireflies) | hide in rain |
| Goldfish | sink still | dart away, surface jump | only in water |
| Frog / duck | freeze at water edge | hop/swim away | ducks waddle normal speed, don't speed up much — funny is good |
| Penguin | slide away (their vanilla slide + our X bias) | same, just faster | ice/snow biome only happens naturally |
| Crab | sidestep away | sidestep fast, claws?? no, just sidestep | beach |
| Owl | head turn | silent flight away | no hoot spam, ever |
| Dog (town pet) | ears up, one bark | run home, cower | throttle bark 5s/player |
| Cat (town pet) | arch?? just freeze | run home, hide | no sound spam |

Biome critters need **zero extra code** — vanilla already spawns the right type per biome. We just enhance whatever vanilla spawned. Snow penguins slide, beach crabs sidestep, forest everything else, all from the same PostAI path. If a modded biome spawns a modded critter, it's on the compat allowlist (§6) or we leave it alone.

## 4. Event reactions — the big readable moments

**Boss about to spawn / boss active:** birds within 75 tiles bolt upward+away *before* the roar finishes. This is the "uh oh" moment players will screenshot. Trigger: Director boss-spawn imminent flag, or boss NPC active. Cost: same flee bias, higher strength + upward Y for flyers.

**Raid inbound:** critters along the raid's approach side alert first, then panic as it closes. Creates a visible wave of fleeing wildlife rolling across the screen ahead of the raid — a literal warning front. Players stationed west learn "if the deer all ran east-to-west, it's coming from the east" without any text.

**Blood moon:** no direction, so behaviour changes qualitatively: fireflies dim and drop low, butterflies hide (despawn per vanilla night rules if applicable), ground critters hug lit areas / houses, town pets go home early, fish stay deep. Text chat from NPCs can say: *"uhh the fireflies all dipped, blood moon's still up but something feels off lol"* — conversational, not ominous-poetry.

**Weather:** rain → worms surface (spawn chance up near player, capped), butterflies/owls reduce activity, fish near surface jump more. Sandstorm/hard wind → ground critters hunker (alert freeze longer), flyers fight wind bias down. All just strength modifiers on existing paths. No new weather system.

**Era shift:** when Director flips savage era, critters near the player get a one-time alert freeze even without a threat — the world feels watched. One chat-adjacent bark/squawk from a town pet, throttled. *"yo did biscuit just bark at nothing??"* Good.

## 5. Ambient carriers (Phase 2/3, keep optional)

Valheim's ambient life is mostly *distant* stuff you notice peripherally. In 2D Terraria:

- **Distant bird flocks:** reuse vanilla bird NPC type, spawn 40–80 tiles off-screen, fly across, despawn. No collision flag, no loot, lifespan timer. Cap 3 flocks on screen. This is the single easiest "alive world" win. Do NOT simulate flocking between them — same velocity + sine wobble per bird with staggered phase reads as a flock at 2D sprite scale.
- **Fireflies at night:** vanilla already does this in forest. We just dim/scatter them near threats (PostAI) and keep their normal spawn. Don't add our own firefly spawner unless vanilla density feels dead in testing.
- **Foreground grass-rustle critters:** cut. In Terraria this reads as a rendering bug.

If perf testing hates ambient birds, cut them first. They're garnish.

## 6. Performance budget (hard caps, non-negotiable)

- Enhanced critters per tick gate: staggered, each critter evaluated every 15 ticks (~4x/sec). Threat grid cells recomputed every 30 ticks per cell, only cells with critters or players.
- **Active enhanced critter cap: 80 nearest to any player.** Beyond that, critters run pure vanilla. In a critter-modded world with 300 bunnies, we touch the nearest 80 and ignore the rest — no stutter, and the ones near you are the ones you read anyway.
- Threat grid: dictionary keyed by cell coords, cleared/pruned every 10 seconds for cells with no players within 100 tiles. No unbounded growth.
- No per-frame allocations in PostAI: reuse static Vector2s, no LINQ, no string formatting. This runs in `PostAI` hot path — allocation here is death by a thousand cuts in a 100-mod pack.
- Ambient flocks: max 6 birds per flock, 3 flocks, timer-despawned. Config toggle.

Target: <0.1ms/frame average on a modern CPU. If profiling says otherwise, first lever is cap 80→40, second is stagger 15→30 ticks. Behaviour still reads fine at 2 evaluations/sec because velocities persist.

## 7. Compat rules (100+ mods won't die)

1. **Allowlist, not blocklist.** Default-enhanced types = vanilla critter NPC IDs only (bunny 280, birds, butterfly, firefly, lightning bug, duck, penguin, squirrel, mouse, frog, crab, goldfish, earthworm, owl, town dog/cat). Modded critters untouched unless a compat config entry explicitly opts them in by type name.
2. **Never modify** `npc.netImmune`, loot, bestiary data, critter-catching (nets, bug net capture must still work mid-flee — velocity bias doesn't affect catch logic, verify in testing), or spawn rates (except the tiny rain-worm tweak, behind config).
3. **Multiplayer:** threat grid is per-world server-side; flee bias is deterministic from grid, no per-player divergence. Town pet bark is server-throttled. No client-only state that desyncs movemen­ent — critter positions are vanilla-synced already, we only touch velocity locally the same way vanilla AI does. Verify with a dedicated server test: two players, critters flee identically.
4. **If a critter mod has custom AIStyle**, our allowlist won't match its type ID, we skip it, done. No exceptions, no reflection hacks.
5. Config toggles, all on by default except ambient flocks: `EnhancedFlee / TownPetsReact / AmbientBirds / RainWorms`. An "Off (vanilla critters)" master switch for purists.

## 8. Warning language — visual first, text rare

Critters should teach without words. When words do appear (NPC chat lines, raid warnings), they follow the voice rule: lowercase, contractions, like a friend in chat, zero fortune-cookie energy.

Good (direction): *"uhh every bird just bolted west?? something's coming from the east lol"*, *"biscuit ran inside, raid's probably close, heads up"*, *"fireflies dipped early tonight, kinda eerie ngl"*

Bad (rejected style): terse aphorisms, ominous fragments, corporate polish. Never.

**The dictionary players learn:**
- Freeze + face east → something's east, not here yet
- Whole screen of bunnies running west → threat is east and close
- Birds explode upward → boss or big raid spawn, imminent
- Fireflies gone/dim on a normal night → blood moon weirdness or Director event nearby
- Dog barks once then bolts home → raid near town, go check
- Fish jumping at surface in calm weather → something disturbed the water near shore

No markers, no arrows, no "critters sense danger +25%" tooltips. Let them learn it. That's the Valheim feel — ambient life as a UI you inhabit, not a UI you read.

## 9. Build order

**Phase 1 (MVP):** Threat grid, PostAI flee bias for vanilla ground+fly critters, alert freeze, raid/boss scatter, caps + stagger, config master toggle. Test: blood moon surface at night, boss spawn, raid approach wave. Verify net-catching and bestiary still work.

**Phase 2:** Town pets react + bark throttle, fish jump, pre-boss bird bolt polish, firefly dimming.

**Phase 3 (only if Phase 1–2 playtest well):** ambient distant flocks, rain worms, weather modifiers, era-shift startle.

**Cut unless someone fights for it with playtest data:** boids, ground pathfinding, burrow/home-seeking for wild critters, critter-to-secret leading, per-critter personalities/memory. Wrong engine, wrong budget, and the simple version already reads clearly.

---

**Bottom line:** bias velocity, cache the threat, cap everything, touch only vanilla types, and let a freeze-or-bolt herd be the tutorial. That's Valheim ambient life translated into the only language Terraria's old engine speaks fluently — and it stays fun instead of becoming a second job.
