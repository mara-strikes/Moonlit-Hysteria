# Hysteria — Seat 3: Beyond Raids
## What Else Makes Terraria Feel Alive

Scope rule holds: **No new enemies. No new bosses. No boss AI touched.**
We steer what is already on screen. If a feature punishes a player for playing their way — builder, fisher, miner, summoner, mage — it is cut.

Everything below is a toggle in ModConfig. Default on only if it is cheap, readable, and safe in a 100-mod stack.

Rank is **fun gained / hours to build**, not coolness on paper.

---

### Rank Table

| Rank | System | Cost | Why It Earns Its Place |
|---|---|---|---|
| 1 | Night Sky & Moon Mood | S | Players look up every night. One line of text + tint sells the whole mod early. |
| 2 | Critter Warnings | S | Fireflies, birds, bunnies scatter before a raid / Blood Moon. Readable, no combat change. |
| 3 | Town Life at Dusk | S-M | NPCs go home, doors close, lamps matter. Towns stop feeling like spawn pads. |
| 4 | Boss-Night Hush | S | Boss is untouched. The *world* reacts around it. Cheap atmosphere win. |
| 5 | Enemy vs Enemy Memory | M | Factions already fight in vanilla. Bias who shoots who, who flees who. Tactical, not stat padding. |
| 6 | Fishing & Mining Quiet | S-M | Rewards peaceful play with calmer nights and lucky moments. Gives Calm mode a point. |
| 7 | Underground / Sky / Ocean Pressure Rhythm | M | Exploration gets a pulse without darkness gimmicks or spawn floods. |
| 8 | Event Interplay Rules | M | Blood Moon, Eclipse, Invasion, boss night, town raid — only one owns the night. No pile-on. |
| 9 | Biome Moods | M-L | Nice, expensive to tune, easy to annoy. Ship last and ship light. |

S = under a day. M = 2-4 days with tuning. L = only after core director is proven.

---

## 1. Night Sky & Moon Mood — Ship First

**What:** At dusk, one plain line in chat / a small mood tag near the clock: moon phase, tomorrow's weather tendency, and director pressure word.

Examples, house voice:
- `Full moon. Clear. The night will be busy.`
- `New moon. Quiet dark. Good night to mine.`
- `Waxing moon. Fog coming. Monsters will smell blood sooner.`

No UI screen. No new panel. Vanilla clock still rules. This is just a caption.

**How:** Read `Main.moonPhase`, `Main.cloudAlpha` / rain state, and our own Stirring pressure value at dusk once. Cache a string for the night. Do not poll per frame.

**Guardrail:** If config sets Atmosphere Text = Off, nothing prints. No color spam. No sound on every night.

**Fun/Cost:** Highest. Players plan around a forecast. It makes weather and moon phase *mean* something without changing a single spawn table.

## 2. Critter Warnings

**What:** Critters already flee players and enemies poorly. Make them flee *trouble* sooner and in a readable direction.

- Birds and squirrels scatter 3-4 seconds before a town raid entry wave.
- Fireflies / butterflies go down to ground level on high-pressure nights.
- Bunnies in Forest stop grazing and face the direction of an incoming raid entry.

We do not add critters. We set a steer: if `critter velocity bias away from raid entry point` reads true, apply a small PostAI nudge for 90 frames. Bosses and dungeon critters exempt.

**How:** GlobalNPC PostAI, check a cached `HysteriaNightState` enum: Calm / Stirring / RaidIncoming / BloodMoon / BossActive. Only critter types whitelisted by vanilla `NPC.catchItem != 0`. Throttle to every 15 ticks.

**Guardrail:** Never chase critters into lava, pits, or player houses. Cap nudge speed below vanilla flee speed. If unsure of a modded critter, do nothing. Safe fallback is the rule.

**Fun/Cost:** Players learn to read the forest like a scout. It is a warning system you can see without a minimap marker. Cheap because it is just velocity bias on things that already move.

## 3. Town Life at Dusk

**What:** Towns feel lived in, not parked.

- At sunset, town NPCs already path home in vanilla. We add: they prefer a lit doorway, stop crowding the spawn point, and face inward when a raid is warned.
- Lamps, torches, and campfires in a town tile radius lower local raid pressure slightly and raise NPC settle speed. Unlit towns do not.
- During a raid: non-combat NPCs cluster indoors, shutters are just closed doors from other mods — we open nothing, we break nothing. They stop wandering into the fight.

**How:** No NPC AI rewrite. PostAI check: if NPC is town-type and `RaidIncoming`, bias movement toward its home position saved by vanilla. Distance cached every 30 ticks. Light check: sample up to 40 tiles around town center every 60 ticks, count placed light tiles. Cache town glow level.

**Guardrail:** Never teleport NPCs. Never lock a player out. Never require furniture from this mod — we read light that is already there, any mod's lamps count. If home position is invalid, do nothing.

