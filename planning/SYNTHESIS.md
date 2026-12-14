# Moonlit Hysteria — seat planning synthesis

Seven ember seats planned in parallel (01-07 in this folder), briefed with
web scans of Terraria neighbours and other games' AI systems. This is the
consensus, the disagreements, and the calls that need a human.

## Consensus (all or nearly all seats)

1. **The moat is the campaign layer.** Nobody else does persistent,
   readable, cross-wave learning. Overhaul owns the moment, Fargo/Infernum
   own bosses, Enemy Modifiers own per-enemy flavour, Corruption Overhaul
   owned the reactive world and vacated it. We refuse those fights:
   no boss rewrites, no player movement/combat changes, no modifier
   slot machine, no biome spread grief.
2. **Steer, don't drive (tech cardinal rule).** Don't replace enemy AI in
   PreAI. Run our brain in PostAI and apply a capped velocity bias
   (w <= 0.35, speed capped near the enemy's own cruise speed), never
   write npc.ai[]. Their AI mostly wins; we nudge goals. This is what
   survives 100+ mod stacks.
3. **Classifier observes behaviour, never trusts identity.** Trait scoring
   from movement/attack/size/tier/flags; bosses are Anchors (exempt),
   friendlies untouchable, unknown = safe Basher fallback. Mod.Call API
   is advisory, config overrides are JSON, observed reality beats
   registration.
4. **Director pacing, not difficulty amplitude.** L4D build-up/peak/relax
   intensity graph; raid budget as composition points (RimWorld reformed:
   NPC count + era, never wealth punishment); guaranteed rest nights;
   telegraph adaptation one night ahead, in plain text ("they remember
   you sniped from the west roof").
5. **Morale and leaders.** Halo-style behavioural identity, banner/leader
   death panics or scatters the squad, retreat = the memory carrier.
   Entry-arc memory (west/east/above/below/interior) is the readable
   "world learns" promise; full GOAP, nemesis captains, mandatory horde
   calendar, and stat inflation are explicitly cut.
6. **Fun-killers are known and testable:** unfair ambush (raid during boss/
   event/inside house), hard-counter lockout (composition shift capped
   ~+/-40%, needs two probes), nightly weariness, probe insta-delete in
   modded stacks (log spawn side/position even if kills are instant),
   NPC death spiral, rubber-band rewarding death, readability failure,
   performance death. Each has a log metric and a fix.
7. **Automated rig gates shipping, humans decide fun.** z820 server-first
   harness, pregenerated arena worlds, scenario DSL, JSONL telemetry,
   zero-griefing assertions, tiered pinned mod stacks (vanilla / QoL /
   big content / high NPC cap). No combinatorial testing, no bot
   playthroughs.

## Roadmap the seats converged on

- v0.1 foundation: director/blackboard skeleton, town detection, probes
  only (no raids), attention, config, Calm/Stirring. Exit: 20h vanilla,
  probes readable, multiplayer sync works.
- v0.2 first raids: roles, retreat, rewards, alarm/barricade items.
- v0.3 learning loop: full adaptation memory, morale, scout escapes.
- v0.4 eras 3-5 + friendly AI (militia, pets, summon formation).
- v0.5 stack hardening: Mod.Call API doc, blacklist UI, perf pass, presets.
- v0.7 content era, v0.9 balance/accessibility, v1.0 ship with compat
  matrix and <2ms/frame raid-peak budget.

## Disagreements needing a human call

1. **How much new content?** Seat 1 wants a Warden NPC, essence economy,
   elite variants, a Codex UI, moon court. Seats 2/3/6 warn content
   dilutes the campaign moat and vanilla+ feel. Big mod vs lean layer.
2. **Adaptation resistances?** Seat 1: resistance tints capped at 20%.
   Seats 2/3/6: composition/entry/timing only, resistances read as
   stat padding and opacity. Seat 1's own cut trigger: if opaque in
   playtest, cut resistances entirely.
3. **Tile/door damage?** Original spec: sappers break doors/barricades.
   Seat 3: never target doors, enemies test entry, they don't break
   builds. Seat 1: whitelist doors/beacons only, config off.
4. **Friendly AI load-bearing or toggle?** Seat 4 designs it as core;
   seat 2 says it's the biggest compat surface, ship toggleable, protect
   enemy-wave learning first if forced to choose.
5. **Attention visibility?** Seat 1: Codex UI + meter. Seat 6: text
   announcements are the fairness tool. Original spec left it open:
   visible meter, item, or felt through NPC hints only?
6. **Tribute / raid target with multiple towns** — still open from v0.1.

## Watchlist to verify before shipping (seat 2, all unverified)

Dynamic Difficulty exact mechanics, Many More Mobs cap mechanism, small
"smart enemies" workshop mods, random-AI mods, invasion/event overhaul
mods (likeliest silent-breakage source), Boss Checklist API, Thorium/
Spirit current state, QoL spawn-protection mods.
