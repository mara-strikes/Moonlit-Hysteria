# Moonlit Hysteria: Vintage Story vs. Valheim as Ambient-Life Models

**Verdict:** Steal from Vintage Story, *not* Valheim.

Valheim's ambient life is a cabin porch. Warm fire, greys tail hanging at the edge of light, good weather to dry your cloak. It tells you: *you are safe if you build right.*

Vintage Story's ambient life is an indifferent landlord. The world is older than you, rusting, and mostly does not care if you live. Wolves are not a spawn table. They are a territory you walked into. A temporal storm is not an event announcement. It is reality briefly losing cohesion, and you can hear it before you can see it.

Terraria already does cozy cabin. Houses, torches, NPCs, music boxes, sunflowers. Hysteria does not need another reason to build a nice base. It needs the world outside the door to feel *alive, territorial, and slightly wrong at night* — without inventing a single new enemy.

## What Vintage Story Does That Valheim Doesn't

| System | Valheim | Vintage Story |
| :--- | :--- | :--- |
| **Wildlife** | Decorative spawns, despawn when bored. Deer are loot piñatas. Boars are free bacon. | Animals have territories, flight distances, hunger, and memory of noise/light. A wolf den is a place, not a dice roll. |
| **Threats** | Raids are scripted waves with a horn. Named, timed, fair. | Wolves/bears are persistent predators. They hunt, they strafe, they do not politely despawn at dawn. Drifters during a storm are not "enemies," they are *symptoms*. |
| **Time / Weather** | Weather is mood + stamina drain. Clear, rainy, foggy. | Temporal storms are a *state change*. Stability drops. Space stutters. The rules change for 10 minutes, then snap back. |
| **Seasons** | Biome = season. Meadows is always spring. | Actual calendar. Winter kills crops, starves deer, drives wolves down from the hills *hungry*. Scarcity is seasonal, not constant. |
| **Sound** | Comfort music, pleasant wind, fire crackle. Sound reassures. | Sound *warns*. Creaks, distant distorted whispers, sudden silence before a storm. The soundscape is diegetic and tense. |
| **Scarcity** | Grind stone, chop wood, it's fine. Abundance with a bigger number. | Tools break, food rots, you need 5 foods for nutrition. Scarcity forces movement and variety. The pacing is *you must keep moving or decay*. |
| **Mood** | Warm, woodsmoke, Norse pastoral. | Rust. Literally. The world is post-collapse, overgrown ruins, temporal rot. Beauty is decayed, not pristine. |

Valheim wants you to settle. Vintage Story wants you to *not stay too comfortable anywhere*.

For Hysteria, that second philosophy is gold. Director/raids already cover the "event attacks your base" part. Probes and critters need the Vintage Story part: a world that feels inhabited when nothing is attacking you.

## The Core Vintage Story Lessons, Translated

### 1. Temporal Storms / Stability
**The idea:** Reality has cohesion. When it thins, weird things leak in and physics/sound get unreliable.

**Translates PERFECTLY to Terraria, with a rename.**
Terraria doesn't need Rust monsters. It already has a perfect vessel: night, Blood Moons, and existing "wrong" enemies — Lost Girl, Blood Zombies, Possessed Armors, Drifters in player mods.

Hysteria's version is not a damage wave. It's a *table swap*. For 3-5 minutes, surface night spawns are replaced by a mixed bag of existing "out-of-place" NPCs from other biomes/layers, sound goes slightly detuned, light flickers. Going underground or inside a lit, enclosed house (high Cohesion area) ends it early for you. No new enemy needed. Just steering the spawn pool and despawn rules.

### 2. Drifters
**The idea:** They aren't a faction. They're people who stayed in the storm too long.

**Translates as PROBES, not enemies.**
Your probe system should *not* be "a zombie walks at you." In Vintage Story, a drifter is an environmental hazard who ignores you weirdly until he's close.

Terraria translation: During a Hollow Hour (storm), existing vanilla humanoid enemies get probe behavior: they spawn far, pause, stare/teleport-stutter closer, emit no hit sound initially. They are killable but *unrewarding* — they are there to measure you. This is steering AI state machines, not adding Drifter NPCs.

### 3. Wildlife Behaviour and Fleeing
**The idea:** Prey animals don't just have HP. They have a flight radius, herd panic, and they listen.

