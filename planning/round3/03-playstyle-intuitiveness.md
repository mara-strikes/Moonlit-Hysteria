# Moonlit Hysteria — Seat 3 Audit: Does It Feel Natural, Or Does It Fight The Build?

**My verdict up front:** Hysteria only works if adaptation counters *positioning and habits*, never the core damage type itself. The second the Director says "oh you're melee, I punish contact" or "oh you're mage, I drain mana lol" it's a masochism mod and it bricks vanilla playstyles.

Fair = forces you to move, reposition, pick targets, manage spacing.
Unfair = nerfs the button your class presses to do damage.

That rule decides everything below.

## 1. Universal Rules I Would Lock In

| System | Intuitive Default | Why |
|---|---|---|
| **Adaptation memory** | Learns for 1 fight, shows its work, decays fast | If a counter appears 10 mins later players won't connect cause/effect. It must read like: `yo they started bringing a buncha fast flyers bc you've been sniping from that hill lol` |
| **Damage-type counters** | Max 1 active counter per player, capped weak | 2+ stacked counters = bricked build. 1 = puzzle. |
| **Per-player pressure** | Based on damage dealt in last 90s, decays to 0 in ~3 mins idle/building | Presence != aggression. A builder standing near a fighter shouldn't inherit heat. |
| **Probes** | 1-3 scouts, non-lethal, telegraphed, flee at 30% HP | Probe should feel like "something scoped us out" not a random gank while building. |
| **Raids** | Spawn at arena edges / town edge, approach in waves, pause between waves | Never teleports on top of player. Never during boss fights unless user enabled it. |
| **Nemesis-lite** | Named vanilla elite remembers *the killer*, returns next night, max 3 nemesis stacks | Same-minute respawn revenge feels cheap. Permanent stacking feels like a curse. |
| **Friendly AI** | 1 Helper joins based on weakest role in group, not strongest | Melee tank helper, ranged distraction, etc. See mixed group below. |
| **Eras** | Era shifts at dawn/dusk, never mid-raid/mid-boss | Natural rhythm players can learn. |

**Fair adaptation framework per damage type:**

| Class | FAIR counter (ship it) | UNFAIR / BRICK (ban it) |
|---|---|---|
| **Melee** | Waves from front in a line you can sweep, flying closers that hover *just* outside true-melee range, more knockback-resistant brutes in front | Contact-damage aura, thorns/reflect >10%, teleport chargers, infinite KB resist on basic mobs, anti-melee shields that only melee triggers |
| **Ranged** | Diagonal flyers, ground rushers from behind cover, spread spawns forcing you off your hill/box | +Projectile speed on all enemy shots, homing buffs, silence/disarm, spawning snipers *on* your position |
| **Mage** | Split waves so 1 piercing shot doesn't clear all, fast small mobs to dodge, cover blocks | Mana drain debuff, Silence, magic-resist aura, mana-cost multiplier |
| **Summoner** | Waves that path to the *player* (not minions), probes that kite minion range edge | Minion one-shot AoE, whip-range nerf, "minion cap -2" adaptation, enemies that permanently aggro minions |
| **Tank / Defense** | Multi-direction waves, splitting into 2 groups, small tick debuffs, objective pressure (protect town) | Armor penetration >15%, true damage stacking, Defense-ignoring "adapted" attacks |
| **Glass Cannon** | Pressure to stay mobile, probes that punish standing still | Focus-fire lock-on, seeker speed buffs, burst spawns behind back with no telegraph |
| **Luck / Crit** | Nothing. Literally nothing targeted. | Anti-crit aura, luck-weighting rerolls, crit suppression. Ranged/luck already eats variance, don't punish the crits that *are* the build. |

If it's in the right column, cut it. That's not difficulty, that's a build tax.

## 2. Per-Playstyle Audit

### Casual Builder
**Feels natural? No — this is your biggest intuitiveness risk.**
Builder is placing blocks, Director spawns a probe mid-roof, raid starts underground, friendly NPC gets lost pathfinding. Feels like harassment, not a system.

**Friction:** Probes/raids interrupt building, raids target town structures (vanilla enemies already barely do, don't teach them to), pressure builds just for being AFK near mobs they aren't fighting.

**Settings I want:**
- `Build Mode / Chill Hours`: toggle, or auto-detect: no weapon swing / damage in 60s = pressure decays hard, probes won't spawn, raids defer to next dawn with a chat warning: `uh i'm gonna hold off on that raid til you're done building btw, seemed like bad timing lol`
- Raids never spawn inside player houses / during placement-heavy sessions.
- Friendly AI helper for builders = actually useful: carries blocks, lights torches, clears 1 mob, doesn't wander into lava.

**Default:** Builder detection ON. This group will quit first if you ignore them, and they're 40% of vanilla+.

### Speedrunner
**Feels natural? Only if skippable.**
Speedrunner route is boss -> arena -> next boss. Director throwing a forced raid, or a nemesis elite blocking a bridge, is dead time. They will hate any RNG they can't route around.

**Friction:** Era transitions mid-run, probes that need killing for progression, adaptation that learns "player uses yoyos" and hard-counters the route weapon.

**Settings:**
- `Speedrun Preset`: No forced raids before Hardmode boss kill, probes damage-only (kill optional, despawn after 20s), adaptation learning paused, nemesis can be outrun / despawns at distance. Everything is opt-in flavor, 0% gate.
- Heat decays while moving fast / in unloaded chunks.

**Default preset stays on for everyone else.** Speedrunners don't need Hysteria to be *off* by default, they need 1 click obvious in config: `Presets: Balanced | Speedrun | Cozy | Challenge`

### Mixed-Skill Group (Multiplayer)
**Feels natural? This is where per-player pressure either shines or ruins friendships.**

Bad version: Vet friend carries, Director scales raid to vet, newbie gets stomped by scaled raid and rage-quits.
Worse bad version: Director targets weakest player because they're easiest to kill. Bullied newbie.

**Friction:** Shared faction memory. If vet mains ranged all week, town learns anti-ranged, now newbie melee is fighting anti-ranged raids that make no sense to her.

**Required:**
- Faction memory is **per-player + decayed**, not global town memory. Global memory = 1 week max, very weak.
- Raid composition scales to *average* heat, but targeting focusesfalli the high-heat player. Newbie gets probes and helper support, not the main wave.
- Friendly AI fills the missing role: if group has 2 ranged + 1 mage and 0 melee/tank, helper becomes a melee blocker who charges fronts — and says so: `i'll take the front door, you guys keep shooting lol`

