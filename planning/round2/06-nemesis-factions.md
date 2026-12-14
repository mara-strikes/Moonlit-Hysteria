# Seat 6: Nemesis-Lite + Faction Reputation

Project: Moonlit Hysteria
Scope: Named returning leaders, per-player faction memory, tribute, gifts, faction fights.
Rule for this seat: No new enemies, no dialogue UI, no quests. We steer what is already on screen.

## 1. Core Decisions

1. **A leader is a vanilla enemy we promote, not a new enemy.** One existing spawn gets a name, a trait, and memory. When it dies or leaves, the name retires or returns weaker.
2. **One leader per faction at a time.** Max 3 named enemies alive in the world. Perf and readability first.
3. **Reputation is per-player, per-faction.** Four players can be in four different relationships with the same faction. No global "the goblins hate you now."
4. **Reputation changes behavior, never stats.** No +damage, no +HP. A grudge leader targets you first, comes from the door you left open, and does not retreat. A feared leader keeps distance, breaks off early, and rats out the others.
5. **Truce is short and practical.** It is not diplomacy. It is "leave us alone for two minutes and we will go burn someone else's house."
6. **Bosses are exempt.** No leader promotion, no grudge, no tribute, no retreat script. Bosses stay bosses.

Factions for v1 are only the ones Terraria already spawns at night and in raids:

| Faction ID | Covers | Leader pool |
|---|---|---|
| `undead` | Zombies, Skeletons, Cursed Skulls, Ghosts | Skeletons and Zombies only |
| `corruption` | Eaters, Corruptors, Slimes in Corruption | Eater of Souls / Corrupt Slime |
| `crimson` | Blood Crawlers, Face Monsters, Blood Zombies | Face Monster / Blood Crawler |
| `goblin` | Goblins, Goblin Archers/Thieves | Goblin Warrior / Archer |
| `beast` | Wolves, Bats, Jungle hornets/bees at night | Wolf / Bat / Giant Hornet |

Pirates, Martians, Frost Legion, Pumpkin Moon, Solar Eclipse: use the same system later only if the classifier is stable. Do not launch with them. Too many special cases.

## 2. Named Returning Leaders

### 2.1 Promotion

Director may promote a spawn when all are true:

- Raid / night pressure is at Stirring or higher
- No leader alive for that faction
- Enemy is not a boss, not a critter, not a town NPC, not in a mount vehicle chain
- Enemy has lived 20+ seconds OR killed a player / town NPC in the last 10 seconds

Promotion rolls a name and a trait. No fanfare burst. A small text line over its head and in chat for players within 60 tiles:

> One-Eye Rook is leading the undead.

That is it. No boss bar.

### 2.2 Naming

Plain frontier names. First name from a short pool, epithet from what it did. Epithet can change once when it returns.

First name pools by faction:
- undead: Rook, Cobb, Lame Tom, Widow Hett, Jeb, Marrow
- corruption: Snag, Itch, Rotbelly, Vex, Canker, Slip
- crimson: Red Maw, Suckle, Pearl, Gash, Tully, Leech
- goblin: Snicket, Brack, Odo, Fenn, Grub, Nails
- beast: Old Fang, Scar, Bristle, Cinder, Hopper, Mother

Epithets earned, not rolled:
- Killed a player: `the Player-Killer`
- Fled a fight alive: `the Runner` -> on second return: `the Lucky Runner`
- Limped away under 20% HP: `One-Eye`, `Limp-Foot`, `Half-Jaw` depending on last damage type
- Killed your town NPC: `Town-Butcher`
- Scared off by fear, never hurt you: `the Watcher`

Full display: `One-Eye Rook, the Lucky Runner`
Chat short form: `Rook`

Cap: 12 remembered names per faction in world save. Oldest deeds-first enemy is forgotten unless it has a kill on record. Forgotten names go back to the pool.

### 2.3 Scars and Traits

A scar is a memory of damage, not a cosmetic sprite swap. We cannot re-sprite vanilla enemies safely. Tint and behavior do the work.

