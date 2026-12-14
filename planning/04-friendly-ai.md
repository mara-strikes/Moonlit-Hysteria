# Moonlit Hysteria — Seat 4: Friendly AI

**Owner:** Town NPCs, pets, summons, sentries, traps interplay
**Design rule:** Friendly AI is *competent help, never a replacement player.* It buys time, spots danger, holds a door, focuses what you already hit. It does not clear waves, farm bosses, or rewire your base while you are away.

## 1. Core Architecture — Opinionated and Cheap

Do **not** build full GOAP for Town NPCs. Vanilla NPCs have terrible pathfinding, housing/teleportation hacks, and 100+ modded NPCs will break any ambitious planner.

Build a 3-layer system all ticked at 2-4 Hz, not per-frame:

1.  **Town Sense (shared blackboard, 1/sec):** One map per validated housing cluster / Pylon zone. Tracks: threat direction, last probe entry point, night raid active, safe houses, boss nearby, fire/blood moon.
2.  **Role State Machine (per NPC, cheap):** Civilian, Shelter, Watch, Militia, Flee, Social. 6 states max.
3.  **Personality Modifier:** Brave / Cautious / Bossy / Devoted / Panicky per vanilla NPC type. Modded NPCs default to Cautious, and are *never* given weapons unless they already had them.

No NPC ever: opens chests, rewires, breaks/places blocks, moves furniture, uses player ammo/health potions, or locks the player out. Period.

## 2. Town NPC Intelligence

### 2.1 Door Discipline and Shelter — MVP Feature #1

This is the single most readable "they got smarter" win.

**Day / Calm:** Normal vanilla wandering. Doors left as player left them.
**Dusk warning (1 min before night):** Watch NPC rings appropriate emote, civilians head home.
**Night / Raid / Blood Moon / Invasion:** Civilians:
- Path to their assigned housing room, prefer rooms with a closable door and no enemy within 15 tiles.
- Close doors behind them. **Never lock a door if the player is outside it, if a pet is outside it, or if an enemy is on the other side trying to path through the house interior.** Door-locking is visual only — NPC will stand at door and "hold" it, which adds a +Defense debuff to enemies pushing that door for 3 sec. No actual path-block griefing.
- If their house is breached / enemy inside 10 tiles: abandon to a designated **Safe House** (nearest other valid housing with interior space). This makes Pylon towns feel coordinated.
- If cornered with no housing: cluster together, cower emote, +10% damage resistance while grouped. They do not die-fight.

Teleport-to-home at dawn only if stuck >20 sec. Track stuck counter — vanilla NPCs get permanently wedged in platform shafts otherwise. Teleport is *returning* them, never teleporting enemies in.

**Player exemption:** Doors never close on the player within 3 tiles, and open instantly for player. An NPC opening a door will pause if an enemy is within 5 tiles on the other side — readable counterplay: you can shout-drop? No. Just have them hold for 2 sec then slip out side exit. Do not create soft-locks.

### 2.2 Watch Posts and Militia

Add two player-placed furniture tags, no auto-placement by NPCs:

**Watch Post (1 tile chair + lantern on platform recommended):** Any civilian assigned by player right-click toggle: Guard / Militia / Off. They will stand there at night, 35-tile sight radius for Town Sense. Gives early emote: `!` toward probe direction 10 sec before raiders arrive. That is their main value — information.

**Alarm Bell:** Player-crafted, placed. When rung by NPC or player: all town NPCs within town instantly switch to Shelter/Militia and stop wandering into danger. 60 sec cooldown. Pure player agency tool. NPCs ring it only on first enemy contact within town or boss spawn — max once per raid. No spam.

**Militia is restricted:**
- Only NPCs with a lore-plausible weapon fight at night: Arms Dealer, Nurse (heal-only), Dryad (magic), Goblin Tinkerer (shock prod), Party Girl (confetti distraction — slows), Mechanic (turret buddy). Others flee.
- Militia DPS is capped at **15-25% of expected player DPS for that era** (see §5). They are there to delay a probe, not kill a raid. Damage is flat era-scaled, ignores player accessories/modded weapons. No loot scaling exploits.
- Militia only engages *inside town bounds* and only enemies already targeted by player, a sentry, or a trap in last 3 sec. They never chase across the map or follow you to a boss arena.
- Nurse heal: +2 HP/sec to nearby NPCs only, never heals player beyond her vanilla shop effect. Player healing from NPCs is a balance and annoyance trap.

This prevents modded players with 200 DPS town guns from trivializing, and prevents vanilla players feeling cheesed by NPC kills stealing last hits/loot (kills by militia grant 50% loot drop chance, no quest credit).

### 2.3 Personalities and Happiness

Assign 1 trait per NPC type, shown in dialogue, not mechanics-heavy:

- **Brave (Arms Dealer, Pirate):** Militia threshold low, flees late, taunts adaptation.
- **Cautious (Merchant, Angler):** Shelters at first emote, complains loudly, seeks preferred neighbor.
- **Devoted (Nurse, Zoologist):** Stays near assigned player house/pet, shelters pets first.
- **Bossy/Organized (Steampunker, Clothier):** First to Watch Post, rings bell early, organizes Safe House.
- **Panicky (Party Girl, Guide in danger):** Flees early, clusters, may drop a panic slow aura. Funny, not harmful.

**Happiness interaction:** Do not change vanilla happiness numbers. Under threat, preferred neighbors get a shelter bonus: they will share a Safe House willingly and morale stays up. Hated neighbors will refuse to share a cramped room and pick separate houses — this is communicated, not punished. No happiness penalties during raids; happiness is settlement, fear is temporary.

**Dialogue hints about adaptation — critical readable layer:**
Rotate 10-15% of night dialogue to be Town Sense lines, never replacing shop/happiness lines entirely:

- "They came from the east wall again. I marked it." [Probe direction learned]
- "The flying ones burned by the fountain last night. They won't like water traps." [Player trap placement noted]
- "I heard them counting our guns. Blunt arrows tonight, maybe?" [Composition shift]
- "Guide says they retreat when the bell rings twice. Twice!" [Teaches player bell mechanic]

Lines trigger only if event actually happened in last 5 minutes. No fake hints. This is the tutorial.

### 2.4 Pets

Vanilla pets and modded non-combat pets get a **Scout** role, compensation for their uselessness:

- Extend Watch sight by +8 tiles, alert emote at 20 tiles.
- During Shelter, pets teleport/flee to owner's house interior first, never counted as town population.
- **No combat pets of our design.** If a modded pack gives pets damage, we do not buff it. We give them positioning: they avoid trap lines and stay behind sentries.
- Pet happiness: Devoted NPC tends pet if raid lasts >2 min — pet shows hearts. Cosmetic only.

## 3. Summon / Minion Targeting

This is where we help modded players most, and risk breaking them most. Rule: **assist, never override.**

Provide 3 player-selectable stances via a small UI button on summon weapons / dedicated keybind (default: cycles). Default = vanilla behavior for any modded minion we don't recognize.

1.  **Vanilla (default for foreign mods):** We touch nothing.
2.  **Assist:** Minions prefer: (a) target player just hit by whip in last 4 sec, (b) lowest-HP non-boss enemy within 18 tiles of player, (c) healer/support enemy if marked. Prevents minions chasing a bat across screen while goblin shaman heals.
3.  **Guard Post:** Minions anchor within 12 tiles of a sentry/watch post/player housing door. Does not teleport across map.

Hard constraints:
- No formation AI that requires reprogramming every modded minion's movement. We only apply a steering bias and target retarget timer (0.5 sec), capped force so strong minions ignore if needed.
- Whip Focus is amplified: Assist minions have +100% priority to whip-hit target for 3 sec. This makes summoner active play rewarded, not passive.
- Anti-clump: light separation for our/vanilla minions only, radius 1 tile. Prevents death-orb stack.
- Sentries (Ballista, Staff of the Frost Hydra, modded turrets) get Guard Post anchor by default if placed near a Watch Post. They will not be moved by NPCs.

Cut: NPC-controlled summons, shared minion cap boosts, summoner NPC summons that follow player into invasions. Too much balance surface.

## 4. Sentries / Traps Interplay

NPCs are *smart about player defenses*, never owners of them.

- NPCs path around active trap dart/fire lines — +5 tile avoidance. They will not stand on pressure plates. Our NPCs do not trigger traps. Player-wired traps unaffected.
- Militia will not stand in front of a sentry's line of fire cone. Recognizable: they duck emote when sentry fires over them at higher Hysteria.
- The Mechanic, if on Watch, will *point* at a damaged/dry trap (emote) but never repair/rewire. Repair is player's job; avoiding grief is non-negotiable for builder players.
- Design intent: Player builds a kill corridor on east wall -> Sense notes kills from east, NPC dialogue + Watch Post placement hint there, enemies adapt to west. Player moves defense. Loop is readable.

Do not add new trap types in v1. Adaptivity around existing vanilla/modded traps is enough.

## 5. Scaling — Era x Hysteria, Without Replacing Player

Friendly competence must grow *because enemies adapt*, not because NPCs get stronger guns.

| Era | Town Sense | Militia | Summon Assist |
| :--- | :--- | :--- | :--- |
| **Pre-Boss / Early** | Shelter only, bell manual | None. Arms Dealer plinks | Whip focus only |
| **Pre-Hardmode (Eye/Cthulhu to Wof)** | Watch Posts, door discipline, Safe House | 2 NPCs max, probe delay | Target low-HP assist |
| **Early Hardmode** | Probe direction memory (24h) | 3 NPCs, era DPS cap | Guard Post |
| **Mech / Plantera** | Raid composition hints in dialogue | Heal/shock support, not DPS race | Healer priority, anti-clump |
| **Lunar / Endgame** | Full blackboard, bell auto-ring once/raid | All eligible, still DPS-capped | Full assist |