**Default:** `Pressure Targeting: Highest Heat Player` not `Weakest Player`. Ship that as hard default, don't even expose weakest as option near top.

### Defense / Tank Build
**Feels natural? Yes, until adaptation decides armor is the problem.**

Tank's whole identity: "I can stand here and take hits so team can DPS." If Director adapts with armor pen / true damage, tank is just a worse DPS with no upside -> bricked. Player will feel cheated because their 80 defense suddenly doesn't matter.

**Fair pressure on tank:** Split the wave. Force tank to choose: hold front door OR protect mage behind. Add a couple of low-damage runners that ignore tank and go for town / crystal objective. Tank can still tank, but positioning matters.

**Unfair:** Pierce stacking, "adapted claws" that ignore 30% defense, thorns-cleaving debuffs.

**Setting:** `Tank Fairness: No Armor Pen Above 15%` — hard cap, not a slider players need to discover after being bricked.

### Glass Cannon / Attack Build
**Feels natural? Perfectly — until focus fire.**

Glass cannon accepts death if caught. Hysteria should pressure movement, not delete them from offscreen with a probe seeker.

**Friction:** Adaptation learning "player kills things fast from range" -> spawns 6 fast seekers behind them. That's not a counter, that's a spawn-kill.

**Fair:** Probes telegraph from one side, raid waves come in *sightlines* with 1.5-2s warning, so dodging feels earned.
**Unfair:** Back spawns, seeker speed >, homing turning sharper. If a glass cannon dies, the death recap should be readable: "yeah I stood still lol" not "?? where did that come from"

### Melee (True Melee emphasis)
**Feels natural? Most fragile class in raids. Needs special fairness rules.**

This deserves its own section because vanilla Terraria raids are already ranged-favored. Hysteria can easily make melee unplayable.

**The raid fairness problem:**
A raid is a wave arriving from 40 tiles away. Ranged/mage kills half the wave before it arrives. Summoner minions meet it mid-field. Melee has to run *to* them, through enemy projectiles, take contact from every mob, and their DPS window is smallest while exposure is highest.

If adaptation then adds "melee took too much damage dealing, spawn tankier front line" melee loop collapses.