**Three permanent scars max per leader, replacing lowest severity:**

| Scar | Trigger | Effect |
|---|---|---|
| `eye` | Damage from a ranged weapon while above player | Retargets attacker 50% of the time, keeps 10 tile distance |
| `limp` | Legs/below? No. Fall damage or melee hit that leaves it <30% HP | Speed bias -15%, avoids pits, retreat threshold 10% earlier |
| `burn` | Burned / on fire / lava / Hellfire | Flee bias away from fire sources already in world |
| `holy` | Hit by Holy Arrow, Star damage, Hallowed weapons classifier tags it `holy` | Fear +10 toward that player |
| `loud` | Hit during a loud event (bomb, dynamite explosion classifier) | Startle: 1 sec PostAI freeze, then flee check |

**One trait per incarnation. Trait determines retreat and targeting. No stat padding.**

| Trait | Behavior |
|---|---|
| `stubborn` | No retreat. Targets whoever hurt it last. |
| `coward` | Retreats at 50% HP. Breaks chase at 25 tiles. |
| `bully` | Targets lowest-capability player in range. Ignores high-capability player if another target exists. |
| `shepherd` | Stays near other faction members. Buff is just steering: others bias toward it. Dies, others scatter. |
| `opportunist` | Ignores players building / not fighting. Targets the carrier, the one opening chests, the one with full inventory glow classifier. |
| `grudge-holder` | Spawned only if a prior leader of same faction died to a specific player in last 2 raids. That player is target #1 for first 30 sec. |

Trait classifier fallback: if we cannot classify weapon/damage type, no scar. No guess.

### 2.4 Memory of Who Hurt Them

Stored on the leader entity, saved when despawned/died to disk per faction memory (see §3).

Fields:
```
LeaderMemory {
  faction
  displayName
  trait
  scars[]
  incarnations       // times returned
  killsByPlayer{}    // playerKey -> count
  hurtByPlayer{}     // playerKey -> total damage dealt, capped display
  fledFromPlayer{}   // playerKey -> count
  lastKillerPlayer   // playerKey or null
  lastSeenPlayer     // for decay
  status             // alive, fled, dead, successor-pending
}
```

Player key: account name from `Main.LocalPlayer` server side `player.name` fallback to character name. Do not use WhoAmI. WhoAmI changes on rejoin.

Memory a player sees: "Scarred by Mara" is shown in the name line on return. That is the whole nemesis read. No revenge meter UI.

### 2.5 Death Consequences

When a leader dies:

1. **Immediate:** Other members of that faction within 80 tiles roll flee/scatter for 3 seconds. Shepherd trait makes this worse.
2. **Succession:** 1 raid later (not next night spawn), Director may spawn a successor:
   - New name, sometimes inherits one scar from predecessor if last killer is same player.
   - `grudge-holder` trait if predecessor was killed by a player who is online and reputation with that faction is Grudge for that player.
   - Successor is *not* stronger. It is_indexes same tier. It remembers who killed the last one.
3. **Reputation ripple:** Killer gets +20 Grudge from that faction. Witnesses (same team / within 40 tiles) get +5. Dead leader's killer does not get Fear.
4. **Loot:** No special drop table. Vanilla drops only. Maybe 1 coin bag tinted? Cut it. No incentive to farm names.
5. **Permadeath of a name:** If a leader dies 3 incarnations in a row to the same player, name is retired. Chat: `Rook is done.` Faction forgets the name. Grudge stays with faction.

If a leader flees off-screen alive:
- It returns 1-2 raids later at 70% chance, same name + `Runner` epithet, trait shifts one step toward coward (unless stubborn becomes shepherd — stubborn do not break).
- Fleeing awards the player who chased it +5 Fear from that faction. You scared it off. That matters.

## 3. Per-Player Faction Reputation

One struct per player per faction. Stored server-side in World Save, keyed by player name.

