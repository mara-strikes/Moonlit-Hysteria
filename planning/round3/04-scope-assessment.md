# Seat 4: Scope Assessment — Moonlit Hysteria is not one mod, it's like six trying to share a house

Honest answer up front: as specced, Moonlit Hysteria is **huge for a lightweight vanilla+ systems mod.** Not Calamity-huge in raw content, but worse in one important way — it's a persistent simulation mod that writes to the world every night, remembers what happened, and tries to play nicely with other mods doing the same thing. That's the most expensive category in tModLoader.

If you build everything on the sheet at once, you won't ship v1.0. You'll ship a cool director prototype in month two, then spend a year debugging friendly AI pathing in multiplayer with Calamity installed. That's where this kind of project dies.

## How big is this, really?

Let's break the spec into systems and what they actually cost to build *and maintain*:

| System | Build Cost | Maintenance Cost | Why |
|---|---|---|---|
| **Director** (nightly scheduler, pressure curve) | M-L | High | State machine + multiplayer sync + save/load + "don't spawn during boss/events" rules |
| **Probes** (scouts before raids) | M | Medium | Reusing vanilla AI helps a lot, custom AI/telegraphs hurt |
| **Raids** | L | High | Wave scaling, rewards, anti-frustration rules, modded enemy compatibility |
| **Adaptation** (enemies learn/counter playstyle) | L | Very High | You're making balance claims about builds you can't test. Every overhaul mod breaks your assumptions |
| **Faction memory** (goblins/pirates/etc remember) | L | High | Persistent per-faction data, decay rules, UI that makes it legible |
| **Nemesis-lite** (recurring named threats) | XL | Very High | Identity, memory, dialogue/text, spawning rules, death/perma-death rules. This alone is a mod. |
| **Friendly AI** (town NPCs/critters react, flee, help) | XL | Very High | Pathfinding, housing, doors, ranged enemies, MP. Terraria NPC AI is held together with tape |
| **Critters** | M-L | Medium | Cosmetic-only is cheap. Behavioral critters are another AI system |
| **Feel layer** (chat warnings, vibes, small touches) | S to build, infinite to creep | Low-Med | 5 good messages = afternoon. 200 funny messages = a writing project |
| **Config / presets** | M | Medium | Not optional for you. This is load-bearing — it's your "don't brick my playstyle" safety valve |
| **Per-player pressure** | L multiplier | Very High | Multiplies testing/sync complexity of *everything above* by 2-3x |

Total: roughly **a Fargo's Mutant + a Boss Checklist + a whole director overhauling invasions**, except those first two are mostly read-only and yours is write-access to the simulation.

### Comparison to mods people actually know

**Magic Storage, Recipe Browser, Cheat Sheet:** One system, done well. Read-only or single-purpose. A solo dev ships these and maintains them for years. Moonlit is 6-8 of these stapled together, and they interact.

**Fargo's Mutant:** The closest "systems/QoL at scale" comparison. It's big, but it's mostly toggles, crafting, and shops — deterministic stuff. It doesn't remember last Tuesday's raid or decide a Goblin should hold a grudge. Yours is a *simulation*, Fargo's is a *toolbox*. Simulation is 3-5x more bug-prone per feature.

