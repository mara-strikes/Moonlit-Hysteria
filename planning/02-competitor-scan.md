# Seat 2: Competitor Analysis — Moonlit Hysteria

## Executive Verdict

**We have no direct competitor. We have six adjacent threats that each own one slice of our territory, and none of them do persistent, readable, cross-wave learning.**

Our moat is not "smarter enemies" — everyone claims that. Our moat is:

> **Persistent memory + readable adaptation + composition/entry-point changes over a whole playthrough, that works on vanilla *and* doesn't break under 100 other mods.**

Terraria Overhaul does moment-to-moment combat feel better. Fargo's Souls / Calamity Infernum do boss fights better. Fargo's Enemy Modifiers do per-enemy variety better. Corruption Overhaul was closest to our *idea* and is (per scan) paused — likely because biome-spread-toward-your-house is griefing/perf poison. Learn from why it died.

**Opinionated call: Do not try to out-Fargo Fargo or out-Overhaul Overhaul.** If we compete on boss patterns, bullet speed, player dodge rolls, or stat multipliers, we lose and we break compatibility. Compete on the campaign layer nobody else owns: probes, retreats, regroups, learned counters, towns being scouted.

---

## 1. Landscape Map

| Neighbour | Overlap with Hysteria | What they do *better* than us (today) | Threat Level | Coexist or Collide? |
|---|---|---|---|---|
| **Terraria Overhaul** (Mirsario) [well-known] | Enhanced enemy combat AI, leaping fighters, smarter melee/ranged behaviour | Moment-to-moment feel. Movement, stamina, lock-on-adjacent combat, weapon handling. Years of polish. Enemies *feel* smart in every single encounter. | **High on feel, Low on strategy** | **Coexist if we stay disciplined.** It's a player/combat-layer mod. We are a campaign/wave-memory layer. Collide only if we touch player physics, enemy velocity/friction, or melee AI micro-decisions. |
| **Corruption Overhaul** | Biome AI that tracks player/home/town, enemies group & focus low-HP targets, world reacts to you | The *concept* closest to us: world-as-actor, town-aware pressure, focus-fire. It proved players want a reactive world. | **Conceptual High, Commercial Low** (dev paused per scan) | **Mostly coexist, but do NOT copy its worst feature.** Spreading corruption *toward* the player's base is storage/build griefing and a perf risk. If it ever resumes, its audience is ours — but also a warning label. |
| **Fargo's Souls — Eternity/Masochist** | Boss AI reworks, enemy behaviour overhaul, difficulty as its own mode | Boss spectacle. Every boss re-scripted, enrage patterns, forced master punishments. Massive content, massive brand. | **High if we touch bosses; Low if we don't** | **Coexist only by abstention.** Never override Fargo-scripted bosses. Detect Eternity Mode and *back off* — they're already rewriting AI. Our layer shapes *how many/what mix* arrives, not how a boss dances. |
| **Calamity — Infernum Mode** | Boss AI reworks, danmaku patterns, difficulty-as-mode | Bullet-hell boss management, polished progression bosses people actually learn. Infernum is the gold standard for "hard but fair" pattern design. | **High if we touch bosses; Low if we don't** | Same as Fargo. Infernum bosses have bespoke state machines. Forcing retreat/flank/probe logic onto them = broken, unfair, rage-quit reviews. Blacklist by default. |
| **Fargo's Enemy Modifiers** (~70 modifiers) | Per-enemy traits layered on vanilla/custom enemies | Instant, legible variety: any given enemy can suddenly be explosive, vampiric, huge, etc. Zero learning curve to understand ("oh, *that* zombie is on fire"). | **Medium** | **Coexist, but don't stack unreadably.** If an enemy has 2 Fargo modifiers + our "learned to resist fire" + Hyper Mode speed = soup nobody can read. Cap total concurrent weirdness per enemy. |
| **Fargo's Hyper Mode** | AI speed/effectiveness multiplier, difficulty layer | Dead simple, dead effective marketing: "everything is faster." One slider, instant spike. | **Medium (stacking risk)** | **Coexist with a hard rule: multipliers don't multiply.** If Hyper Mode is on, our Calm/Stirring/Frenzy/Hysteria must affect *composition and pacing*, never add another speed/HP multiplier on top. Ours is a behaviour layer, theirs is a stat layer. |
| **Dynamic Difficulty** [UNVERIFIED — exact mechanics/source need checking] | Enemy scaling tied to player performance/kills | Rubber-band logic. Punishes over-farming, rewards... something. Simple to market. | **Medium** | **Coexist with deduplication.** If it scales HP/damage per kill and we *also* scale, modded players get double-scaled mush. We will explicitly not do kill-count HP padding. |
| **Many More Mobs** [well-known function; exact cap/API UNVERIFIED] | Raises NPC spawn cap | Throws bodies at the problem. Great for spectacle, terrible for perf at scale. | **Low as competitor, High as perf multiplier** | **Coexist, budget for it.** This mod is the reason our probe waves must be *capped by absolute enemy count*, not by "spawn X% more." Under 100-mod stacks + raised caps, uncapped waves = slideshow and tModLoader crash reports with our name on them. |