```
Rep {
  grudge   // 0..100, wants you dead
  fear     // 0..100, wants you gone
  truceUntil // worldTime
  lastOffenseTime
  lastGiftTime
  giftsGiven // 0..3, resets on offense
}
```

Grudge and Fear are separate. You can be both hated and feared. That leader is dangerous and stupid. That's good.

### 3.1 Scales and Decay

Decay is slow and only ticks when that faction is active nearby or during raids. No decay while player is offline in single-player pause. Multiplayer: decay uses elapsed world time.

Base rates per in-game day (24 min real time at 1x):

| State | Grudge decay | Fear decay |
|---|---|---|
| No contact | -8 / day | -12 / day |
| Player in different biome / away 500+ tiles from faction activity | -4 / day extra | -4 / day extra |
| Player building (peaceful classifier: no weapon fire 60 sec, placing blocks) | -6 / hour extra, cap -20/day from building | -2 / hour |
| Player died to that faction | -10 instant (they got theirs) | -5 instant |

Floor is 0. No negative reputation banks. Truce does not build credit.

Decay pauses during Frenzy/Hysteria global difficulty. People are too angry to forgive. Config: `ReputationDecayMult` 0x to 2x, default 1x. Server scope only.

### 3.2 Thresholds and Behavior

Threshold is max(grudge, fear) for state naming, but behavior splits:

| Band | Range | Leader behavior | Regular faction behavior |
|---|---|---|---|
| Neutral | 0-29 | Normal targeting | Normal |
| Warm | 30-49 | Prefers other targets. Morale break 10% earlier | Spawn bias away from player on peaceful nights |
| Hot / Grudged | Grudge 50-74 | Targets you first 50% of time. Entry points favor your base side | +spawn weight on your side of map. Night raid text calls you out |
| Feared | Fear 50-74 | Keeps +8 tiles. Flinches from loud classifier. Retreats at 40% HP | Members flee past you if you are not attacking |
| Nemesis | Grudge 75+ OR Grudge+Fear 120+ | Targets you first. Only coward checks at 20% HP. No gift acceptance while in combat | Faction raid targets your town/bed position first |
| Terrified | Fear 75+ and Grudge <50 | Does not engage unless you attack first. Retreat at 60% HP | Will not spawn within 80 tiles on Calm/Stirring. Looks for other targets |

Offense values (per player responsible):
- Kill faction member: +4 Grudge
- Kill leader: +20 Grudge to killer, +5 to witnesses
- Kill 5+ in 60 sec (classifier `rampage`): +15 Grudge to highest-damage player
- Damage town NPC of that faction? No town NPC factions here. Skip.
- Destroy faction spawner / corruption blocks? Cut. Too easy to grief multiplayer.
- Gift accepted: -15 Grudge, -10 Fear (see §5)
- Tribute accepted: -25 Grudge, -0 Fear. Tribute is public. Everyone near sees it.
- Let leader flee: +8 Fear to chaser
- Kill player defending leader (PvP assist classifier): +10 Grudge if killer is on opposing team

Defense values:
- Die to faction: grudge/fear drop as above. Death settles accounts.
- No offense for 1 full raid cycle where faction was active: -10 both.

### 3.3 Truce

Truce is per-player, per-faction.

Trigger: Player has Grudge >=50, Fear <75, and either pays tribute or lets a leader flee twice, or goes 90 seconds without dealing damage to that faction while within 80 tiles and unarmed (weapon classifier = none / peaceful tools only).

Duration: 3 in-game hours (~4.5 min real). Renew, don't stack.

Effect:
- That faction will not target you unless you attack first or a leader with `grudge-holder` trait spawns (grudge-holder breaks truce for you only).
- They may still spawn near you. They walk past. Terraria AI is dumb. Steering bias away from you is enough.
- Truce breaks instantly on damage dealt to that faction by you. Your +Grudge resumes.
- Chat line once: `The undead leave Mara alone — for now.`

Truce is not announced with a meter. Player learns it by not getting jumped.

