# Moonlit Hysteria v0.1 ticket slice (probes + critters + forecast)

Prepared 2026-12-13 from SPEC.md v0.4 and planning/SYNTHESIS.md;
updated 2026-12-13 evening against SPEC.md v0.8 (rounds 2-3, voice
corrections 1-2, nonsense-layout rule). Status: draft for user review.
Nothing here authorizes building yet; the user was still riffing on
design when this was sliced. Note: planning/round3/01-voice-copy.md
(copy bible v1, chat voice) is superseded by voice correction 2 in
SPEC.md, and round3/08-voice-copy-v2.md is empty (seat egress failed),
so the v2 copy pass is still owed before any player-facing text ships.

## Why probes only

SPEC.md's older "v0.1 prototype" section describes a full night raid.
The seven-seat planning round converged on a smaller v0.1: director
skeleton, town detection, probes only (no raids), attention, config,
Calm/Stirring. Exit bar from the synthesis: 20h vanilla, probes
readable, multiplayer sync works. This slice follows the synthesis,
not the older spec section. Locked user direction that constrains
every ticket: no new enemies, systems layer over the player's existing
stack, lightweight/performant, per-player pressure settings, faction
memory in lite form later (not v0.1), era-capped storyteller math
later (attention stub only in v0.1).

## Tickets

### HYS-01 Director + blackboard skeleton
- ModSystem director ticking on a timer, not per frame.
- World save/load for director state (attention, probe history,
  entry-arc records) with versioned schema.
- Server-authoritative in multiplayer; clients receive state sync.
- Accept: empty mod loads in vanilla tModLoader, state survives
  save/reload and a dedicated-server join, no per-frame allocations
  in the tick path.

### HYS-02 Town + entry-arc detection
- Detect town centre from housed NPCs; classify approaches as
  west/east/above/below/interior arcs.
- Nonsense-layout rule (SPEC v0.8): never judge architecture. Read
  only signals vanilla trusts (valid housing, NPCs living there,
  beds/spawn, doors, light, pylons); block type agnostic, unknown
  modded blocks neutral, cohesion a soft bonus never a requirement.
  No valid town: anchor on player spawn/bed. Arcs are relative to
  the town anchor, not the building shape.
- Cache arc costs; recompute on probe results or housing change,
  never per tick.
- Accept: arena world with two towns picks the scouted/nearest town
  deterministically and logs the choice; no pathfinding storms
  (director budget logged per tick); shoebox-prison, sky-base,
  underground, open-air platform, and modded-block towns all detect
  as towns (rig matrix in HYS-07).

### HYS-03 Attention stub
- Attention rises from loud actions (boss kills, mining, kills,
  town growth), decays over time and faster during peaceful
  building/AFK. Era caps the band even in the stub: a rich new
  player must not read as capable (coins log-scaled, storage ignored).
- Visibility (meter vs hints vs text) is an open user call; ship
  debug-only readout behind config so the call does not block v0.1.
- Accept: scripted activity raises attention, idle building lowers
  it, values stay inside the era band in telemetry.

### HYS-04 Trait classifier with safe fallback
- Assign ambient behaviour by traits (movement family, attack style,
  size, HP/damage tier, knockback resist, boss/friendly flags,
  aiStyle family, projectile use), never hardcoded NPC type lists.
- Unknown/modded enemies: safe ambient behaviour only. Bosses exempt.
- Accept: vanilla roster classifies with zero unknowns; an unknown
  test NPC from a dummy mod gets fallback, not a crash or a role.

### HYS-05 Probe squad behaviour
- Small scout squads at attention thresholds, telegraphed before
  arrival (critters first per HYS-08, text rare and plain), one
  night ahead where pacing allows. One-night-one-owner: no probe
  pressure stacked on a blood moon / invasion night.