**Fun/Cost:** Builders get rewarded in-world: a lit, walled town is calmer. Raids feel like an attack *on a place*, not on a spawn rectangle. No bricking playstyle — an unlit sky-base still works, it just gets no bonus.

## 4. Boss-Night Hush

**What:** When a boss is active, the world holds its breath. Boss AI untouched.

- Director spawns paused. Critters hide. Town NPCs stay indoors.
- Raid timer freezes. No town raid entry while a boss is alive within 120 tiles of town.
- Moon mood tag switches to: `Boss out. World is watching.`

On boss death, 20-second quiet window before director resumes. Loot collects in peace.

**How:** Listen for boss NPC presence by vanilla `NPC.boss == true`. Set `BossActive` flag. Director and ambient spawners check flag and stand down.

**Guardrail:** Modded bosses that forget the flag still trip it via type check. If two bosses at once, flag stays. We never despawn, buff, nerf, or steer the boss.

**Fun/Cost:** Fixes the worst vanilla+ feeling: grinding through a boss while trash and a raid pile in. Tactical breathing room. Almost free to build.

## 5. Enemy vs Enemy — Faction Memory, Not a Brawl Mod

Vanilla already has this: skeletons vs slimes ignore each other, corruption fights forest, etc. Hysteria makes it readable and remembers who you fed.

**What:**
- Trait classifier, safe fallback: Melee-biter, Shooter, Flyer, Spitter, Zombie-kin, Beast. Unknown modded enemy = Neutral Beast, does nothing special.
- Small PostAI target bias only: a Shooter already targeting you may switch to a Beast that hit it first. A fleeing low-HP enemy (morale system) may run *toward* its faction kin, not toward town.
- Faction memory lite per player: if the player mostly kills Corruption kin in a night, Forest beasts target the player slightly less that night, Corruption kin slightly more. Resets at dawn. No permanent grudge from this system — nemesis leaders carry the long memory.

**How:** On NPC hit by another NPC, store `lastAttackerFaction` for 10 seconds. PostAI may pick that target if we are already in a valid target list. We never force `target = otherPlayer`. We never make a neutral enemy suddenly hostile to its own spawner group.

**Bosses exempt. Town NPCs exempt. Summoner minions exempt.**

**Guardrail:** Cap switches per enemy per 2 seconds. If a modded enemy has custom AI we cannot read, we leave it alone. No friendly-fire farming exploits: NPC killing NPC gives player no Hysteria credit, no grudge credit, no drop change from us.

**Fun/Cost:** Fights look smarter without a single stat change. Players can drag corruption into forest wolves and watch. Medium cost because target switching is fiddly and must be tested.

## 6. Fishing & Mining Quiet Moments

Core promise: peaceful building lowers pressure. These moments pay that promise off in small, readable ways.

**Fishing:**
- On Calm nights with no raid warning, bobber bite window widens by 15%. No change to loot table.
- A bright firefly-style glint at the bobber tip 0.5s before a bite on high-pressure nights — a tell, not a trap force-snap.
- Dangerous water (Ocean at night, Blood Moon water) shows mood tag: `Water is loud tonight.` No damage change.

**Mining:**
- Underground, when pressure is low, ore veins already placed by the world get a faint sparkle ping every few screens — sound only if player has a pickaxe out. No wallhack. No ore ESP.
- When a vein breaks, nearby worms / bats bias away for 2 seconds instead of straight at the player. Miner gets a breath to look around.

**How:** Fishing hook check only on bite timing, no per-frame scan. Mining sparkle: listen to TileChange events we already see, play sound sparsely, throttle to once per 8 seconds max.

**Guardrail:** No auto-fish. No bonus catches from us. No underground darkness change. Summoners and builders in a mine shaft gain the same quiet window — playstyle is not taxed.

**Fun/Cost:** Cheap, human moments. Makes Calm/Stirring slider feel good, not just less punishing. Players remember a quiet night that paid off.

## 7. Exploration Pressure — Rhythm, Not Punishment

Cut any idea of locking vision, draining light, or flooding spawns underground. The pressure is timing and sound.

**Underground:**
- Deep Cavern / Underworld biomes: distant drip and rumble sounds get slightly more frequent on Stirring+ nights. A single text tag on entry: `Deep rock. Sounds travel far.`
- Director raid entry points never pick Underground towns. Exploration nights are exploration nights.

**Sky:**
- Above 300ft, wind bias on PostAI for Flyers only, tiny lateral steer, stronger on full moon. Gliders feel lift. No player physics change. Ever.
- Harpies and Wyvern-kin from other mods: unknown = no steer. Vanilla Harpy only at first ship.

**Ocean:**
- Surface Ocean at night on Frenzy+: fishing quiet bonus turns off, critter warnings turn on stronger. The sea tells you to move to shore or go deeper deliberately. No new water enemies from us.

