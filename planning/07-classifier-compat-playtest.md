# Moonlit Hysteria — Seat 7: Compatibility & Automated Testing

**Core position:** Do not classify enemies by *identity*. Classify by *observed behaviour + static traits*, cache per type, and fall back to vanilla melee chaser. If we hardcode `CalamityEnemyType == Tank`, we break on every update and on the 100-mod stack. If we observe, we are pre-compatible with mods that don't exist yet.

Same for testing: the z820 proves *logic, stability, performance, and role compliance*. It does not prove *fun*. Budget accordingly — automation kills regressions, humans kill bad design.

---

## 1. Enemy Classifier

### 1.1 When classification happens

Two-stage. Never decide permanently at spawn.

**Stage A — Static profile (on first spawn of a type, cached forever):**
Read only cheap, synced, vanilla fields. No reflection on first pass. Cache key: `NPC.type + lifeMax bucket + width/height`. Different modded variants must not collide.

**Stage B — Observation window (first 4 seconds of life, or first 300 ticks):**
Track per-instance: contact damage dealt vs. projectile damage dealt, displacement, preferred range band, projectile spawn count, stuck time, velocity profile. Only promote/demote role if observed evidence contradicts static guess by a margin. This catches modded enemies whose `aiStyle` lies.

Re-evaluate once at 50% HP for enrage-phase trait flips (leaper becomes flyer, etc.). No continuous reclassification — jitter kills readability.

### 1.2 Signals to read

| Signal | Source | Why it matters |
|---|---|---|
| `aiStyle` family | `npc.aiStyle` (chaser, fighter, jumper, flyer, worm, passive, etc.) | Strongest free signal. Group into families, don't trust exact value. |
| `boss` flag, `expert`, mini-boss sets | `npc.boss`, `NPCID.Sets.*` | Bosses are Anchors, not squad members. Never let Director reposition them. |
| `friendly`, `townNPC`, critter/tree sets | `npc.friendly`, `Main.npcTownMax`, `NPCID.Sets.NoTownCommon / Critters` | Absolute denylist gate. See 1.5. |
| `lifeMax`, `damage`, `defense` tier | Normalized vs. current progression era HP, not absolute | A 20k HP enemy in Hardmode is a Brute; in Pre-Hardmode it's a Boss-class error. Always era-relative. |
| `knockbackResist` | `npc.knockbackResist` | >=0.8 = Tank candidate. 0 = swarm/glass. This is more reliable than HP. |
| Size | `width*height`, `npc.scale` | > 60px wide = Brute space claim. Worm segments share type — handle head only. |
| Movement flags | `noGravity`, `noTileCollide`, `flyTime` / flight, swim sets | Flyer / Burrower / Ghost categories, entry-point logic. |
| Contact vs. ranged, *observed* | Damage source attribution over 4s window; projectile spawn hooks | `aiStyle` says fighter, but it shoots every 90 ticks? It's a Skirmisher. |
| Summoner / support behaviour | Spawns other NPCs (`NewNPC` during its life), heals, buffs — observed spawn events | Support role. Vanilla has almost none; modded has many. Static read misses it. |
| Spawn biome / context | `npc biome flag`, cavern vs. surface at spawn | Only for raid entry flavour. Never for role. Biome lies in modded worlds. |
| Velocity profile | Sampled `velocity` over window: horizontal-dominant, vertical bursts, hover | Distinguishes Leaper (bursty vertical) from Chaser (steady horizontal) even with same aiStyle. |

**Explicitly do NOT read:** mod-internal fields via reflection (fragile, breaks on update), name strings, sprite size alone, or other mods' globals. Optional reflection is Stage C, opt-in only, behind try/catch.

### 1.3 Roles (the only output)

Director doesn't need 20 roles. Eight, mutually exclusive primary + optional tags:

1. **Basher** — ground melee chaser. Default. Safe.
2. **Skirmisher** — ranged, keeps 8–16 tile band, periodically repositions.
3. **Leaper** — melee, bursty vertical/horizontal jumps, flanks via arcs.
4. **Flyer** — aerial melee/ranged, ignores terrain mostly.
5. **Burrower / Phaser** — noTileCollide or burrows, emerges at range.
6. **Brute** — high HP tier + high knockbackResist + large. Anchors a probe, ignores shoves.
7. **Support** — spawns minions, heals, or buffs. Director protects it, kills it first.
8. **Anchor** — boss / miniboss / unique. Director registers it, never repositions it, raids plan *around* it.

Tags (orthogonal): `Swarm` (lifeMax low, count high), `WormHead`, `Ghost` (passes tiles, noGravity), `Passive` (denylisted).

Squad composition = pick 1 primary per enemy. Tags modify entry point and retreat rules only.

### 1.4 Scoring rules

Weighted score per role, normalized 0–1. Winner takes role if score >= 0.45 *and* leads runner-up by 0.12. Otherwise fall back to Basher. Boring is safe.

```
Skirmisher += 0.40 * (projectileDamageShare) 
            + 0.25 * (aiStyle in ranged family)
            + 0.15 * (observed minRangeBand > 6 tiles)
            - 0.30 * contactDamageShare

Leaper       += 0.35 * (aiStyle == jumper/fighter)
            + 0.35 * (vertical velocity bursts: >3 sign changes / 2s with high magnitude)
            + 0.15 * (grounded 70%+ of window)

Flyer        += 0.45 * (noGravity or flight aiStyle)
            + 0.25 * (ground contact < 20% of window)

Brute        += 0.45 * (knockbackResist >= 0.75)
            + 0.30 * (lifeMax era-tier >= 0.8 quantile for era)
            + 0.15 * (area >= large threshold)

Support      += 0.60 * (spawnedOtherNPCs >= 1 in window)
            + 0.30 * (heal/buff projectile or aura observed)

Burrower     += 0.50 * (noTileCollide and not Flyer)
            + 0.30 * (disappears/reappears or alpha flicker pattern)
```

Opinionated rules that override math:

- `boss == true` → **Anchor**, unconditional. No exceptions, no config can change this except explicit per-type override.
- `worm head` (aiStyle worm family + segment linkage) → Basher-equivalent movement handled by vanilla; role = Brute-tagged Basher, Director never tries to flank-separate segments.
- `knockbackResist >= 0.9` and `lifeMax` top decile → Brute even if it shoots. A shooting tank is still a tank frontline.
- Observed data beats static data 2:1. If it never deals projectile damage in 4s, it is not a Skirmisher no matter what aiStyle says.

Unclassified / ambiguous → **Basher, Swarm tag if cheap**. Basher behaviour must be a strict superset of vanilla chaser with better stuck-recovery only. Worst case, an unknown modded enemy behaves vanilla. That's the compatibility guarantee.

### 1.5 Denylists (hard gates, before scoring)

Never classify, never adapt. Checked every spawn, cheap set lookups:

- `friendly`, town NPCs, pets, summons, sentries, critters, butterflies/birds/squirrels, dummy targets, training dummies, escort/rescue NPCs, statue-spawned decorative NPCs pre-flagged by their mod.
- `NPCID.Sets.IsDragonfly` style critter sets, `NoTown`, harmless passive animals.
- Any NPC with `townNPCs == true` or housed flag.
- Boss summon props / ritual objects (usually no damage, static) — classify as `Passive`, Director ignores.
- Player-owned minions: if spawn source traceable to player, exempt. Modded summons are the #1 grief risk — an adapted pet that leashes wrongly feels like the mod broke my build.

Denylist failures are the worst bug class we can ship. When in doubt, exempt.

### 1.6 Registration API for other mod authors (`Mod.Call`)

