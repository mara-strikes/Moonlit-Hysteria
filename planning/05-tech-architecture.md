# Moonlit Hysteria — Seat 5: Tech Architecture (tModLoader / C#)

## 0. Non-negotiable constraints

1. **No behaviour change to bosses.** We are a horde/town director, not a boss AI rework. Bosses, event bosses, pillar / tower entities: fully excluded.
2. **No MonoMod / IL patching of other mods. Ever.** Only our own assembly. If we can't do it via public tModLoader API + our own `Global*` hooks, we don't do it. This is the entire compat strategy for 100+ mod stacks.
3. **Additive steering only.** We never replace another enemy's `aiStyle`, never write its `ai[]` slots except our own reserved range via `GlobalNPC` instance data, never set `NPC.netIdentity` tricks. We add a velocity bias and a target suggestion *after* their AI ran. If our system is disabled mid-fight, vanilla/modded enemies instantly revert to stock behaviour with no broken state.
4. **Host-authoritative, single source of truth.** In multiplayer the director runs on the server/host only. Clients are dumb renderers of synced state.
5. **No griefing, ever.** No tile destruction, no door opening/closing, no wiring interaction, no chest/storage interaction, no teleporting enemies inside player builds. Pathfinding treats player tiles as solid facts, not obstacles to remove.

---

## 1. System map

```
HysteriaDirector (ModSystem, server only)
├── TickScheduler        — time-sliced work queue, hard ms budget per tick
├── PhaseMachine         — Calm / Probing / Raiding / Peaking / Retreating / Regrouping
├── EraTracker           — progression era from world flags (eye, skeletron, mech, lunatic...)
├── AdaptationMemory     — what works against us, per entry sector + per enemy trait
├── EntryPointModel      — sectors around town anchor, cost-scored spawn lanes
├── SquadManager         — groups raiders into squads of 4–8 with a shared brain state
├── SpawnBudget          — owns the raid spawn queue, respects NPC cap headroom
└── NetSync              — ModPacket snapshot + incremental updates

Per-entity layer (runs everywhere, cheap):
GlobalNPC (InstancePerEntity)
├── EnemyBrain           — role assignment, steering, retreat/flee, morale check
├── FriendlyBrain        — town NPC shelter logic, summon/pet formation bias
└── TraitTagger          — classifies ANY enemy (incl. unknown modded) by observed stats

FlowFieldService         — coarse BFS flow field from entry sectors → town anchor
                           (rebuilt on a timer, time-sliced, cached)
SaveData                 — ModSystem.SaveWorldData + versioned TagCompound
Config                   — ClientConfig (UI/perf) vs ServerConfig (difficulty/features)
```

Single `ModSystem` owns the director. No static singletons scattered in `GlobalNPC` — they ask the director via `ModContent.GetInstance<HysteriaDirector>()` once per (throttled) tick, never per frame per NPC.

---

## 2. The Director (`ModSystem`)

**Tick rate: 10 Hz logic, not 60.** Phases, memory decay, entry scoring, squad orders all run at 100 ms intervals on the server. Rendering/debug overlay interpolates client-side.

**Phase machine** (intensity curve, not strength):
`Calm → Probing (small test squad, one entry point) → Raiding (main squads, 2–3 entry points) → Peaking (sustained, second wave) → Retreating (survivors fall back, memory written) → Regrouping (quiet window, composition mutates) → Calm`

Transitions driven by: elapsed time, town-player count alive/onscreen, squad casualties, time-of-day gate (raids are night-biased; probing can occur dusk). This is pacing — we modulate *frequency and composition*, never enemy HP/damage multipliers. Difficulty layer (Calm/Stirring/Frenzy/Hysteria) scales: probe frequency, squad size cap, flank count, retreat threshold, memory learning rate. It does **not** touch stat padding. That keeps us composable with Dynamic Difficulty-type mods instead of fighting them.