**How:** Biome check via player position only, cached every 30 ticks. Sound via vanilla SoundEffect playback at player position, throttled.

**Guardrail:** No fall damage change. No light radius change. No oxygen change. If a sky base is lit and settled, pressure stays low — builder wins.

## 8. Event Interplay — One Night, One Owner

This is the anti-pile-on rule. Vanilla events are loud already.

Priority when nights collide:
1. **Boss active** — everyone else waits.
2. **Blood Moon / Eclipse** — vanilla event owns spawns. Director pauses raid entries, keeps morale and faction memory running. Mood tag says so.
3. **Invasion / Party / other mod event** — director lowers pressure gain that night by half. No raid launch during active invasion near town.
4. **Town raid** — only if none above are running.
5. **Normal night** — director at full pace.

After a Blood Moon, next night starts at lower pressure. Players feel the world recover.

**How:** Single `NightOwner` enum set at dusk, re-checked every 60 ticks. All spawner hooks read it. No stacking timers.

**Guardrail:** Never cancel a vanilla event. Never delay a boss summon. Never block a player from triggering their own event. We only hold *our* raid.

**Fun/Cost:** Prevents the exact masochistic stack this mod exists to fix. Medium cost, high trust payoff in hyper-modded packs.

## 9. Biome Moods — Ship Light or Not At All

**Minimal viable version:**
- Forest: birdsong stops 1 minute before raid warning.
- Desert: wind sound rises at dusk on Stirring+.
- Snow: critters huddle, breaths visible? No particles if cost spikes.
- Corruption/Crimson/Hallow: mood tag names the biome at biome entry once per night, with tonight's faction lean: `Crimson pack is bold tonight.`

**Cut from v1:** Custom music layers, custom weather, biome-specific enemy buffs, biome lockouts. Too much tuning, too easy to grate.

**Guardrail:** Any mood that needs a per-frame particle system is cut. Sound and text only.

---

## Small Readable Moments — The List To Steal From

These cost almost nothing and players talk about them:

- Distant war horn / drum at raid launch, direction-panned by entry side. One sound, once.
- Town bell-ish click when NPCs reach home at dusk. Vanilla door sound reuse.
- Critter scatter described in #2.
- Moon mood caption described in #1.
- `World is watching.` during boss, `Night is spent.` at dawn after a raid survived. Dawn line only if raid happened. No spam on quiet nights.
- Era caption on boss kill: `Era holds.` — progression pacing without a menu.

All sounds reuse vanilla or are short, throttled, and mutable via config volume category: Atmosphere Sound On/Off.

## Cut List — Masochistic, Boring, Or Brick Risk

Cut outright, do not revisit without a proof they are fun:

- Darkness / vision shrink underground or at night on higher global difficulty.
- Enemy speed, damage, or HP padding tied to Hysteria presets. Adaptation is composition, entry, timing.
- Hunger, cold, sanity, stamina for mining/fishing.
- Forced lava rising, ceiling crush, or terrain edits to speed players up.
- Critter / town NPC harm rules that punish the player for a raid they did not trigger.
- Custom weather that changes jump physics, flight, or projectile speed.
- Any fishing minigame, mining rhythm meter, or QTE. Terraria is not that game.
- Boss enrage timers, boss adds from Hysteria, boss light shows that obscure tells.

If a feature needs a tutorial popup to explain it, it is too much. One mood line is enough.

## Config Shape (ModConfig, No Custom UI)

Server scope where it affects spawns and pressure. Client scope where it is sound/text only.

- `GlobalPreset`: Calm / Stirring / Frenzy / Hysteria
- `AmbientEcology`: On/Off — critters, enemy-vs-enemy bias
- `TownLife`: On/Off
- `BossNightHush`: On/Off
- `ExplorationMoods`: On/Off
- `FishingMiningQuiet`: On/Off
- `EventInterplay`: On/Off
- `AtmosphereText`: Full / Minimal / Off
- `AtmosphereSound`: On/Off

Per-player handicap sliders stay in the director config. This seat adds no per-player punishment sliders.

## Ship Order For v1

1. Moon mood caption + NightOwner enum + Boss-Night Hush.
2. Critter warnings.
3. Town dusk settle.
4. Event interplay priority.
5. Fishing/mining quiet.
6. Enemy-vs-enemy bias — behind config, default On only after testing in a clean stack and a modded stack.
7. Underground/sky/ocean rhythm sounds.
8. Biome moods minimal — Forest birdsong stop only. Rest waits.

If time runs short, cut 8, then 7. Never cut 4. The feeling that the world is fair during a boss is the product.

**Test rule for every item above:** Run a fresh vanilla world, a builder world with a big lit town, and a 50-mod pack world. If any item needs a code exception for one popular mod to stop it bricking, it goes default Off.