- Fleeing rules (round 2): scouts/leaders/mauled squads flee, that
  is the memory mechanic; ambient grind targets, event enemies,
  bosses, and unknown enemies never flee; chase capped ~15s, then
  it turns and fights or despawns clean. AFK farms untouched by
  default: idle player gets vanilla ambient behaviour, no probes
  sent to watch a farm arena.
- Scout escape records the entry arc it used; killing scouts is
  counterplay (weaker/smarter next probe, never HP/damage padding).
  No raids, no door/tile damage in v0.1.
- Steer-don't-drive: PostAI velocity bias only, never npc.ai[].
- Accept: probe arrives from a logged arc, flees at low HP, escape
  writes entry-arc memory; ambient farm targets never flee in the
  same run; insta-delete in an OP stack still logs spawn
  side/position.

### HYS-06 Config: Calm/Stirring + per-player pressure stub
- Built-in tModLoader ModConfig only, three layers max (server,
  client, per-player); do not reinvent sliders. Five presets on top
  (cozy builder, vanilla, hyper-modded OP, spice my boring run,
  hardcore); house voice allowed here, audience opted in.
- World config: Hysteria level (Calm/Stirring for v0.1), probes
  on/off, probe frequency, per-system kill switches.
- Per-player pressure slider stub: targeting preference and
  attention contribution only; handicap invisible to other players.
- Chattiness: Silent / Vanilla-ish (default) / Chatty. Default
  dialogue extends vanilla NPC personalities in vanilla style;
  system messages minimal and plain; no staccato aphorism fragments,
  no chat slang in NPC mouths by default (voice corrections 1-2).
- Accept: Calm spawns no probes; two players with opposite sliders
  in one world get measurably different probe attention in telemetry;
  Silent produces zero Hysteria text.

### HYS-07 Telemetry + z820 rig hooks
- JSONL log: probe spawn arc, outcome (killed/escaped), attention
  before/after, director tick cost, zero-griefing assertions
  (no tile/storage damage events).
- Scenario hooks so the z820 rig can spawn probes against dummy
  players later; v0.1 only needs the log format and assertions.
- Accept: one scripted probe run produces a complete JSONL record;
  assertion failure is loud in the log, not silent.
- Rig matrix must include nonsense layouts before shipping:
  shoebox NPC prison, sky base, underground town, open-air
  platform town, modded blocks everywhere, no-town spawn anchor.

### HYS-08 Critter warnings + dusk forecast (added round 2-3)
- One cached threat vector; critters scatter/freeze/drop in a
  readable language (birds burst from the probe entry side,
  fireflies to ground level on high-pressure nights, bunnies stop
  and face the trouble). PostAI velocity bias only, hard perf caps,
  unknown modded critters untouched. Visual first, text rare.
- Dusk forecast: one plain line max, vanilla-ish register, only
  when it changes a decision (moon/weather/pressure). No fragment
  haiku, no trailer voice.
- Accept: scripted probe approach triggers bird scatter from the
  correct side with no text at default chattiness; critter tick
  cost inside the director budget in telemetry; forecast line
  passes the voice-correction examples (would not look at home on
  a black t-shirt, would not read as chat slang).

## Explicitly not in v0.1

Raids, roles beyond scout, adaptation composition shifts, faction
grudges/truces, named returning leaders, friendly-AI militia, new
items, tribute. Those land v0.2+ per the synthesis roadmap.

## Open calls that do not block this slice

- Attention visibility (meter / item / hints only) — debug readout
  covers v0.1.
- Door/tile damage — probes do not damage anything in v0.1.
- Friendly AI core vs toggle — no friendly AI in v0.1.
- Tribute and multi-town raid target — raids are v0.2.

## Suggested order

HYS-01 -> HYS-04 -> HYS-02 -> HYS-03 -> HYS-08 -> HYS-05 -> HYS-06 -> HYS-07
(critters before probes so telegraphs exist first; telemetry assertions
written alongside HYS-05, finished last).