**Hysteria Level (independent difficulty):**
- **Calm:** NPCs shelter early, never militia beyond Arms Dealer. Summons Assist off by default. Friendly as vanilla as possible.
- **Stirring:** Default. Door discipline + Watch emotes. Militia inside town only.
- **Frenzy:** NPCs ring bell proactively, cluster Safe Houses, summon Assist on by default for vanilla minions. Militia delay +50% (they hold doors longer, not hit harder).
- **Hysteria:** NPCs predict probe entry (Sense remembers last 3), pet scouts +radius, Mechanic calls out trap dry-spots. **Damage does not scale up.** Their value is information and minutes bought. Enemy adaptation is stronger here, so player needs smarter friends, not stronger ones.

Global cap: Friendly kills per night should be <10% of raid kills in testing. If NPCs exceed that, nerf range, not damage.

Settings: `Friendly Assist: Off / Reactive (vanilla+) / Proactive (Stirring+)` — server/host controlled. Off must fully restore vanilla NPC/summon behavior for purists and modpack stability.

## 6. Failure Modes and Mitigations — The Annoyance Budget

**1. NPC as hostage / permanent loss**
Risk: Enemy adaptation kidnaps NPC, happiness collapses, player hates mod.
Mitigation: **No permanent kidnapping, no NPC death by raid in v1.** Worst case in Hysteria+: NPC is "trapped" in a cage/barricade event for 90 sec inside town, player cuts them free by killing 3 guards. NPC returns to house immediately after, no housing loss, no debuff beyond dialogue. Never during boss fights. Opt-out at Calm/Stirring.

**2. Door discipline traps player/enemies, breaks housing validity**
Mitigation: Hold-door is a buff/debuff, not collision. Doors never lock. Housing validity check runs on vanilla frames only; our shelter movement uses existing houses, never declares new ones. If stuck in door tile >3 sec, NPC phases to nearest floor tile (vanilla teleport fallback).

**3. NPCs wander into boss arena / follow player to events**
Mitigation: Militia/Watch hard leash: 60 tiles from assigned house. Summon Guard Post leash similar. Pets teleport back if >80 tiles from player during boss. Town NPCs will *refuse* (emote + shelter) if boss active within 100 tiles of town.

**4. Annoyance spam — bells, emotes, dialogue**
Mitigation: 1 bell ring per raid, emote cooldown 8 sec per NPC, dialogue hint max 1 per NPC per night. Global mute toggle for emotes. No screen shake, no sound spam (bell is one vanilla chime).

**5. Modded NPC/minion conflicts (100+ mods)**
Mitigation: Whitelist arch: we only fully control vanilla Town NPC types and vanilla minion IDs. Modded NPCs get Shelter + door discipline only if they use vanilla TownNPC frame and housing; if they have custom AI/combat, we skip them entirely and log once. Same for minions. Provide `RegisterFriendlyAIExclusion` API for pack makers. Test with Calamity/Fargo-scale packs assumed — performance budget: Town Sense updates 1/sec, spatial hash for enemies in town bounds only, no whole-map scans.

**6. Player irrelevance**
Mitigation: See DPS cap, town-only leash, information > damage. Playtest metric: remove player from night raid — town should survive a *probe* (small), lose to a *raid* (full). That is the intended fantasy.

**7. Building grief via shelter paths**
Mitigation: NPCs use vanilla platforms/doors only. No breaking, no platform placement, no closing player-wired doors (we check Wiring bent logic — if door is Logic-controlled, we leave it).

## 7. Cut List for v1 (Say No Now)

- NPCs building barricades, digging trenches, or moving player furniture.
- Assignable NPC schedules / player-written orders UI beyond Watch toggle.
- NPC shopping, crafting, or using player resources.
- Friendly permadeath, recruitment, leveling trees.
- Minion positional formations (wedge/wall) — steering bias only.
- New pets/traps/sentries as content; integrate existing first.

## 8. MVP Ship Order

1. Town Sense + Door Discipline/Shelter + stuck-teleport fix
2. Watch Post tile + Bell + 1 dialogue hint system
3. Summon Assist (vanilla minions only)
4. Militia capped + Safe House clustering (Hysteria gated)
5. Pet scout + sentry avoidance

If 1-3 aren't fun and stable with only vanilla, do not ship 4-5. Friendly AI lives or dies on not being annoying in a normal Tuesday night in Expert mode — if it passes that, adaptation will make it shine by Frenzy.
