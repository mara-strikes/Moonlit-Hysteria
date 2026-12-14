# Moonlit Hysteria - Seat 5: Feel Expansion Round 2

Opinion up front: the cheapest wins here are not new systems. They're using stuff Terraria already has — vanilla sounds, dust, lighting, NPC chat, moon phase, rain, depth — and making the director *audible*.

If a player can't tell we're steering the night without checking a UI panel, we failed. Sound + gossip + light does that. No new UI needed.

All in-game text below follows the voice rule: lowercase, contractions, like an actual person in chat. No fortune-cookie lines.

## Hard Rules For This Round

1. **Steer, don't spawn.** No new enemies, no new bosses, no forced weather/lighting changes.
2. **Anti-masochism clause:** nothing here can darken your screen, slow you, deafen you, jumpscare you, or punish you for playing optimally. Feel only.
3. **100+ mod safe:** everything keys off vanilla IDs, biome checks, `Main.moonPhase`, `Main.raining`, player depth, HP %. If a modded enemy has no `ModNPC` chat/idle hook, we just skip it. No errors, no weird AI overrides.
4. **Cheap first.** Dust, `SoundEngine.PlaySound` with vanilla `SoundStyle`s, `Lighting.AddLight`, and chat text swaps. That's it.

---

## Ranked List