**Calamity / Thorium:** Way more raw content, but content is linear work — make boss, make sword, done. You have no new enemies (good, that's a huge saving), but you're adding *behavioral* complexity on top of enemies you don't control. A Calamity boss rework can break your adaptation logic overnight. Content mods break additively; director mods break combinatorially.

**Infernum / special difficulty mods:** They only have to tune encounters they own. You have to not ruin encounters *everyone else* owns, in vanilla or a 100-mod pack. "Don't brick playstyles" with unknown mods is not a guarantee you can make — you can only make it *opt-out-able* and *conservative by default*.

Simple rule: **read-only mods are cheap, world-mutating mods are expensive, memory mods are the most expensive.** You're proposing three remembering systems (adaptation + faction memory + nemesis-lite) that all want to track overlapping stuff. Spec'd separately, they'll fight each other in code long before players see them.

## What it costs you in practice

Solo or tiny team, part-time, realistic estimates:

- **Everything as specced:** 18-30 months to a v1.0 you'd actually put your name on, with constant tModLoader patch breakage in between.
- **Cut-down version below:** v0.1 in 4-6 weeks, v0.5 in ~3 months, v1.0 in 6-9 months. Still a real project, but a finishable one.

Ongoing burden you have to budget for forever:
1. **tModLoader / Terraria updates** break spawning, NPC, and sync code every cycle. Budget ~1-2 weeks per major patch.
2. **Multiplayer sync** for per-player pressure + faction state. This is where solo devs quit. Test in 1P, 2P, 4P, join-mid-night, host migration — every release.
3. **Mod pack reality:** You cannot test 100+ mods. You need a blacklist/API and a kill-switch config per system, and you need to accept "unsupported with X, disable this subsystem" as a normal answer.
4. **Balance testing:** "Anti-masochism" is a feeling, not a number. Without a huge test matrix you'll tune by vibes and alienate either casual or expert players. Vanilla Expert solo should be your only v1.0 promise.

## A realistic version split

### v0.1 — Prove the director isn't annoying (ship this first, fast)
- Nightly director with **one** pressure curve and clear off-ramps (no raids during boss fights, player-built arena checks kept simple)
- **One probe type**, vanilla AI reskin/variant, no new enemy roster. Its job: show up, be noticed, send the warning chat. That's it.
- Congrats-level chat text in your actual voice — *"uh, something was just watching the town?? it bolted lol"* — applied to maybe 10-15 hand-written lines. This is your identity, spend here early because it's cheap and memorable.
- Config kill-switches for director + probes, and two presets only: Calm / Default.
- Per-player pressure: **global pressure scaled by player count**, not independent per-player directors. Save the real per-player system for later.

If v0.1 feels like an annoying spawn mod, nothing later saves it. This version tells you that in a month instead of a year.

### v0.5 — The actual mod
- Raids: **two types maximum, built on vanilla invasion framework** (Pirate/Goblin reskins with budget rules). No custom wave engine in v0.5.
- One merged memory system (see below) driving light adaptation.
- Presets: Calm / Default / Spicy. Eras become *preset bundles* (Early / Mech / Post-Moon Lord tuning tables), not a separate era system.
- Probe → raid → aftermath loop working in MP with save/load.
- Blacklist API + per-system toggles shipped, documented. This is your 100-mod compatibility story.

### v1.0 — Polish the edges, not new pillars
- Friendly AI **lite:** town NPCs flee/cheer/hide sensibly during probes and raids, critters scatter. No town defense squads, no NPC combat builds, no housing overhaul.
- Feel layer expansion: warning variety, post-raid barks, small critter variants (cosmetic + flee behavior only).
- Per-player pressure v1: individual pressure *modifiers* feeding the one global director, so two players can't desync the night.
- MP polish, config migration, localization-friendly text handling.

### Cut or defer indefinitely
- **Nemesis-lite as named recurring characters: defer to post-1.0, maybe forever.** Replace in v1.0 with a cheap trick — a raid leader tagged from vanilla enemies with a chat line and a slightly bigger health bar. You get 70% of the fantasy for 5% of the cost. Real nemesis memory (names, grudges, dialogue progression, permadeath) is a second mod wearing a trench coat.
- **Separate adaptation + faction memory: merge them.** One Threat Ledger: per-faction pressure/respect numbers that decay over time. Adaptation = ledger nudges raid composition toward 3 knobs only (melee density / ranged density / flying). Not per-enemy learning, not anti-build hard counters. Three knobs is testable; thirty is a research project.
- **Per-player independent directors: cut.** One director, per-player weights. Independent directors will desync multiplayer nights and double your bug reports.
- **Custom critter ecosystem: cut.** Cosmetic variants + flee behavior in 1.0. Anything with its own AI loop, breeding, or drops is scope theft.
- **Guaranteed 100-mod balance: cut that claim.** Promise vanilla + "works alongside big packs with toggles/blacklist, no hard counters by default." That's honest and still a selling point.

## The feature budget (enforce this or creep kills you)

Give yourself **100 points. v1.0 ships at 100. Anything new means cutting something old.**

- Director + nightly loop: **20**
- Probes (1 type): **8**
- Raids (2 types, vanilla framework): **20**
- Merged ledger (adaptation-lite + faction memory): **15**
- Per-player pressure (as modifiers): **10**
- Friendly AI lite + critters: **12**
- Feel layer / chat writing: **5** (cheap points, huge identity payoff — protect these)
- Config, presets, toggles, blacklist API: **10**

Nemesis-lite full version would be ~25 points alone — which is exactly why it's deferred. Friendly AI full version would be another 20+. Eras as a separate system, another 10. You can see how the original sheet lands at ~150 points for a 100-point ship date.

Three budget rules that matter more than the numbers:
1. **One in, one out after v0.5.** No new pillar systems. New *content* (a raid variant, a bark line) is fine; new *memory* is not.
2. **Every system ships with an off switch and a Calm preset.** "Don't brick my playstyle" isn't a balance promise, it's an architecture requirement.
3. **No system gets its own save data model without justification.** One ledger, one nightly tick, one sync path. Every extra state store is a save-corruption bug waiting for a patch.

## Where feature creep will actually kill this project

Not in the director — you'll get that working and it'll be fun. It'll die in these three spots:

1. **"Nemesis-lite" expanding.** Lite keeps becoming "just a little dialogue memory, just a little grudge," until you're maintaining a character system. The word "lite" is doing no work here.
2. **Friendly AI in real towns.** Players build flat sky-box towns, pits, and AFK farms. Any friendly AI smarter than "flee the probe" will pathfind into lava in the default world and generate 90% of your bug reports forever.
3. **Adaptation trying to be fair to every build.** The moment it counters a specific class/weapon, you own every "the mod hates summoners" thread, and you can't test the 100-mod cases that caused it anyway. Keep adaptation as gentle faction-flavor pressure, never a hard counter.

## Bottom line

As specced, Moonlit Hysteria is an ambitious, genuinely interesting sim mod — about 60% scope over what a solo dev can maintain alongside tModLoader updates. The core loop (director → probe → warning in a human voice → raid → ledger remembers a bit) is strong and shippable. Everything that makes it *feel* alive is affordable. Everything that makes it *remember players as characters* is not, yet.

Ship v0.1 lean and funny, make the ledger do double duty, and treat nemesis-lite like a post-1.0 expansion you earn. If you try to build all six systems at full strength, you won't get a worse mod — you'll get no mod, plus a year of multiplayer desync bugs.