**Era gating:** read `NPC.downed*` world flags + player-count-weighted max progression. Early eras: ground probes only, squads ≤4. Hardmode+: flyers and flankers unlock. Lunatic+: full toolkit. This prevents a Pre-Hardmode player in a modded pack from getting Hardmode flyer probes because one Calamity enemy tagged as "boss-class" died.

**Vanilla event arbitration (critical):** if `DD2Event` active, Blood Moon, Pirate/Goblin/Frost/Pumpkin Moon, Martian, Pillars, or any registered boss is alive → director goes dormant (phase forced to Calm, no new spawns, existing squads just use steering until they die). We *borrow* their spawns, we never stack on top. Detection: check known world flags + scan alive NPCs for `boss == true` (throttled, cached 1 s). Failure mode if we skip this: double-raids = unwinnable, players uninstall.

---

## 3. GlobalNPC role brains

### 3.1 The cardinal rule: steer, don't drive

tModLoader `GlobalNPC.PreAI` / `PostAI` ordering vs other mods is not guaranteed. So:

- We do **not** hook `PreAI` to replace movement.
- We run our brain in `PostAI` (after the enemy's own AI and any other mod's AI), applying a **capped velocity bias**: `npc.velocity = npc.velocity * (1 - w) + desiredVelocity * w`, with `w ≤ 0.35` per role. Their AI still mostly wins. This is what makes us survive Fargo-style modifiers, Hyper-Mode-style speed scalers, and exotic modded AI: we nudge a direction, we never fight their state machine.
- Hard cap: bias never increases speed beyond `max(1.25 × npc's own observed cruise speed, vanilla cap for its type)`. We track observed speed in the brain (rolling average), we don't read other mods' internal fields.
- We never write `npc.ai[0..3]` (that's theirs — several mods use all four). Our state lives in `GlobalNPC` instance fields.

### 3.2 Roles (assigned at spawn by squad, not per-frame)

| Role | Behaviour |
|---|---|
| `Probe` | Advances on town anchor, deliberately takes the *cheapest* entry. Goal is information: dies → memory update. Doesn't flee. |
| `Raider` | Main body. Uses flow field to reach town/player cluster. |
| `Flanker` | Routes to the second/third-ranked entry sector, approaches town NPC housing from an untested side. |
| `Skirmisher` | Ranged trait only: keeps standoff distance band, strafes via velocity bias perpendicular to target. |
| `Bearer` (late era) | Priority target logic inverted: stays behind squad, no special power — exists so players have a readable "kill the flagged one first" counterplay beat. **Cut candidate if it reads as a damage sponge.** |
| `Retreater` | Below squad morale threshold: velocity bias reverses along flow field toward its exit sector, despawn at sector edge (with poof, no drops — prevents drop-farming retreats). |

All roles share: separation steering (cheap boids-lite, only vs squadmates, spatial hash by tile coords), stuck detection (below), and target selection (below).

### 3.3 Target selection

Default: nearest *town-relevant* entity — player, town NPC, or friendly summon — weighted by: distance (flow-field distance, not Euclidean, so they don't hug walls), line-of-sight sample, and squad-shared target (squad brain picks one primary target every 2 s; members bias toward it → visible coordination, readable counterplay: kill the squad's focus). We set `npc.target` only when the current target is dead/out-of-range/offscreen. We never yank a modded enemy off a target its own AI locked for less than 2 s (anti-thrash, anti-compat-hell).

### 3.4 Trait tagging — the 100-mod problem, solved with heuristics

We **cannot whitelist** enemy types; there are thousands across modpacks. Instead, classify on first-seen, cache by `netID + type`, fall back gracefully:

```csharp
Traits: Ground | Flyer | Swimmer | Burrower(probably — detect by velocity pattern)
        Ranged (has fired a projectile: observed via GlobalProjectile spawn attribution)
        ContactOnly (never observed firing within first 8 s alive)
        Big (width*height ≥ threshold), Tank (knockbackResist ≥ 0.8), Fragile
        BossLike → EXCLUDED from all brains
```

Exclusion list order: `npc.boss` → `npc.type` in vanilla boss set → `lifeMax` absurdly above era baseline AND `damage` absurdly above baseline (catches "boss but not flagged" modded minibosses) → summoned-by-boss minions tracked via owner-boss-alive flag → **if unsure, exclude.** A modded enemy we ignore is a missed feature; a modded boss we steer is a bug report and a 1-star review.

Town NPCs, critters, friendly summons' minions: routed to `FriendlyBrain`, never `EnemyBrain`. Check `npc.friendly || npc.townNPC` first, before anything else. Critters: excluded entirely (they have their own despawn/teleport logic in other mods; touching them is all risk, no reward).

---

## 4. Pathfinding around a town in a tile world

**Decision: no per-enemy A\*.** A 4200×1200 world at 60 NPCs doing full A\* per repath is how you melt a server. Instead:

### 4.1 Coarse flow field

- Grid downsampled **8×8 tiles per cell** (~525×150 cells full world, but we only build a local field around the town anchor, radius ~120 tiles → 30×30 cells. Trivial.)
- BFS (Dijkstra) from town anchor cells outward, cost = tile passability sampled at cell centre + corners: solid ground = passable for ground roles (they walk on top — sample the *surface* row), open air = passable for flyers, solid = impassable, lava/water = heavy penalty, **player-placed tiles (walls, platforms, doors) cost the same as natural — we route around builds, never through them**, doors treated as *closed* (impassable) always. That's the anti-grief guarantee baked into the cost function, not a promise.
- Output: per-cell direction-to-anchor + distance. Enemy steering = sample own cell, bias velocity along field direction. Cost: one array lookup per enemy per brain tick.
- **Rebuild triggers:** every 20–30 s during raids, on significant tile change near town (sampled — check a rotating subset of cells for change, don't hook every `TileChange`), on phase change. Build is time-sliced: max ~2,000 cell expansions per tick on the director queue. If unfinished, enemies use last good field. Stale field > perfect field, always.

### 4.2 Stuck handling (the unglamorous part that makes or breaks this mod)

Per brain, 1 Hz check: if displacement < 1 tile over 2 s while trying to move → escalate locally, in order:
1. Jump bias (set a one-shot upward velocity nudge — ground enemies in Terraria jump via their own AI; we just bias).
2. Re-sample flow field in a 3×3 cell neighbourhood for an alternate downhill direction.
3. Mark current cell as "blocked" in a short-lived penalty layer (per-squad, TTL 30 s) so the whole squad routes around the same stuck spot instead of queueing into it.
4. **Never teleport.** If still stuck after 6 s, the enemy despawns with poof *only if it is our spawned raider*; foreign/modded natural spawns just get released back to their own AI. Teleporting a Calamity enemy three tiles left is how you get it inside a wall and brick a player's base.

Flyers/swimmers mostly bypass this (their own AI navigates); the field matters most for ground probes, which is exactly where players build walls and moats — and where "remember this entry is now expensive" becomes the adaptation story.

---

## 5. Entry-point cost model

Town anchor = weighted centroid of **housing tiles with town NPCs** (recomputed on raid start, cached; fallback: spawn point / pylon). Never a single NPC position — anchor jitter = pathing jitter.

**Sectors:** 12 radial sectors (30° each) × 2 vertical lanes (surface, sky/cave) = 24 entry lanes. Each lane has a spawner anchor point: the offscreen-but-near edge position in that direction from town (~90–110 tiles out, validated: not inside solid tiles, not inside player housing — resample up to N times, else lane disabled this raid).

**Cost score per lane** (lower = more likely chosen), recomputed per raid:
```
cost = baseDistance
     + k1 * recentCasualtiesOnLane        (decay half-life ~5 in-game days)
     + k2 * recentSuccessOnLane            (enemies that reached town alive)
     + k3 * playerDefenceDensity           (walls/platforms/lava-adjacent/water sampled on lane approach)
     + k4 * townNPCCoverageOnLane          (player-built bastions read as expensive)
     - k5 * noveltyBonus                   (lanes unused for longest get a discount — forces rotation)
     + noise(seed, raidIndex)              (prevents pure determinism players can game)
```

Softmax-sample 1 primary + 1–2 secondary lanes per raid. **Readability requirement:** the debug overlay (and a subtle in-world tell — probe squad arrives from the chosen lane first, visibly) must let a player say "they're testing the west roof now." If adaptation isn't readable, it's just random spawns with extra steps. This is also the counterplay contract: wall off west, and west genuinely gets expensive.

**Adaptation memory per lane:** kills, arrivals, time-to-first-arrival, composition that died there. Written at squad end, not per-kill (cheaper, and "what killed them" = squad outcome, which is the honest signal).

---

## 6. Adaptation memory & save data

Two stores, deliberately separate:

**World memory** (`ModSystem.SaveWorldData`, TagCompound, schema-versioned):
- Per-lane stats (24 lanes × ~8 floats — tiny), era-cutoff counters, raids survived, last raid phase timestamp.
- Per-trait stats: kills/deaths by trait-tag (not by enemy type — type keys explode with 100 mods and break on mod removal). Trait keys are ours, stable forever.
- **Size budget: < 16 KB.** If a field can't justify its bytes, it doesn't go in the save.
- Version field + migration function. Modpack players *will* remove/update mods; a save-load crash is the worst possible bug. Migration = "unknown keys ignored, missing keys defaulted", total-function style, no exceptions.

**Per-player memory:** almost none. Preferred-build / playstyle signals (melee-heavy → more ranged probes) computed from *observed damage sources* aggregated world-side, not stored per-player. Cheaper and avoids joining-player edge cases.

**Client config** (per-player, not saved to world): overlay on/off, brain visual indicators, perf tier.
**Server config** (host/synced): difficulty layer, feature toggles (probes, retreats, friendly formation, night raids), max squad size, tick budget. ServerConfig so MP clients can't desync the director by toggling locally.

Degraded-mode rule: corrupted/oversized save data → log once, reset memory to defaults, **never block world load.**

---

## 7. Spawn control & NPC cap

- **We do not raise the NPC cap.** Cap-raising mods exist (and conflict with each other); stacking ours on top is a desync farm. Vanilla cap ~401 multiplayer. Our budget: we claim at most **40 concurrent director-spawned NPCs**, and we check `Main.npc` occupancy before every spawn wave; if headroom < 60 slots, we don't spawn — we queue.
- **Own spawns only via `NPC.NewNPC`** with synced identity, spawned at validated lane anchors, *offscreen from all players* (≥ 55 tiles) but inside the flow-field region. We never override `Main.spawnRate` globally (that fights every QoL/spawn mod on the planet) and never touch town spawn logic.
- **Traffic shaping:** during our raid, vanilla hostile spawns near town naturally crowd out via cap pressure — that's fine and intended. Sufficient: our squads *are* the event; we don't need to suppress anyone else's spawns.
- **Despawn hygiene:** our raiders get a lifetime cap (e.g. 4 in-game minutes past raid end), retreat-despawn at lane edge, and hard cleanup on phase abort. If the director dies (save reload, host migration), brains see "no director state" and become inert — orphaned enemies just behave vanilla. **Every failure path degrades to vanilla Terraria, not to broken Terraria.**

---

## 8. Friendly AI (town NPCs, summons, pets)

Same philosophy: bias, never override. Town NPCs have their own housing/teleport-home AI in vanilla and in QoL/furniture mods; replacing it is a griefing incident waiting to happen.

- **Town NPCs:** during Raiding phase only, bias velocity toward their housing tile when a hostile is within ~20 tiles (they already flee-threat logic in vanilla; we add *pre-positioning* — they drift home earlier during probes). Never move them into unclaimed tiles, never swap their housing, never touch their `townNPC` home assignment. If a mod changes town NPC behaviour, our bias is just a nudge they may ignore — fine.
- **Summons:** `GlobalProjectile` friendly-minion steering — formation offsets around player (ring/spread so 8 summons don't stack on one pixel), focus-fire bias toward squad primary target (shared target read from attacker side). Respect minion count/whip mechanics; we only bias *positioning*, never damage, never count.
- **Pets:** cosmetic formation only (trail offset). Lowest priority, first to cut.

Friendly brains run at 2 Hz, capped sample: only friendlies within 120 tiles of a town anchor or player matter. Cap tracked friendlies at 100; beyond that, oldest-out.

---

## 9. Performance budgets (hard numbers, enforced in code)

| Resource | Budget | Enforcement |
|---|---|---|
| Director logic | ≤ 1.5 ms/tick avg, 10 Hz | Time-sliced job queue (`TickScheduler`); jobs have deadlines, unfinished work defers |
| Brain ticks | Enemy: 4 Hz staggered; Friendly: 2 Hz | Per-entity timer offset by `netID % staggerWindow`; never all NPCs same tick |
| Flow field build | ≤ 2,000 cell expansions/tick | Sliced BFS, cached last-good field |
| Tracked enemies | ≤ 200 brains; beyond → steer only squad members | SquadManager priority queue |
| Tile sampling | Never full-neighbourhood scans per NPC | Cell cache + rotating-change-detection subset |
| Allocations | Zero per-tick LINQ, zero closures in hot paths | Pooled vectors, reusable scratch buffers, no `foreach` over `Main.npc` without early-out |
| Save size | < 16 KB | Fixed-size lane/trait arrays only |

Debug overlay (`F9` toggle, client): tick ms graph, active brains, field rebuild state, lane costs for current raid. This overlay is a *shipping feature* for the modded-player audience — it's how they verify we're not the reason their 100-mod pack lags. **Ship it.**

Perf tier config: `Auto / Low / High`. Auto measures frame time over 10 s windows and downgrades brain Hz / field radius before it ever touches gameplay-affecting settings. On potato hardware we get dumber, not laggier.

---

## 10. Multiplayer sync

- **Host executes; clients observe.** Phase, lane choice, spawn orders, memory = server state only. Client-side brains are *disabled* for enemies in MP (server sends authoritative NPC positions anyway via vanilla).
- Sync: `ModPacket` on director events only (phase change, raid start/end, lane costs snapshot on raid start, memory digest nightly). Not per-tick. Joining mid-raid client requests snapshot; director replies with current phase + lane costs + alive-squad summary. If we miss it, client just sees enemies — acceptable degradation.
- `ModSystem.NetReceiveWorld` / `SyncWorld` for the memory TagCompound (versioned blob, same migration rules).
- Single-player is just host-with-one-client — no separate code path. This rule alone prevents 90% of MP desync bugs in this genre of mod.
- **Dedicated server:** must work headless. No client-only types in director code paths, no `Main.mouseX` in server assembly logic, debug overlay compiled but inert server-side.

---

## 11. Compatibility with 100+ mod stacks (the real product requirement)

1. **Public API only.** No reflection into other mods' private fields to "be smarter." Reflection reads of public, documented surface (e.g. checking a mod's `Mod` presence for a soft-integration call) is allowed, wrapped in try/catch, and must fail silently to vanilla behaviour. No IL editing, no MonoMod hooks on foreign types — stated as a hard rule in CONTRIBUTING.
2. **Soft dependency graph:** Calamity/Fargo/Thorium/etc. are *detected*, never *required*, never hard-referenced. Integration = trait-tagging their enemies correctly via heuristics (section 3.4) + boss exclusion (section 3.3). We do not call their APIs to buff/nerf. If they raise caps, use custom spawners, or run their own event systems, we defer (dormant during their events, budget headroom respected).
3. **AI override collision policy:** unknown modded AI wins, always. Our ≤0.35 velocity bias is deliberately weak enough that an aggressive custom AI reads as itself. If a modded enemy's observed speed is near-zero (stationary turret-type), bias weight scales to ~0 — we detect "this thing doesn't move like a walker" and leave it alone. Turrets that we shove around are hilarious; players will still report it as a bug.
4. **Projectiles:** `GlobalProjectile` only for (a) observing ranged traits, (b) friendly summon formation. Never modify enemy projectiles. Never maxUpdates/damage games.
5. **No touching** other mods' `GlobalNPC` instance data, their `ModPlayer` fields, their statics. Our namespace is `Hysteria.*` and stays there.
6. **Config humility:** every feature toggleable server-side, defaults on but conservative. A player who disables everything should get a director that does nothing — and perf identical to vanilla-with-our-mod-installed-but-off. We will test exactly that configuration.
7. **Load-order independence:** don't assume we're first/only `GlobalNPC`. Use `InstancePerEntity`, unique field names, no global mutable state keyed by type IDs that other mods reuse.

**Known compat landmines to test explicitly:** cap-raising mods (our budget must yield, not fight), spawn-rate mods (we don't touch the rate, verify), boss mods with phased adds (exclude adds while boss alive), QoL mods that auto-sort/teleport town NPCs (our friendly bias must be idempotent against them), enemy-modifier mods (their modifiers must survive our steering — we never clear `npc.ModNPC` state), and minimap/map mods (no API use, fine).

---

## 12. Risks, ranked

| # | Risk | Severity | Mitigation |
|---|---|---|---|
| 1 | Steering a modded boss/minion → catastrophic bug reports | **Critical** | Triple exclusion (flag + stat heuristic + boss-alive gate), unsure = exclude |
| 2 | Pathing into player builds / griefing perception | **Critical** | Doors impassable, player tiles = natural cost, no teleports inside builds, no tile edits ever |
| 3 | Perf death spiral in 100-mod packs (we're blamed regardless) | High | Hard budgets (§9), perf tier auto-downgrade, overlay proves our cost, feature-off = vanilla perf |
| 4 | Raid stacking on vanilla/modded events | High | Dormancy during any boss/event (§2), tested against Blood Moon + invasions + a boss-mod event |
| 5 | Save corruption on mod removal/update | High | Total-function migration, unknown keys ignored, load never throws |
| 6 | MP desync from client-side director logic | High | Host-only execution, event-packet sync, join-snapshot protocol |
| 7 | Enemies feel dumb/stuck → "AI mod" reviews | Medium | Stuck escalation ladder (§4.2), squad-shared targets, playtest tuning before new roles |
| 8 | Players game lane costs (fortress one side, farm other) | Medium | Novelty discount + noise + success-memory decay = rotation is forced by design; that's intended counterplay, documented in-game |
| 9 | Retreat-despawn exploited for drop/loot farming | Medium | No drops on retreat-despawn, lifetime caps, retreat only below morale threshold |

---

## 13. Testing strategy

- **Benchmark harness:** scripted raid in a flat test world + a player-built town (imported schematic), 60 tracked raiders, measure tick ms / frame ms / allocation (GC counts). Budget failures block merge, not "note for later."
- **Compat smoke pack:** one real 100-mod pack build (popular boss mod + enemy-modifier mod + cap mod + QoL stack, fixed versions pinned in CI readme). Smoke Nodo tests: world gen, day cycle, night raid, boss fight (verify dormancy), Blood Moon, multiplayer join mid-raid, save/reload, mod-disable reload (save migration).
- **Soak test:** 3 in-game days unattended with director running: no memory growth, no leak in brain count, save size stable.
- **Failure injection:** kill director mid-raid (reload), corrupt save blob (fuzz TagCompound load), host leaves MP mid-raid. Expected: vanilla behaviour, no crash, in all cases.
- **Multiplayer matrix:** listen server 2P, dedicated 4P, late-joiner during Peaking phase.
- **Readability playtest:** blind players watch a raid, must correctly name the entry lane and the squad's focus target within 30 s. If they can't, we fix tells before adding features.

---

## 14. Build order & cuts

**Phase 0 — Skeleton (week 1):** mod shell, config split, director ModSystem with phase machine stub, debug overlay, save/load with version field. *