**Bottom line:** Every neighbour operates at one timescale — *per encounter* (Overhaul, Infernum, Fargo bosses), *per enemy* (Enemy Modifiers), *per kill* (Dynamic Difficulty), or *per tile/biome* (Corruption Overhaul). **Nobody operates at the playthrough timescale: what the world learned about you last night, and what it sends differently tonight.**

That's the niche. Defend it, don't dilute it.

---

## 2. Where Each Neighbour Beats Us — And Why We Should Let Them

### Terraria Overhaul beats us on: the single swing
Leaping fighters, better spacing, ground combat that feels like a brawler. We will never beat this without becoming a combat rework, and a combat rework is the fastest way to be incompatible with literally everything (every weapon mod, every class mod, Calamity's entire combat identity).

**Decision: We do not touch player movement, dodge, stamina, weapon feel, or vanilla enemy micro-AI (jump arcs, strafing code).** We give enemies *goals across encounters* (probe this town, avoid that chokepoint, retreat when leader dies). Overhaul gives them *reflexes within encounters*. Those stack beautifully — in theory. In practice, we must verify Overhaul doesn't already change spawn/event hooks in ways that double-trigger our raid director [UNVERIFIED — needs a compat test build].

### Fargo's Souls + Infernum beat us on: bosses, full stop
These are multi-year, dedicated-team boss productions. A "big vanilla+" mod that tries to re-script vanilla bosses will look amateur next to them, and re-scripting *their* bosses is both rude and technically fatal.

**Decision: Bosses are out of scope for behaviour rewriting.** We may, at most, influence *which* regular enemies accompany a boss-adjacent night or that a boss fight comes *after* a probe wave softens you up — and even that should be opt-out-able per-boss via a blacklist check. Our difficulty (Calm→Hysteria) scales behaviour of *hordes and towns warfare*, explicitly not boss HP/damage/AI scripts.

### Enemy Modifiers beat us on: instant per-enemy flavour
Seventy modifiers is a slot machine players love. Our "learned resistance" is slower, subtler, campaign-scale. That's fine — it's a different fantasy ("this *world* remembers" vs "this *zombie* is weird").

**Decision: Don't build our own modifier slot machine.** If a player runs both, our adaptations should be *invisible at the modifier level* (composition, timing, entry side, retreat thresholds) so the two systems don't fight over the same visual language.

### Corruption Overhaul beats us on: being first to the idea
It showed town-aware, player-tracking biome pressure is compelling. Its (reported) pause is our gift: the audience is unserved, and the failure mode is documented by existence.

**Decision: Steal the ambition, refuse the mechanism.** No biome spread aimed at the base. No tile corruption as difficulty. No punishing a player's build/storage/wiring. Our pressure is *waves that learn your defences*, arriving at entries you under-guarded — counterable by building differently, never punishable by losing your world to purple grass.

---

## 3. The Open Niche (Our Moat, Stated Plainly)

1. **Persistent, per-playthrough memory.** Not per-kill scaling, not per-session intensity. "They watched you kill their scouts with fire arrows for three nights. Tonight they bring more flyers, probe from the east roof, and the first wave retreats on purpose to pull your summons out of position." No neighbour does this.
2. **Probing before raiding.** Scouting waves, retreat-and-report, regrouping. This is the signature mechanic nobody else has. It creates readable counterplay: kill the scout fast, mislead them, build a fake weak side.
3. **Friendly AI that also learns.** Town NPCs repositioning, healers prioritising, summons/pets focusing marked targets, pets fetching/retreating smarter by era. Every neighbour makes *enemies* harder; several make *players* stronger; **none make your town feel like it got smarter alongside you.** In ultra-modded stacks with dozens of NPC mods, this is both our biggest delight and our biggest compat surface (see §5).
4. **Difficulty decoupled from game mode.** Calm/Stirring/Frenzy/Hysteria as a *behaviour* dial (probe frequency, retreat intelligence, flank coordination, night-raid pacing) — not "Classic but +40% HP." Nobody else sells difficulty as *enemy cleverness* rather than enemy stats. This is also our best ultra-modded story: behaviour scales gracefully where HP padding explodes (a Calamity enemy already has calamity-scale stats).

**What we are NOT:** a boss mod, a combat rework, a stat scaler, a biome-spread mod, a modifier slot machine. Every one of those niches is taken by someone better-resourced.

---

## 4. Positioning & Description Angle

**Rule from brief: no naming other mods/games in the product.** So the storefront copy must sell the fantasy without name-dropping neighbours. Angle:

> **"The world learns."** — Two-word pitch. Headline mechanics, in order:
> 1. Enemies probe your town by day and raid by night — and *remember* what killed them.
> 2. Compositions, entry points, and retreats adapt to *your* playstyle, across the whole playthrough.
> 3. Your town learns too: NPCs, summons, and pets get smarter as you progress.
> 4. Four world-moods — Calm / Stirring / Frenzy / Hysteria — change how clever the world is, not how spongy enemies are.

**Deliberate copy choices:**
- Lead with *vanilla+ playable with zero other mods* and *safe in huge mod lists*. That dual promise is our actual differentiator and nobody adjacent leads with both sentences.
- Use "readable adaptation" language everywhere: "you'll see *why* tonight is different." This pre-emptively separates us from random-AI joke mods and invisible rubber-banding. Readability is the review-proofing.
- Never say "hardcore," "masochist," "true mode," or any synonym that invites comparison to Fargo/Infernum boss-hardness. Say **"cleverer," "watchful," "the town is being studied."**
- Era framing: pre-Hardmode town feels *watched*; Hardmode feels *contested*; late-game feels *besieged by an opponent who has a plan*. Progression-era behaviour shifts are a headline feature, not a footnote.

---

## 5. Compatibility / Coexistence Strategy

### The Three Big Neighbours

**Terraria Overhaul**
- Soft-detect presence. If present: disable any of *our* tweaks that touch enemy movement physics, jump behaviour, or player-adjacent combat feel. Our memory/director layer stays on.
- Risk to verify [UNVERIFIED]: whether Overhaul alters event/spawn hooks or NPC caps such that our probe-wave scheduler double-fires. needs one joint test: Overhaul + Hysteria, vanilla night, count spawns. **Cut criteria: if we can't verify, ship with a config toggle "Assume Overhaul-style combat mods: disable micro-AI assists" defaulting ON when detected.**
- Never ship our own dodge roll / stamina / lock-on. Ever. That's Overhaul's house.

**Fargo's Souls (+ Enemy Modifiers + Hyper Mode)**
- Detect Eternity Mode / Masochist state and Hyper Mode multiplier via ModCall/reflection [API UNVERIFIED — needs checking against current Fargo's code]. Behaviour contract:
  - Eternity on → our boss-adjacent tweaks fully off; horde behaviour *still* adapts but we cap concurrent modifiers per enemy (ours + theirs ≤ readable limit).
  - Hyper Mode on → we read its multiplier and *do not* add speed/HP scaling of our own. Our dial moves composition/pacing only. Document this in-game ("Hysteria is already running at Hyper speed — we got craftier instead").
- Enemy Modifiers: treat modified enemies as *already interesting*. Don't stack a learned-resistance visualisation on top of a Fargo modifier visualisation. Adaptation shows up in *which* enemies arrive, not in extra auras.

**Calamity (+ Infernum)**
- Detect Calamity presence and Infernum mode [UNVERIFIED API]. Contract:
  - All Calamity/Infernum bosses: hard blacklist for behaviour rewriting. No retreat, no flank scripting, no probe-marking on boss NPCs. They already have directors (Infernum *is* a director, just at boss scale).
  - Calamity regular enemies: our memory applies *generically* (composition/entry/retreat goals via shared blackboard), never by editing their AI state machines. If a rite of passage enemy's Feltech/whatever AI needs to charge in a straight line, a "retreat at 30% HP" order must not override its core pattern — retreat only via *not spawning more* and *target-reassignment at wave level*, not by rewriting its movement code.
  - Calamity has its own difficulty tiers (Revengeance/Death/Master). Our Calm→Hysteria must be *orthogonal*: it changes wave intelligence, never multiplies Calamity's stat multipliers. If Devourer of Gods is already Death-mode-bullet-hell, we are not adding "it learned you dodge left."

### General Ultra-Modded Rules (100+ Mods)

1. **Opt-in by tag, opt-out by default for the unknown.** Apply learning to vanilla enemy types + any GlobalNPC that hasn't opted out. Boss-flagged NPCs: never. Summon/minion flag nuance handled per-rule. Custom enemies from big content mods (Thorium, Spirit-class content [UNVERIFIED current state], Calamity) get *wave-level* adaptation (spawn mix, timing, side of approach) — their internal AI is theirs.
2. **Never hook spawn-rate/cap globals destructively.** Don't overwrite `EditSpawnRate`, cap values, or active-time logic that other mods (Many More Mobs, QoL stacks) also write. We *request* spawns through a budgeted queue with an absolute per-wave cap, and we yield to whatever the final cap is.
3. **No block/wiring/storage interaction, period.** Raids spawn outside town radius, despawn safely, never break blocks, never toggle wiring, never despawn chests' contents, never convert tiles. This is a hard product rule from the brief and also our best defence against "the Corruption Overhaul problem."
4. **Budget for worst-case stacks in perf terms, not best-case.** Assume raised NPC caps, assumed 100 mods' GlobalNPC hooks firing per spawn. Our director runs on a slow tick (wave-state, not per-NPC-per-frame), memory is compact per-enemy-type counters + per-town entry-episode stats, synced in multiplayer via net messages with the host authoritative. If a feature needs per-frame per-NPC reasoning for hundreds of NPCs, it's cuttable (see §7).
5. **Every adaptation must have a visible tell and a counter.** New flyer-heavy mix → visible scouts the night before. East-side probes → scout spawns east. Fire resistance learned → scouts are fire types / approach in rain of arrows. If the player can't articulate "oh, they're doing X because I did Y, so I'll do Z," the feature is either cut or redesigned until Z is obvious.
6. **Config escape hatches per layer:** director on/off, friendly-AI learning on/off, probe waves on/off, night raids on/off. In a 100-mod stack, the mod that can't be partially disabled gets disabled entirely.

---

## 6. Features Deliberately NOT to Copy

| Tempting Feature | Owner Neighbour | Why We Refuse |
|---|---|---|
| Boss re-scripts / danmaku patterns | Fargo Souls, Infernum | They win this. Touching bosses = broken compat + unfair reviews. |
| Player combat rework (dodge, stamina, lock-on, limb feel) | Terraria Overhaul | Fastest incompatibility generator in tModLoader. Also massive scope sink. |
| Random per-enemy modifier slot machine | Fargo's Enemy Modifiers | Unreadable when stacked; we sell *campaign* learning, not per-zombie gacha. |
| Simple global speed multiplier | Fargo's Hyper Mode | Trivial, and stacking multipliers across mods is how ultra-modded runs become math soup. |
| Kill-count HP/damage rubber-banding | Dynamic Difficulty [UNVERIFIED mechanics] | Punishes play, invisible to player, explodes under Calamity-scale stats. We do composition/timing instead. |
| Biome/corruption spread toward base | Corruption Overhaul | Griefing + perf + world-corruption complaints. Hard-refused by brief. |
| Blanket NPC cap raise | Many More Mobs | Perf suicide in modded stacks. We budget spawns instead. |
| Random/joke enemy AI shuffling | Random-AI joke mods [UNVERIFIED specific titles] | "Unreadable" is the exact opposite of our readable-adaptation promise. Chaos is not learning. |

---

## 7. Watchlist — Other Mods to Verify Before Shipping (All Flagged)

The following are from memory/neighbour-scan adjacency. **None of their current 1.4.4 state, API, or spawn-hook behaviour is verified here.** Assign one person to check Workshop presence, last update, source availability, and hook conflicts for each before we freeze compat rules:

- **Dynamic Difficulty** — verify exact scaling input (kills? wealth? deaths?) and whether it's stat-padding or behaviour. Determines if our "no stacking" rule needs active detection vs. passive abstention. [UNVERIFIED]
- **Many More Mobs** — verify cap mechanism (hard overwrite vs. additive) and multiplayer sync. Determines our wave-budget ceiling. [UNVERIFIED]
- **Any "enemy AI improvement / smart enemies" Workshop mods** — several small AI-tweak mods surface periodically under varying names; check `Enemy AI`, `Improved Enemies`, `Better Enemy AI`-style listings for anything that rewrites `GlobalNPC` targeting/retreat. Likely abandoned, but one live one is a compat risk. [UNVERIFIED — names uncertain]
- **Random-AI / randomizer mods** (enemy AI shufflers, seed randomizers that scramble enemy behaviour/drops) [UNVERIFIED titles] — check whether any persist behaviour *changes* per enemy type; if so, they're the closest "learning-shaped" thing besides Corruption Overhaul and must be positioned against carefully.
- **Invasion/event overhaul mods** — any mod that reschedules blood moons, goblin invasions, or pirate events [UNVERIFIED specific titles]. Our raid director reads/writes event state; collisions here are the likeliest silent-breakage source.
- **Boss Checklist** and similar progression trackers — not competitors, but an *integration point*: if our eras/probes can surface there, modded players get readability for free. Check API availability. [Well-known mod; API UNVERIFIED]
- **Large content mods with bespoke enemy AI** (Calamity covered; also check current Thorium / Spirit / analogous content mods' status) — confirm none ship their own wave-directors or town-defence systems we'd double-drive. [UNVERIFIED current states]
- **QoL spawn/passive mods** (e.g., spawn-rate tweaks, "no spawn near town" style protections) — these silently fight raid directors. Catalogue what they hook before finalising spawn rules. [UNVERIFIED specifics]

---

## 8. Risks & What to Cut First

1. **Friendly-AI learning is our differentiator and our biggest compat surface.** Town NPC mods, companion mods, summon-reskin mods — all write NPC/summon AI. *Cut order:* start with vanilla townies + vanilla summons/pets only; modded NPCs get learning only via generic, non-invasive rules (repositioning) until proven safe. If forced to choose, protect enemy-wave learning (the core promise) and ship friendly learning as a toggleable v1 feature, not a load-bearing one.
2. **Probe waves can feel like grind if the tell/counter loop isn't tight.** If playtesting shows players farming scouts instead of countering them, cut probe *frequency* before cutting probes — pacing is the feature (build-up/relax), volume is not.
3. **Multiplayer memory sync** is a schedule risk disguised as a feature. Host-authoritative compact counters only; if per-player learning (vs. per-world) is desired, that's a v2 decision, not v1. Per-world is also more legible ("the *town* is being studied").
4. **If Overhaul/Fargo/Calamity detection APIs prove brittle [UNVERVerified], fall back to config-first:** ship with sensible defaults (bosses excluded, no stat multipliers ever) that are safe *without* detection, and treat detection as enhancement, never as correctness requirement.
5. **Era scaling must be eras of *behaviour*, gated by progression bosses/events, not by kill counts** — kill-count gating is Dynamic Difficulty's territory and breaks in modded stacks where kill counts inflate absurdly.

---

## Seat 2 Bottom Line

Terraria Overhaul owns the *moment*, Fargo/Infernum own the *boss*, Enemy Modifiers own the *individual freak*, Corruption Overhaul owned the *reactive world* and vacated it. **Nobody owns the campaign.** We take the campaign — probes, memory, readable adaptation, a town that learns with you — and we win by refusing every fight above that we're invited to lose.