```csharp
// Versioned, string-keyed, all calls wrapped, unknown keys are no-ops.
ModContent.GetInstance<HysteriaMod>().Call("HysteriaAPI", "v1", "RegisterRole",
    npcType, "Skirmisher", new { priority = 80, tags = new[]{"Swarm"} });

Call("HysteriaAPI", "v1", "Exempt", npcType);                      // never adapt this
Call("HysteriaAPI", "v1", "ProvideSignal", npcType, "isSupport", true);
Call("HysteriaAPI", "v1", "OverrideTraits", npcType,
    new Dictionary<string,float>{{ "knockbackResist", 0.95f }});
```

Rules: prefix is ours in product naming (`Hysteria`), no other mod's name in API strings. All calls return `bool success` + error string, never throw into caller's load. Registration is *advisory*: observation window can still override a registered role if the enemy objectively behaves otherwise — authors register intent, reality wins.

Provide a one-page author doc + sample mod. Target: a Thorium-scale author spends 10 minutes, not a migration.

### 1.7 Config overrides (player-facing and pack-facing)

Three layers, highest wins: **per-type JSON override file > Mod.Call registration > classifier score > Basher fallback.**

- `config/classifier_overrides.json`: `{ "NPCTypeID or ModName/TypeName": { "role": "Leaper", "exempt": false } }` — shipped example file with vanilla examples documented. Players and pack makers fix weird modded enemies without code.
- In-game toggle per role family: disable Support adaptation, disable Flyer repositioning, etc.
- Global `AdaptationMode: Full / VanillaOnly / Off`. `VanillaOnly` is the support escape hatch for broken stacks — classifier still runs, Director only touches non-modded types.

### 1.8 Pre-compat posture

Load order: depend on nothing, reference no other mod assemblies. Optional compat is runtime detection (`ModLoader.TryGetMod` by internal name) behind null checks, feature-flagged off if absent. Classifier cost budget: static profile computed once per type; observation is per-instance counters, no allocations in tick. Cap concurrent observed instances at 64 — beyond that, reuse static profile. On a 100-mod stack, a raid spawning 40 unknowns must not become a profiling event.

**Cut list for classifier:** ML / learned weights (unexplainable, untestable), per-projectile-type analysis (damage-share is enough), biome-based role inference, reflection into mod internals for v1. Add reflection compat only after a specific popular mod's support role proves undetectable by observation.

**Biggest risk:** a modded enemy that is a summoner/support but spawns minions only at <50% HP. Observation window misses it, Director treats it as Basher, focuses it wrong. Mitigation: 50%-HP re-evaluation + spawn-event listener stays active for the enemy's whole life for Support promotion only (one-way promotion, never demotion).

---

## 2. Automated Playtest Rig (z820)

### 2.1 Architecture — two processes, one truth

**A. Compiled test companion mod (`HysteriaTestRig`, never shipped to players)**
Loads alongside Hysteria in test profiles only. Provides:
- Scenario runner: executes a scripted scenario list, drives spawns, sets difficulty era/global difficulty, freezes Director RNG seed for reproducibility.
- Dummy player controller: directly sets `player.velocity`, `moveDir`, teleports, god-mode flag, weapon firing — bypasses real input. Server-side dummy (a `Player` object driven by the mod) for logic tests; client-local dummy for rendering tests. Opinionated: **direct velocity control, not simulated keypresses.** Keypress automation via OS input is flaky and slow; velocity control tests the same Director code paths.
- Telemetry emitter: structured JSONL to file, one event per tick-sample (throttled to 10 Hz per enemy), scenario summary at end. No chat spam, no screen text parsing.
- Screenshot trigger (client mode only): `Main.screenshot` capture at scenario beats.

**B. Dedicated server harness (headless, primary)**
tModLoader server (`-server -world <arena.wld> -modpath ...`), driven by a shell/Python orchestrator on the z820. Server proves: classification correctness, role compliance, path/stuck behaviour, Director raid composition, performance. No rendering needed — fast, parallelizable.

**C. Client harness (secondary, Xvfb/virtual display on Linux z820)**
One real client instance, Xvfb :99, screenshots at beats. Proves: tile collision visuals, entity overlap readability, HUD Director indicators. Slow (GPU-less software render), run nightly subset only, not per-commit.