**This is your highest fun-per-line-of-code steal.**
Terraria critters already flee stupidly. Vintage Story critters flee *socially*. A squirrel bolts, nearby birds burst, a deer herd stamps. Predators walking through a meadow clear it out *before* they reach it.

Hysteria can hook vanilla critters (Bird, Bunny, Squirrel, Fishron-level critters in mods, and Calamity/Thorium equivalents via generic Critter tagging): add a panic propagation radius. Player dash, explosion, or a Territorial Wolf entering range triggers a chain scatter. No new critter types. Just make existing ones nervous *together*.

This gives 100+ mod packs instant life because you are not hardcoding species. You are hooking a behavior category.

### 4. Seasons
**The idea:** Winter isn't a biome. It's a pressure that changes animal behavior everywhere.

**Translates PARTIALLY, as Biome Seasons.**
Terraria has no calendar and adding one will fight every other mod's progression. Don't.

Steal the *effect*, not the calendar: A seasonal director based on in-game days cycled + biome. Snow biome in "Winter" = wolves stay leashed to dens, critters scarce, predators bolder. Forest in "Spring Rain" = critter density +40%, harmless probes more curious. Underground in "Deep Winter" = Cohesion drops faster.

It's a mood multiplier on existing spawns, not crop death timers. Anti-masochism rules out Vintage Story's "your farm froze while you were mining."

### 5. Wolves / Bears as Real Threats
**The idea:** They are apex territorial animals, not damage sponges. They guard an area, they remember scent, they give up if you leave.

**This is the single best steering trick for Terraria.**
Don't make Dire Wolf or Werewolf stronger. Make *one* spawned wolf Territorial: it gets a home point, a leash radius, it does not despawn at dawn, it remembers the last tile where the player damaged a critter / placed meat / slept nearby, and it investigates. If you leave its territory for 60 seconds, it loses interest and wanders home.

That is a bear/wolf threat with zero new content. It's an existing NPC with persistence flags and a memory timer. Works for vanilla wolves, Thorium's, Calamity's, any ModNPC tagged predator — fall back to vanilla list if no tags present.

Valheim's wolves just spawn and run at you. Vintage Story's wolves make you route around a valley. That's the difference.

### 6. Rust World Mood / Sound Design
**The idea:** Decay you can hear. Wind through hollow metal, temporal distortion that sounds like a voice underwater.

**Translates as FEEL layer, cheap and huge.**
Terraria is too clean and musical. Hysteria should duck music during Hollow Hours, add vanilla sound reuse (rain on roof, thunder far away, underground cavern ambience) as proximity cues, and add rust-spore particles drifting *indoors* when Cohesion is low.

No custom audio assets needed for MVP. Reuse and filter vanilla SFX with distance attenuation. A distant, wrong zombie groan *before* a probe appears sells more tension than any new sprite.

### 7. Scarcity Pacing
**The idea:** You need variety, tools wear out, you can't hoard in one place.

**DO NOT PORT THIS LITERALLY. Port the rhythm.**
Terraria players with 100+ mods will uninstall a mod that rots food or breaks picks. Anti-masochism is foundational.

Translate scarcity pacing to *attention pacing*: The Director should not let a player farm one spot efficiently forever. Territorial predators + Hollow Hours + critter herds migrating away from noisy bases push you to move, explore, and vary biomes. Reward variety (eating different vanilla foods, fighting in different biomes gives a small stacking "discovery" feel bonus) instead of punishing monotony. Carrot, not rot.

## What Does NOT Translate

1.  **Stability as a health bar that kills you.** Vintage Story temporal stability death spiral is miserable in 3D. In Terraria it would just punish new players in caves. Cohesion must be *area comfort*, never a player stat that drains to death.
2.  **Gear degradation / food rot / nutrition micromanagement.** Direct conflict with vanilla+ and modded power curves. Vintage Story makes you a homesteader. Terraria makes you a god. Don't fight your host game.
3.  **Stealth / LOS hunting.** Vintage Story wolves use terrain and scent in 3D. Terraria is a flat side-view arena. Your version is tiles, light level, and noise radius. Accept it.
4.  **Permanent world corruption seasons.** If winter permanently kills surface critters until spring, players will just disable it. Seasons must be soft multipliers that cycle fast (every 3-4 in-game days).
5.  **Crafting-gated survival.** Temporal storms should not require a vintage-story-style shelter made of specific blocks. Any enclosed, lit, NPC-housed Terraria house must count as shelter.