**How to make melee raids fair:**
1.  **Spawn funneling:** Raid waves approach along ground mostly, in readable clusters. No 360 degree spawn ring for melee-majority groups. Ranged groups *can* get spread spawns — that's the fair adaptation: ranged gets spread, melee gets lanes.
2.  **Dash / engage window:** Friendly melee helper or raid design gives melee a first-hit window. E.g., first wave is slow ground troops, melee can charge in before projectiles start. Don't start raid with flyers + snipers + chargers all at once vs melee.
3.  **Knockback is a melee stat:** Never stack KB resist on >30% of raid mobs vs melee player. KB resist = true melee can't keep combo / rhythm. It's a stealth nerf.
4.  **Contact damage is not a counter:** Melee *must* touch target to deal damage. Any adapt that punishes contact (aura, reflect, exploding on death near player) is auto-unfair. Exploding mobs are fine vs ranged distance, lethal vs melee face.
5.  **Detection nuance:** Game must distinguish true melee (sword swing contact) vs melee-damage projectiles (yoyo, Terra Blade beams, boomerangs). Don't counter a Terra Blade like it's a Starfury true melee. Check actual hit distance in last 90s. If avg hit distance >12 tiles, you're not true melee — treat as ranged for spawn fairness.

**Text cue when it works:** `okay they're coming from the front road this time, melee folks you're good lol ranged maybe move up a bit`

**Unfair melee raid example to ban in testing:** Night raid spawns 4 flying crossbows high above, 3 chargers teleport-flank underground, front line has 80% KB resist and thorns. Melee dies before swinging once. Ranged clears it in 20s. Players will correctly call that biased.

### Ranged
**Feels natural? Yes, and easiest to make smug.**
Ranged wants a hill, a box, a sightline, and kiting. Director should challenge the *spot*, not the gun.

**Fair:** Flyers from high diagonal, mobs that use terrain/cover, two-prong waves (front + fast low runner under sightline). Forces reposition every 30s.
**Unfair:** Enemy projectile speed scaling (ranged relies on dodge timing they memorized) and homing buffs. Also unavoidable cover-destroying probes that delete their arena before fight.

**Adaptation message that lands:** `they're bringing flyers now bc you kept sniping from that one hill lol` — player instantly gets it, moves hill. Perfect intuitiveness.

### Summoner
**Feels natural? Half. Minions break a lot of Director assumptions.**

Director sees "high DPS, player not taking damage" and thinks player is OP. Actually whip is in range, minions are doing positioning work. If probes target minions or adaptation caps minions, summoner feels robbed of their pets for no in-world reason.

**Friction:** Summoner damage is delayed / positional. Fast raids that burst the summoner before minions turn around feels unfair vs mage who instantly casts. Conversely, raids that get stuck on minions and never reach player feel like cheese.

**Required:**
- Probes/raids path to player body, minions are incidental blockers (like tank helper).
- No minion-kill adaptation. At most: a few shielded mobs that minions tickle, forcing whip use — that's a fair nudge to be active.
- Friendly AI for summoner-heavy group = healer/decoy so summoner can position *behind* helper, not forced frontline.

**Unfair to ban:** "Adapted to whips: whip range -30% this raid" — that's directly nerfing the class weapon mechanic.

### Mage
**Feels natural? Yes if you respect mana as a resource, not a weakness to exploit.**

Mage loop: mana regen, dodge, burst. Director forcing constant movement *is* fair — mage already expects to dodge. But crowd splits punish piercing-only setups, that's good puzzle design.

**Unfair to ban entirely:** Silence, mana drain, mana cost up, magic immunity auras. Those don't counter positioning, they turn off the class. A mage with 0 mana isn't "challenged", they're a melee with 20 damage.

**Fair adaptation:** Faster small mobs you can't just piercing-beam in a straight line, occasional blockers that eat the first projectile. Mage adapts by switching spell — that's fun and intuitive.

### Luck Builds (Coin Gun, Crit Stack, Lucky Horshoe nonsense, Star Cloak builds)
**Feels natural? Leave them alone.**
Luck players are doing a bit. They are high variance, often low consistent DPS until coins stack. Any adaptation that reads "tons of crits lol time to reduce crit" will feel like the mod hates fun.

**Rule:** Luck/crit never feeds adaptation memory. Count damage types, positioning, and target selection — not crit rate, not gold spent, not RNG spikes. If a Coin Gun melts a raid for 2 nights, that's the joke working as intended. Let it.

No anti-luck aura. No hidden bad-luck reroll. If players ask in chat `wait why are my crits doing nothing` we already failed intuitiveness.

## 3. Challenge Runs

### No-Hit / Hitless
**Requirement: 100% telegraphing, no new unavoidable damage.**
No-hit players memorize patterns. Hysteria adding random probe back-spawns or nemesis teleport chargers breaks the run through RNG, not skill.

**Setting:** `Challenge Friendly: On` auto-detects? Better manual preset: raids only at set times (dusk, announced), probes are visible and despawn if ignored, no exploding-on-death mobs near player, no homing beyond vanilla. Adaptation still shows up — hitless players *want* a readable puzzle — but spawn timing becomes deterministic.