### 2.2 Arena worlds (pregenerated, version-controlled, never regenerated in CI)

Four `.wld` files, generated once by hand, committed as binary fixtures:

1. **Flat** — 2000×300 flat surface, spawn pads marked. Classifier + range-band tests.
2. **Town** — flat surface + enclosed player housing block with marked protected tiles. Raid leak / griefing tests (no storage/wiring damage is an assertion, not a hope).
3. **Vertical** — platform towers, shafts, ledges. Leaper/Flyer/Burrower path tests.
4. **Cavern** — enclosed caves with choke points. Stuck detection, burrower emergence.

Each arena has named teleport anchors and spawn zones encoded in the test rig config, not in world edits — worlds stay immutable.

### 2.3 Scenario DSL

Plain YAML, one file per scenario, readable by any seat:

```yaml
scenario: skirmisher_respects_band
world: flat.wld
era: hardmode
difficulty: Stirring
seed: 12345
setup:
  - dummy_player: { at: [1000, 200], godmode: true }
  - give_weapon: [TestRifle, infinite]
spawn:
  - { type: Vanilla/BloodZombie, count: 3 }
  - { type: Vanilla/SkeletonArcher, count: 3 }
  - { type: Modded/*, count: 5, note: "whatever the active stack provides" }
run_ticks: 3600   # 60s at 10Hz sampling
assert:
  - role_of: SkeletonArcher == Skirmisher
  - skirmisher_range_band_compliance >= 0.70   # % samples in 8-16 tiles
  - basher_time_to_contact_p50 < 6s
  - stuck_events == 0
  - protected_tiles_damaged == 0
```

Modded spawns in scenarios use a *category query* (`any enemy the classifier calls Skirmisher`) rather than a hardcoded type list — the rig discovers candidates from the active stack at runtime. This is how we test unknown content without listing it.

### 2.4 Telemetry & assertions

Per-enemy sampled record: type, assigned role + scores, position delta, velocity, state (Director-ordered vs. vanilla), contact/projectile damage dealt, stuck timer.

Assertions (the regression suite):
- **Classification:** expected role match rate >= 90% on vanilla golden set (hand-labelled 40 types). Modded set: no crash, role assigned, not Anchor, plausible band.
- **Role compliance:** Skirmisher in-band %, Leaper airborne burst frequency, Flyer ground-contact %, Support promotion latency after first spawn event.
- **Path success:** time-to-first-damage, % reaching within 3 tiles of dummy within X sec, path success on Vertical arena.
- **Stuck detection:** displacement < 0.5 tile over 3s while Director-ordered to move = stuck event. Budget: zero on Flat, <2% samples on Vertical/Cavern.
- **Griefing guard:** zero tile damage in Town arena protected zone, zero storage/wiring interaction events (hook asserts in test rig).
- **Performance:** tick ms p95 on z820 per stack tier; fail if Director+classifier adds >2ms/tick at 40 active enemies. (z820 numbers are relative, not absolute — track delta vs. baseline stack, never vs. a laptop.)
- **Fallback safety:** every spawned unknown type ends as *some* role within 1s. No `null`/unclassified leaks surviving to 5s.

### 2.5 Screenshot & log analysis by AI seats

- **Screenshots (client harness):** captured at scenario beats (spawn, mid-fight, retreat). AI seats get a fixed checklist per image: enemies visibly overlapping into one sprite blob? Skirmisher inside melee range? Enemy inside housing tile it shouldn't reach? HUD indicator obscured? AI vision on screenshots is a *smoke detector*, not a judge — any flagged image goes to a human seat queue. Never auto-pass on "looks fine."
- **Logs/JSONL:** AI seats run nightly triage: parse telemetry, cluster failures by role/stack, produce a one-page diff vs. yesterday ("Leaper stuck +4% on Cavern with Stack C enabled"). Humans read the diff, not 40MB of JSONL.
- **Determinism check:** same seed + same scenario twice = same raid composition and same classification outcomes. Divergence = nondeterminism bug filed automatically. (tModLoader multiplayer sync will fight this — server-side single-client scenarios only for determinism tests.)