## Concrete Hysteria Features, Ranked Fun / Cost

Ranked for a lightweight, no-new-enemies systems mod. Fun = how much it changes moment-to-moment feel.

### S-TIER: Build These First

**1. Territorial Predators (Director Memory)**

Existing wolf/bear/teleporting predator NPCs get: home tile, 150-tile leash, dawn-despawn immunity, scent memory (last player loud action). Leaves territory = de-aggro. Kills a territorial predator = nearby critters calm down, a new one may claim it after a day.

*Cost: Medium. Fun: Highest. This alone makes exploration feel Vintage Story.*

**2. Hollow Hours (Temporal Storm Lite)**

Rare night event, forecast by sound/light flicker 60s ahead. Spawn table remixes to out-of-place existing enemies. Music ducks, particle drift increases, probe behavior activates. Ends at dawn or when player is inside high-Cohesion housing.

*Cost: Medium. Fun: Very High. No new enemies, just pool steering + feel layer.*

**3. Panic Propagation for Critters**

Hook all Critter-tagged NPCs. Dash/explosion/predator entry triggers radius scatter, birds take flight, herd animals bolt in same direction. Adds life to every biome with zero content.

*Cost: Low. Fun: High. Sells "living world" instantly.*

### A-TIER: Strong, Cheap

**4. Cohesion Zones**

Tile scan (throttled, every 5s, 30-tile radius) counts: enclosed house walls, lit tiles, placed furniture, NPC housing valid. High Cohesion = fewer probes, critters linger, Hollow Hour effects muted. Low Cohesion (deep cave, open sky) = opposite.

*Cost: Low-Medium. Fun: High. Gives building a mechanical purpose beyond housing NPCs.*

**5. Dawn Displacement / Migration**

At dawn, non-territorial night enemies don't just despawn — if caught in sunlight/Cohesion high area they flee to caves/shade. Critters migrate toward Cohesion areas. The world feels like it has a daily rhythm instead of a spawn switch.

*Cost: Low. Fun: Medium-High.*

**6. Soundscape Ducking & Warning Cues**

During Hollow Hours and when a Territorial Predator is scent-investigating: duck music -50%, play vanilla ambient layers at distance, add subtle heartbeat/thunder only when Cohesion is dropping.

*Cost: Low if reusing vanilla sounds. Fun: Medium-High. Mood is everything.*

### B-TIER: Nice, Do Later

**7. Biome Season Multipliers**

4-season cycle (approx 12 in-game days each). Snow/Forest/Underground get spawn/critter/predator boldness multipliers. Pure tuning table, no art.

*Cost: Low. Fun: Medium. Risk: feels arbitrary if not communicated via feel layer.*

**8. Rust Spore / Ash Drift Particles**

Ambient particle spawner tied to Cohesion and Hollow Hours. More in underground, old ruins, after a raid. Pure visual.

*Cost: Low. Fun: Medium. Sells Vintage Story mood for almost nothing.*

**9. Variety Discovery Bonus**

Track biomes visited / vanilla food types eaten in last day. Small passive buff to critter spawn chance + probe curiosity (they watch longer). Replaces Vintage Story nutrition punishment with a Terraria-friendly reward.

*Cost: Low. Fun: Low-Medium. Infrastructure for faction memory later.*

### C-TIER: Skip / Trap

**10. Full Temporal Stability Meter, Gear Rot, Seasonal Crop Failure**

High cost, high player resentment, conflicts with 100+ mod packs. This is Vintage Story's hardcore core — and precisely what Hysteria must *not* be. Anti-masochism kills these on sight.

## Final Cut for MVP

Ship 1, 2, 3, and 6. That's territorial wolves that remember you, nights that occasionally go wrong in a way you can hear coming, and a surface that empties out when something scary walks through it.

That's Vintage Story's soul — an old, rusting, inhabited world that does not revolve around you — ported into Terraria using only what Terraria already spawns.

Valheim would give you a nicer porch. You already have torches.