If we can't guarantee telegraphs, hitless preset should just disable raids and keep probes cosmetic.

### Hardcore
**Nemesis-lite is dangerous here.** A named elite that "returns to finish you" after you die once — in hardcore you're dead, so it becomes permadeath flavor. Worse: if nemesis kills you in hardcore, player blames system for stacking a boss-level elite that only remembers *them*.

**Rule:** In Hardcore worlds, nemesis-lite does NOT stack beyond 1, never spawns while player is undergeared for era, and gives a full dawn warning: `uh that harpy that you killed yesterday is back?? same one lol watch out` — readable, avoidable by leaving area. Death by nemesis should feel like death by a boss you chose to fight, not a sniper.

Default: hardcore detected = nemesis aggression halved.

### Drunk World
**Drunk already randomizes everything.** Hysteria layering adaptation memory on top of drunk's chaos = unreadable cause/effect. Players won't know if flyers came because drunk or because Director learned ranged.

**Default:** Drunk world detection -> adaptation messages become vaguer (they're for flavor), learning rate halved, and raid composition leans random to lean into drunk. Don't fight the seed's bit.

### getfixedboi
**This is an anti-masochism test. getfixedboi is already masochism by design.**
Stacking Hysteria adaptation on top of getfixedboi will brick *everyone*. Double difficulty is not content, it's a quit button.

**Hard rule:** getfixedboi detected = Hysteria defaults to `Cozy / Flavor Only` intensity. Probes yes, friendly AI yes (they need help lol), adaptation counters capped at flavor-only (message changes, spawns barely change), raids are vanilla-scaled not +50%. Let getfixedboi be the difficulty; we are the seasoning, not a second serving.

If user manually cranks intensity on getfixedboi, show a config warning in plain language: `hey this is gonna be rough on getfixedboi, you sure? lol` — one time, not a lecture.

### Class-Locked Runs (Melee-Only, Mage-Only etc.)
**Detection problem:** If player declares melee-only and Director adapts *against* melee, we've effectively boss-countered their entire run lock.

**Solution:** Class-lock (self-declared in config, or detected 95% damage one type) flips adaptation target: Director counters *habits within that class* (same weapon type, same spot, same spell) not the class itself. Melee-locked gets varied melee puzzles: anti-yoyo flyers one night, ground lanes next, never thorns/reflect night. Mage-locked gets spell-variety puzzles, never silence night.

**Setting:** `Respect Class Lock: ON` by default. This also protects normal players who just love one class.

## 4. Presets Ship List (defaults matter more than sliders)

Don't ship 47 sliders. Ship 5 named presets, defaults on Balanced.

1.  **Balanced (Default)** — Adaptation gentle cap 1, per-player pressure on, probes/raids as designed above, class-lock respectful, builder deferral on.
2.  **Cozy Builder** — Raids deferred/opt-in, probes rare & harmless, friendly helpers maximally useful, adaptation = messages + tiny spawn tweaks only.
3.  **Speedrun** — No gates, no forced raids pre-boss, adaptation paused, probes optional.
4.  **Challenge (Hitless/Hardcore)** — Deterministic raid timing, full telegraphs, nemesis capped, no back-spawns.
5.  **Chaos / Drunk** — Randomized composition amplified, adaptation fast but still capped at 1 hard counter. Fun, not bricked.

Auto-adjust down on getfixedboi regardless of preset, with a chat note.

## 5. Intuitiveness Checks Before Ship

For every adaptation, ask in this order:

1.  Can player explain *why* this spawned in one sentence after seeing it once? If not, add the conversational message or cut it.
2.  Does winning require doing your class's core verb *more* or *positioning* better? Good. Does winning require *not* doing your core verb? Brick. Cut it.
3.  Would the weakest player in a mixed group blame the strongest player for this spawn? If yes, targeting/memory is wrong.
4.  Melee test: Can a true-melee player with standard gear clear the raid without switching to a gun? If no, raid composition is ranged-biased. Redesign funnel.
5.  Builder test: Can you build for 10 minutes and get zero hostile spawns beyond vanilla night? If no, deferral/decay is broken.

**Red line summary:** No armor-pen stacking, no silence/mana drain, no minion caps, no anti-crit, no contact punishments, no teleport-on-player spawns, no same-minute nemesis respawn, no global faction memory punishing a whole town for one vet's ranged habit.

Do that, and Hysteria feels like the world is *paying attention* — which is the fantasy. Break any of those, and it feels like the mod is rigging the fight against your build — which players will correctly uninstall for.