## 4. Tribute and Beacon Mechanics

No new items. Use vanilla objects players already carry.

### 4.1 Tribute

Definition: Drop 50 gold coins worth of sell-value-matching goods (use capability proxy log scale from core design; cap effective value by era) OR 1 stack of faction-preferred material (see §5) into a chest within 30 tiles of a leader spawn point / raid entry you can see.

Simpler v1 implementation — cut the chest detection if it's brittle:
**Tribute = throw on ground.**
Player drops the tribute pile (coins + items in one drop action) within 40 tiles of at least 3 faction members or the leader. System scans dropped Item entities in 15 tile radius for 5 sec after drop.

If value >= era tribute threshold (Era 1: 5g, Era 2: 20g, Era 3: 50g, Era 4: 100g, log-capped — past Hardmode coins don't buy forgiveness fast):
- Leader stops, picks up (despawns items), chat line, truce granted to dropper (and only dropper).
- Grudge -25, reputation stores last tribute time.
- Cooldown: 1 tribute per faction per raid per player.

Steal-proofing: If another player picks up tribute items before leader despawns them (within 2 sec), tribute fails. Chat: `Snicket snatches the tribute back.` No punishment. Just lost money. Players learn to toss and step back.

### 4.2 Beacon

Beacon is a place, not an item. Build it with vanilla blocks yourself.

Valid beacon: 5x3 dirt/wood/stone platform, campfire on it, 1 torch of any type, within Corruption/Crimson/Jungle biome or within 100 tiles of a town. Campfire is the signal vanilla already understands.

Effect when valid and player stands still near it 10 sec during night:
- Director at Stirring+ may route the next raid spawn to *away* from beacon owner if Grudge is high (they are avoiding you / respecting the fire). If Fear is high, beacon *attracts* a scout leader to check you out — leader spawns at edge, watches 20 sec, leaves if you don't attack. That scout can become named next raid.
- Unlit campfire = no effect. No quest popups.

Cut from deliberation: Beacon does not summon guaranteed raid. Does not give buffs. It is a signpost for the Director, and a place the player can feel they made a deal. If we can't get campfire detection reliable across mods, beacon ships as pure Director bias: last campfire lit by player near a raid entry = spawn bias away. No UI.

## 5. Gifts

Gifts are tribute's little brother. Cheap, repeated, deniable.

Throw 1 item near faction members (not in combat):

| Faction | Accepted gift (vanilla item) | Payoff |
|---|---|---|
| undead | Bone, Rotten Chunk, Shackle | -8 Grudge |
| corruption | Rotten Chunk, Worm Tooth, Vicious Powder (if Corruption world) | -8 Grudge |
| crimson | Vertebrae, Bloodroot? Use Vertebrae, Crimson Seed | -8 Grudge |
| goblin | Sticky Bomb? No. Rope, Torch, Wooden Arrow bundle — they like salvage: Iron/Lead Bar | -8 Grudge |
| beast | Cooked Fish, Feather, Acorn | -8 Grudge, +5 Fear (you feed them, they respect size) |

Rules:
- Accept chance 60% if not in combat, 0% if leader took damage in last 10 sec.
- Coward/timid leaders accept at 90%. Grudge-holder never accepts first gift after predecessor death.
- 3 accepted gifts in one raid = auto-truce check. Gifts stack less than tribute.
- Gift spam protection: 5 min per player per faction cooldown beyond first accept. Farming Bone at skeleton farm to cheese reputation is intended to be slow, not impossible. Era caps it: gifts from Pre-Hardmode farms stop working after Mechanical bosses if Fear is Terrified — they won't risk it.

Chat line small, only to gifter within 40 tiles in multiplayer to avoid spam: `Rook takes the bone.`

No hearts, no UI.

## 6. Faction-vs-Faction Moments

Vanilla enemies mostly ignore each other. We steer, we don't reprogram combat AI.

Trigger: Two factions' leaders alive within 100 tiles on same night, OR raid overlaps a natural biome spawn (e.g. Goblin raid hits Crimson).

Behavior:
- Leaders PostAI bias toward each other if Slime/Corruption vs Crimson, or Undead vs Goblin (classic rivals). They will path into each other and vanilla contact damage does the rest.
- Regular members keep their vanilla targeting. If they happen to hit the other faction, that damage counts for scars.
- One chat line at start: `The goblins and the hollow are killing each other. Stay out of it.`
- If player does zero damage in that fight for 60 sec and someone picks up gifts/tribute dropped mid-fight: apply gift rules at 2x value. Chaos is opportunity.
- If player interferes and kills a leader mid faction-war: killer gets Grudge from *both* factions (+15 each). You ruined their war.

Cut: No alliances, no shared raids, no faction war loot bonus. If they kill each other, vanilla drops fall. That's enough.

## 7. Dialogue / Text Lines — House Voice

Rules: Short. Concrete. No purple nicknames. No "the darkness hungers." Talk like a person at a fence line.

Delivery channels:
- Chat (server broadcast) for leader death, succession, truce start
- Floating text over leader for scar moments, flee, gift accept (only owner sees in multiplayer if >1 player in range? Broadcast floating text is fine, it's world)
- No modal windows. No portraits.

Examples:

**Leader appears:**
- `One-Eye Rook is up with the dead.`
- `Snag has come back to the Corruption. He is limping.`
- `Old Fang is running the beasts tonight.`

**Leader remembers you:**
- `Rook remembers Mara. He came for her door.`
- `This one was scarred by Jon. Watch for the limp.`

**Flee / retreat:**
- `Rook runs. Jon chased him clean off.`
- `Snicket won't fight you children. He is gone.`

**Death:**
- `Rook is dead. Jon put him down.`
- `The undead won't forget that.`
- `One-Eye Rook. Done for good.`

**Successor:**
- `A new one has taken Rook's place. It knows Jon's face.`
- `Widow Hett has picked up where Cobb left off.`

**Truce / tribute:**
- `You left gold for the goblins. They leave you be tonight.`
- `Mara gave them a bone. They took it and moved on.`
- `No hard feelings if you keep your distance.`

**Faction war:**
- `The crimson and corruption are at each other's throats. Let them.`

**Gift reject (grudge-holder):**
- `Rook spits the bone out. He still remembers.`

Character voice anchor: a neighbor describing a fight he saw. Not a narrator. Not a system message.

## 8. Multiplayer Edge Cases

This is where nemesis systems usually break. Lock these:

1. **Per-player reputation is server-authoritative.** Clients send damage events vanilla already sends. We tally on server. Client configs cannot set reputation.
2. **Grudge-holder targeting in 4-player:** Leader spawns targeting only grudge player for first 30 sec, then normal. If that player is offline/dead/off-screen, trait fizzles to bully. No idle leader waiting at spawn.
3. **Tribute steal:** First player within 5 tiles of dropped pile when leader despawns it gets credit. If the dropper leaves radius, credit goes to nearest player to the leader. Harsh but readable. Announce in chat who got truce.
4. **Shared base grief:** Player A builds beacon to attract raids, Player B gets raided. Beacon bias is per-player position, only routes spawns relative to beacon builder's bed. If two beacons overlap, Director picks higher Grudge player as target. No hard block.
5. **Team play:** Same-team players share Fear witnesses at 50% rate, Grudge at 25% rate. Captain cannot tank reputation for the team. Let the loudmouth be hated solo.
6. **Rejoin / name change:** Reputation keyed by account name. If account name changes, old rep is orphaned and decays. Acceptable v1. Document it in config tooltip.
7. **Offline leaders with mixed online:** If grudge player logs off mid-raid, leader retargets highest-threat player present by capability proxy. No waiting.
8. **Difficulty handicap interaction:** Per-player challenge pressure slider multiplies Grudge gain/loss for that player only. High-pressure player gets hated faster but also forgiven faster (decay x1.5). Low-pressure player is ignored more. Captain setting on server overrides client.
9. **Sync:** LeaderMemory syncs as small packet set: faction, name index, trait byte, scar bitmask, lastKiller hash. Under 64 bytes. No full damage history sync to clients.

## 9. Config (tModLoader ModConfig — do not build custom UI)

Server scope config, use built-in sliders:

- `Nemesis Enabled` bool, default true
- `Leader Memory Length` slider 0-3 raids before return, default 2
- `Grudge Gain Mult` 0.0-2.0 step 0.1, default 1.0
- `Reputation Decay Mult` 0.0-2.0 step 0.1, default 1.0
- `Truce Length Minutes` 1-10 slider, default 4
- `Tribute Era Cap Mult` 0.5-3.0, default 1.0 — lets servers make tribute cheap for boring playthroughs or expensive for hysteria runs
- `Faction Wars Enabled` bool, default true
- `Show Leader Names In Chat` bool, default true — off for purists, name only on hover/nameplate

Client scope:
- `Float Text Scale` slider for accessibility
- No reputation HUD client config. If we add HUD later, it lives here. For v1, no HUD.

## 10. What to Cut to Keep It Lite

Hard cuts for v1. If it is not here, it does not ship:

- **No nemesis base.** No persistent enemy camp rebuilding between sessions.
- **No dialogue trees, no interact-to-talk.** Leader is hostile or ignoring you. That's the interaction.
- **No reputation meter UI.** Players feel it. Chat lines tell them why.
- **No inventory of leader gear as rewards.** No magic sword from Rook.
- **No per-enemy permanent memory beyond 12 names/faction.** If we remember everyone, we remember no one.
- **No cross-faction alliances or betrayals.** Undead do not team with goblins except when both hate the same loud player that night.
- **No stat padding for successors.** Harder successor = same enemy, meaner targeting. Director Era already raises pressure.
- **No boss nemesis.** Moon Lord does not remember you. That is fine.
- **No gift inventories or shop.** Throw it on the ground. Walk away.
- **No spawn protection cheese.** If you have Terrified fear and hide in a box underground, they ignore you. That's correct.

Soft cuts if classifier is messy:
- Beacon settlement routing (keep only spawn bias away)
- Scar system beyond burn/limp (holy/loud may need damage-type tags we don't have vanilla cleanly)
- Shepherd aura steering (fallback: shepherd = coward inverted)

## 11. Era Gating

- **Era 1 (Pre-Boss):** Leaders only, no succession grudge-holder. Truce possible, tribute cheap.
- **Era 2 (Eye/Cthulhu to Eater/Brain):** Succession unlocked. Gifts unlocked.
- **Era 3 (Skeletron to Wall of Flesh):** Faction wars unlocked. Beacon scouts unlocked.
- **Era 4 (Hardmode):** Terrified band spawns elsewhere. Tribute value caps hard, coins stop mattering.
- **Era 5 (Mech to Moon Lord):** Nemesis names retire faster (memory 8/faction). World has bigger problems than Rook.

Eras use progression classifier from core design (bosses killed). Not player gear score. Gear is for capability proxy per-player. Eras are world state.

## 12. Implementation Order for Seat 6

1. Rep storage + grudge/fear tally from vanilla kill/damage hooks (server only). Decay tick on world time.
2. Leader promotion + name/trait + chat lines. One faction first: undead. Prove it doesn't brick.
3. Flee/death/succession memory. Cap 12.
4. Truce from non-aggression (no tribute yet). Test multiplayer retarget.
5. Gifts (throw scan). Then tribute (value scan + era caps).
6. Faction war steering.
7. Beacon campfire bias (last, cut first if needed).

Acceptance test we care about: A player kills Rook twice, logs off, comes back next night. Rook is not there but a new leader with Rook's scar comes for the player's door, says one line, and the player says "oh no, it's that guy" out loud. That is the whole feature. Everything else is tuning.