Fun = how much players will actually notice/talk about it. Cost = S (weekend), M (a sprint), L (don't do it).

### S-Tier: Do These First

#### 1. Town gossip that reflects the director
**Fun: 5/5 | Cost: S | Masochism risk: 0**

This is the #1 place to sell probes/raids/eras without a quest log. Hook vanilla town NPC chat. We already track faction memory, era, last raid — just surface it when they idle-chat.

Swap/add lines based on state, not random weather lines:

- After a probe fled: `"uhhh one of those things was just staring at the guide earlier?? it bolted when i walked over lol"`
- Before a likely raid night (high per-player pressure): `"heads up, goblins have been weirdly quiet today. like, too quiet y'know?"`
- After you defended a town: `"okay that was actually kinda sick, we held them off!! don't let it go to your head tho"`
- Nemesis-lite fled: `"that one dude with the scar? yeah he remembers you. probably. i wouldn't sleep great if i were you"`
- Underground player seen by town: `"you smell like wet stone and bad decisions, go take a shower or smth"`

Implementation: intercept `Main.npcChatText` stage or add to the random chat pool per NPC type when conditions match. One line replaces one vanilla line, never walls of text. Rotate so no NPC repeats twice in a row.

This makes the whole director readable through NPCs talking like people. That's the mod.

#### 2. Enemy idle behaviours
**Fun: 5/5 | Cost: S-M | Masochism risk: low if capped**

Vanilla enemies just run at you forever. If they're far away / have no target / are blocked, make them *be* creatures for 2-4 seconds. No change to their attack AI once aggro'd.

Steering existing sprites only:

- **Skeletons:** pause and rattle. Play `SkeletonHurt`/`SkeletonDeath` sounds at low volume, spawn 2-3 bone dust. Head tilt via `spriteDirection` flip every ~40 ticks.
- **Goblins:** stop, face each other if two are nearby, play goblin hurt/laugh sounds pitched random. One hops. `"arguing about who gets your stuff lol"` — shown as gossip later, not a floating label.
- **Zombies:** slow shamble loop, arms up dust. If we can't edit arm pose without new sprites, just long pauses between steps + groan sound.
- **Slimes:** squash-and-wait. Scale `scale` 0.9 -> 1.1 over 20 ticks, idle bounce dust.

Gate it hard: only if `player.Distance(npc) > 600` (offscreen-ish but loaded) OR npc has been alive 20s+ without damaging player. Once player gets close, vanilla AI resumes instantly. No cheap shots during idle.

#### 3. Wounded enemies fumble / beg (lightweight)
**Fun: 5/5 | Cost: M | Masochism risk: medium — needs caps**

Only for *named/probe/nemesis-lite* enemies and vanilla enemies under 15% HP. Chance-based, once per enemy, never for bosses (unless scripted probe).

When triggered:
- Drop their weapon visually: spawn the vanilla drop dust burst + a fake "clatter" sound (reuse `ItemPickup` / coin sounds).
- Fumble: 1.2s of `npc.velocity *= 0.3`, no damage change, no stun-lock exploit — does NOT trigger i-frames or AI reset.
- One conversational overhead line max, once ever per archetype per night, so it doesn't spam:
  - Goblin: `"wait wait wait i- i don't even get paid enough for this man"`
  - Skeleton: `"okay okay... that one hurt?? i'm literally already dead what the hell"` [then rattles apart]
  - Zombie: `"nooo don't- ugh. fine. fine!!"` [drops to knees via velocity 0 for a tick]
  
Use `CombatText.NewText` with a custom color, or dust hearts/skull puffs if text feels cheesy. My vote: text only for probes/nemesis. Vanilla trash mobs just fumble silently. That keeps it special.

**Cut condition:** if it turns into free kills every fight, cap to 1 beg per enemy lifetime and +0% loot. It's flavour, not a farm.

#### 4. Underground echoes
**Fun: 4/5 | Cost: S | Masochism risk: 0**

Depth-based ambient layer, uses vanilla cave/drip sounds at low volume, panned randomly. Pure atmosphere.

- Depth > 400: every 8-20s, 30% chance to play a distant drip (`Main.sound` cave drops) or faint enemy hurt from offscreen, volume 0.2-0.4.
- Depth > 800 / Cavern layer: add a very soft echo of *your* last enemy kill after 1.5s, pitched down. Sounds like the cave is remembering.
- Near a pylon-connected town underground (house tiles detected): echoes get quieter, torch crackle dust brighter. "Network feels safer" without a buff icon.

No reverb DSP, no custom audio files needed in v1. If it's annoying, it's 3 lines to rate-limit to once per minute per player.

#### 5. Sound cues for director events
**Fun: 4/5 | Cost: S | Masochism risk: low**

Don't add a music pack. UGC music breaks in 3 mods. Instead, layer short vanilla cues:

- **Probe spawned nearby (offscreen):** one distant crow / owl vanilla sound, volume based on distance. Player hears *something* before seeing it.
- **Raid incoming:** vanilla `GoblinArmy` horn-equivalent — reuse `SoundID.Item` roar at low pitch, once, not a jumpscare. Pair with town gossip.
- **Era shift / moon phase change midnight:** soft chime (reuse `CrystalBell` / fairy sound). Subtle.
- **Nemesis fled:** skeleton/goblin death sound but *quieter and reversed-feeling* (just lower pitch). Player learns "he got away" by ear.

Rule: max 1 director audio cue per 30s per player. If audio mods replace sounds, it gracefully does nothing. No custom .wav files in v1.

### A-Tier: Strong, Slightly More Work

#### 6. Lighting moods (not debuffs)
**Fun: 4/5 | Cost: S | Masochism risk: HIGH if done wrong — cut the wrong version**

Do this:
- Torch flicker amplitude +20% on high-pressure nights. Same light radius, just livelier.
- Moon phase tint: full moon = very faint blue `Lighting.AddLight` at player position (+0.08). New moon = nothing (don't make it darker than vanilla, ever).
- Pylon towns at night: pylons sparkle with fairy dust every few seconds. Network feels alive.

Cut this:
- ~~Screen darkness during raids~~
- ~~Fog/dim vignette that hides enemies~~
- ~~Red moon = harder enemies~~

We tint, we never obscure. If a player is playing with lights mod that overrides this, fine.

#### 7. Weather fronts as forecast, not control
**Fun: 4/5 | Cost: S | Masochism risk: 0 if read-only**

We don't *cause* rain/sandstorm/blizzard. We *comment* on vanilla weather 10 minutes before via gossip + minimap icon.

- Check `Main.raining`, `Main.numClouds`, sandstorm/blizzard player flags.
- NPC line: `"sky looks kinda weird... might rain later?? idk i'm not a weather guy"`
- Minimap: tiny cloud/sun icon next to clock already handled by vanilla — just add a gossip ping icon on the town NPC dot.

No weather damage changes, no forced biome spawns. This is a feel layer for players who love the cozy prep part.

#### 8. Seasons-ish moods (not real seasons)
**Fun: 3/5 | Cost: S | Masochism risk: 0**

Terraria has no seasons. Fake it with moon phase cycles + biome dominance per player:

Compute a "mood" every in-game day from: moon phase, % time spent underground vs surface, current biome, weather. Label it internally, surface it only in gossip:

- `"kinda feels like autumn today?? like the trees are just tired lol"` (blood moon recent + surface heavy)
- `"it's giving... winter. cozy but deadly"` (blizzard/snow biome time)
- `"this feels like a fresh start kinda vibe"` (new moon + first day of era)

No stat changes, no spawn changes. It's a vibe label for town chat and a tiny minimap mood emoji eventually. Cheap, harmless, people will screenshot it.

If it feels too vague in testing, cut it. Don't build a calendar system for a one-liner.

#### 9. Loot moments
**Fun: 4/5 | Cost: S | Masochism risk: low**

Vanilla loot just pops to ground. Make *good* drops feel good without changing rates:

- Rare vanilla drops (based on existing `Main.itemRarity` / known IDs): sparkle dust trail for 3s, soft coin-chime at 30% volume, pickup radius unchanged.
- Probe/nemesis drops: brief warm light pulse (1 tile radius, 20 ticks) + gossip trigger next town visit: `"wait is that [item]?? where'd you get that huh"`

Never add bonus loot rolls from feel systems. Only celebrate what the game already gave.

#### 10. Pylon / town network feel
**Fun: 4/5 | Cost: M | Masochism risk: 0**

Pylons currently teleport and that's it. Add network flavour:

- When a player uses a pylon to/from a town with 3+ NPCs housed: fairy dust burst at both ends, town NPCs face the pylon for 2s.
- If that town was recently raided/defended: first NPC you talk to mentions it. Ties network -> memory.
- Underground pylon (e.g. Cavern pylon): echo cue from #4 gets *softer* within 15 tiles. Safety you can hear.

No heal aura, no buff. Teleporting already feels good; dust + a reaction makes it feel connected.

### B-Tier: Nice If Time Permits

#### 11. Map/minimap hints
**Fun: 3/5 | Cost: M | Masochism risk: low**

API is limited. Feasible version:
- Temporary coloured dot on minimap for active probe/nemesis direction for 10s after it flees. Not a wallhack — just "it went that way lol".
- Town under pressure: NPC dots pulse slightly (dust at their house via minimap overlay if modded map present, skip if not).

Cut the ambitious version: no custom map UI, no pings that stay forever. Vanilla minimap can't do much without fighting other mods.

#### 12. Death/respawn feel
**Fun: 3/5 | Cost: S | Masochism risk: medium**

Death already has vanilla screen. Add:
- On respawn: half-second soft torch-flare dust at spawn bed, no sound blast.
- Town line on next chat: `"omg you're back?? ok don't do that again jeez"` / if died to nemesis: `"yeah that guy was bragging about you btw. rude."`

No death penalty jokes that shame the player, no "you died lol get good." Keep it friend-warning-you energy. And NEVER do permadeath teasing on Hardcore. If `Main not hardcore`, fine; if hardcore, gossip is just concerned, not funny about death.

#### 13. Enemy barks (shared, not per-enemy spam)
**Fun: 3/5 | Cost: M | Masochism risk: medium**

Small pool of overhead lines for goblin/skeleton/pirate archetypes when they spawn in groups, shared cooldown 60s per player:

- `"yo cover me cover me- ow!!"`
- `"he's actually cracked?? run"`

Cap at 1 bark per creature type per fight. If it gets spammy in MP, cut it. MP is where flavour dies first.

---

## Cut List (Masochism / Cost Traps)

| Idea | Why Cut |
| :--- | :--- |
| Custom music tracks / dynamic soundtrack | Licensing, mod conflicts, huge cost. Vanilla sounds only. |
| Actual seasons with spawn tables | Bricks vanilla balance, needs calendar UI. Mood label only. |
| Screen-darkening raids / red moon vision penalty | Punishes optimal play, accessibility issue. |
| Forced weather fronts | Fights vanilla progression, fishing, other mods. Read-only. |
| Wounded enemy begging = spare them for loot/quest | Creates optimal "don't kill" exploit, bricks ranged/melee equally badly. Flavour only. |
| Idle enemies that drop loot if you sneak up | Stealth is not a Terraria playstyle; rewards waiting around. |
| Map pings that track enemies constantly | Wallhack feel, breaks underground exploration. 10s post-flee dot max. |
| Jumpscare audio (loud horn right in ear) | Anti-masochism rule. Distant, quiet, learned cues only. |

## Implementation Order

1. **Gossip system** — one hook, state-driven lines. Unlocks everything else narratively.
2. **Idle/fumble behaviours** — dust + sound + velocity tweaks, gated by distance.
3. **Audio cues + underground echoes** — vanilla `SoundStyle` reuse, strict rate limit.
4. **Lighting tints + pylon dust + loot sparkle** — `Lighting.AddLight` and `Dust.NewDust`, radius-capped.
5. **Weather/mood labels** — read-only checks feeding gossip.
6. **Minimap dot / respawn line** — only if 1-5 test clean in multiplayer.

Ship 1-4 and the mod *feels* alive. Ship 5-6 and players will quote NPC lines back in Discord. That's the win condition.