### 2.6 Mod-stack regression matrix

Run in order of increasing pain; stop-lists, not combinatorial explosion:

| Tier | Stack | Runs |
|---|---|---|
| 0 | Vanilla only | Every commit — full scenario suite |
| 1 | Vanilla + QoL/small conveniences (3–5 mods) | Nightly |
| 2 | Vanilla + one large content mod (Thorium-scale) | Nightly, classifier discovery mode |
| 3 | Vanilla + two large content mods + overhaul-style mod | Weekly |
| 4 | "Kitchen sink" maximal stack the z820 can load (~50+ mods) | Weekly / pre-release only |

Each tier is a frozen mod set with pinned versions, stored on the z820. Version pinning is non-negotiable — "latest" makes failures unreproducible. Tier 4 is a crash/blacklist detector, not a balance test. Opinionated cut: **no 100-mod combinatorial matrix.** It proves nothing a tiered ladder doesn't, and burns the machine for days.

### 2.7 Phases

- **Phase 1 (weeks 1–2):** Test rig mod skeleton, Flat arena, dummy player, telemetry JSONL, 8 vanilla scenarios (classification golden set + range compliance + stuck). Server harness working from a script.
- **Phase 2 (weeks 3–4):** Town/Vertical/Cavern arenas, griefing assertions, determinism check, Tier 0 nightly. Screenshot capture on client under Xvfb, human-reviewed.
- **Phase 3 (weeks 5–6):** Tier 1–2 stacks, classifier discovery scenarios (runtime candidate query), performance budgets enforced in CI-style gate.
- **Phase 4 (pre-release):** Tier 3–4 weekly, AI-seat nightly triage reports, failure clustering dashboard (simple HTML from JSONL, no infra).

### 2.8 What this proves vs. what it cannot

**Proves:** classifier assigns sane roles to unseen content; Director raids compose legally; enemies don't get stuck on flat/vertical terrain; no town griefing; performance delta acceptable; regressions caught within a day; mod-stack load crashes localized to a tier.

**Cannot prove:** whether a raid *feels* fair or readable; whether counterplay is discoverable; whether difficulty eras ramp at the right *felt* pace; whether automation of dummy-player combat transfers to a human who dodges, builds, and panics; multiplayer latency feel; long-session fatigue; accessibility. Dummy players don't get surprised, don't misread a flank, don't have a favourite farming spot the Director keeps invading.

Therefore: **every Phase gate still requires a human session** — one seat playing Tier 0 and one playing the current top stack, with a written "what surprised me" note. Automation decides *whether we may ship*; humans decide *whether we should*.

**Cut list for testing:** full bot playthrough of progression (fake players can't beat modded bosses reliably — brittle and slow), video-frame AI analysis (screenshot beats are enough), OS-level input simulation, cloud CI (z820 is the CI; protect it from public/'latest mod' contamination).

**Top risks:** (1) server/client AI divergence — some modded enemy AI behaves differently headless; mitigation: client harness spot-checks Tier 2 classifications. (2) z820 performance flattering us — budgets are deltas, and one human laptop sanity run per phase is mandatory. (3) AI screenshot review false-negatives — humans own pass/fail on any flagged or sampled-pass image.

---

## Summary of opinionated calls

1. Observe behaviour, never trust identity. Basher fallback is the compatibility promise.
2. Bosses are Anchors. Friendlies/pets/summons are untouchable. When in doubt, exempt.
3. API is advisory; overrides are JSON; reality (observation) beats registration.
4. Test rig = server-first, direct-velocity dummy players, YAML scenarios, JSONL telemetry, Xvfb client only for screenshots.
5. Tiered pinned mod stacks, golden vanilla set, zero-griefing assertions. No combinatorial testing, no bot playthroughs.
6. Automation gates shipping; human play decides quality.
