# Seat 4 — Anti-Masochism Design
## Moonlit Hysteria / Internal: Hysteria

### The Job

Hysteria makes nights tense. It must never make them unfair, unreadable, or inescapable.

If a player loses, they should be able to say what beat them, what they could have done different, and what they will do next night. If they cannot say that, the system failed — not the player.

We are not building a bullet-hell mod. We are not punishing fast gear, good building, or long sessions. Vanilla enemies stay vanilla in damage and health. We steer how they arrive, group, press, and break off. That is the whole difficulty tool. Numbers stay out of it.

Bosses are exempt. No steering, no morale, no retreat tricks during boss fights. A boss is already a set piece.

### Hard Rules — No Exceptions

1. **No damage/health padding from Hysteria.** Not at Frenzy. Not at Hysteria. Not ever. If stacking 100 mods makes vanilla enemies weak, the fix is smarter entry and pressure, not bigger numbers.
2. **No spawns inside player housing, on top of players, or behind locked doors with no warning.** Steer existing spawns. Never invent a teleport ambush.
3. **No chain raids.** One pressure event finishes, lull starts. Always.
4. **No targeting one player to death in co-op.** Pressure spreads. A player who is down, dead, or freshly respawned is off the board for 60 seconds.
5. **Retreat must always work.** Enemies break, leaders fall, groups lose nerve. The player must have a real way to end a night early: kill the leader, hold the door, or survive the wave and let it bleed off.
6. **Building is rest.** Time spent placing blocks, wiring, farming, decorating, or standing in a lit house lowers pressure. Hysteria must never punish a builder for building.
7. **Every system can be turned off alone.** A player who hates night raids keeps adaptation. A player who hates adaptation keeps morale. No all-or-nothing.

Break one of these in review and the feature does not ship.

---

### Difficulty Philosophy: Behaviour, Not Numbers

Classic / Expert / Master already set the numbers. Hysteria sits beside them and changes conduct.

Good behaviour changes:

- Enemies arrive together instead of trickling in one by one.
- A group waits for its leader before pressing the door.
- Ranged enemies stop bunching on one side and spread to two entry points.
- A beaten group pulls back, regroups, tries once more — then breaks for the night if it fails twice.
- Fast enemies harass the flanks. Slow enemies hold the front. Someone watches the roof.
- A group that keeps losing people to a choke point stops feeding the choke point and tries the other side.

Bad behaviour changes — forbidden:

- Enemy speed hacks, aimbot tracking, or velocity snaps in PostAI.
- Steering through walls, exploiting spawn AI, or camping a player spawn point.
- Focus-fire a single target with no break.
- Fake morale: enemies that never retreat, or leaders that can never die.
- Steer that only works if you already know it is on.

Velocity bias in PostAI is capped low — a nudge, not a leash. If a player kites in a circle, they kite. If a player walls up, the group has to deal with a wall like vanilla enemies do. We do not solve their base for them.

**Test for any steer:** Can a vanilla player read it from 15 tiles away with sound on, first time, no tutorial? If not, cut it or telegraph it.

### Hysteria Level x Storyteller

Two separate dials. Level sets how much pressure exists. Storyteller sets what shape it takes.

**Hysteria Levels — global, opt-in pressure:**

| Level | What changes | What does not change |
| :--- | :--- | :--- |
| **Calm** | Director mostly keeps nights vanilla. Raids are rare, small, and announced early. Good for builders, first runs, and co-op with mixed skill. | Adaptation still learns, but slowly. Morale still works. |
| **Stirring** *(default)* | Normal nights. Regular raids on town when attention is high. Groups have leaders and nerve. | Still capped, still has lulls. A quiet night is normal. |
| **Frenzy** | Raids come more often and from two sides. Groups regroup once. Truce is harder to earn. | Still no stat padding. Still mandatory rest after a raid. |
| **Hysteria** | Constant low-level pressure. Leaders return with grudges. Groups try wider entries and fake pullbacks. | Still capped concurrent pressure events: 1. Still guarantees rest windows. Still per-player opt-out. |

Hysteria is not "harder numbers." Hysteria is "the night does not leave you alone as long." That is why rest rules below apply hardest at this level.

**Storytellers — pacing personalities:**

1.  **Steady — The Frontier Hand**
    The default. Fair spacing. A raid, then quiet building time, then maybe another raid late. Predictable build-up. Best first impression.
    *At high Hysteria:* Steady raids more often, but never overlaps events. Predictable pressure, still escapable.

2.  **Gentle — The Quiet Neighbor**
    Long lulls. Small groups. Leaders break early. Adaptation memory decays fast. Built for story playthroughs, builders, and players who want smarter nights without a fight every night.
    *At high Hysteria:* Gentle lets Calm/Hysteria conflict play out — Gentle tries to keep lulls, high Hysteria shortens them, but the minimum lull floor still holds. The player feels the tension between dials, not a broken promise.

3.  **Chaotic — The Wild Card**
    Uneven nights. Nothing, nothing, then two probes in short order — but never overlapping. A leader who charges early. A group that breaks fast or holds too long. Feints, but always telegraphed.
    *At high Hysteria:* Chaotic gets louder, not crueler. Variance goes up. Caps do not.

**Rule:** Storyteller changes timing and grouping. Level changes frequency and persistence. Neither changes enemy stats. Neither removes the lull floor.

Suggested defaults: Stirring + Steady. New players get the full system at honest strength, with room to breathe.

### Pacing and Rest

Pressure is a budget. Spend it, then refill quiet.

- **One active pressure event at a time per world.** A raid, a probe, or a nemesis return. Never two. Co-op does not multiply this; it spreads the one event across players.
- **Minimum lull after any raid:** 1 in-game night segment, or 4 real minutes of low activity — whichever the storyteller needs. Gentle: longer. Chaotic: shorter, but never zero. Hysteria level can shorten the *bonus* lull, never the floor.
- **Aftermath window:** 90 seconds after a raid breaks. No new group spawns. Survivors retreat visibly. This is looting, rebuilding, healing, checking on NPCs time. Protect it.
- **Attention decay:** Loud activity — explosions, boss gear, minion spam, high sell-value gear firing — raises attention. Quiet activity lowers it. Decay starts the moment a raid breaks. A player who stops making noise winds the night down. That is a choice they control.
- **Peaceful building is a pressure sink.** Placing blocks, hammering furniture, planting, wiring, fishing in town — all count as low attention. 60 seconds of steady building should visibly calm a Stirring night. Builders must feel this working, early.
- **Dawn is a real off-ramp.** Vanilla night ending ends Hysteria pressure. No "the raid continues at noon." If players survive to dawn, they won the night. Let them have it.
- **No punishment for a good clear.** Fast clear = faster lull and attention drop, not a bigger next wave. Rubber-banding good play teaches players to play badly on purpose. We will not do that.

If a playtest night runs longer than ~10 minutes of continuous fighting with no break, pacing is wrong regardless of who won.

### Fairness and Readability

Steering must be seen before it is felt.

**Telegraphs — two channels, always:**

1.  **Sound first.** A horn, a shout, a change in vanilla mob noise density. Use vanilla sounds where possible. The player should hear a group forming before they see it.
2.  **Shape second.** Leader steps forward and pauses. Group bunches, then spreads. Enemies stop trickling and arrive as a pack from a readable direction. Pullback is visible: they turn, they leave the door, they regroup at range.

No silent flank. No group that appears already spread on both sides with no approach. Entry side must be readable from the house for at least 3 seconds before contact.

**Targeting fairness:**

- Groups may threaten NPC housing during a raid, but steer never directs enemies to spawn-camp a bed, a nurse, or a respawn point.
- In co-op, pressure selects a *town*, not a single player to grief. If one player is geared to the teeth and another is in copper, capability proxy spreads attention toward the loud, capable player — and per-player handicap sliders can pull it back.
- A player who runs, recalls, or dies breaks their personal pressure thread. The group loses interest in a gone target. Chasing a recalling player across the map is forbidden.

**Morale clarity:**

- A leader takes more hits, stands out by position, and falls in a way the group reacts to — pause, shout, scatter. Not a UI bar. The player learns "kill the front one and they waver" by watching it happen once.
- Retreat is real and final for that group. A broken group does not re-form behind a hill and re-attack 20 seconds later at full nerve. Its memory of the loss feeds adaptation — different entry next night, not instant revenge.

### Recovery

Loss must cost time and a night's comfort, not progress.

- **Death in a raid:** normal Terraria death rules. No extra Hysteria penalty. Respawned player gets 60 seconds of "off the board" — groups do not target them, attention from them decays fast. Coming back should feel like rejoining, not re-entering a meat grinder.
- **House damage:** Vanilla enemies already damage doors and NPCs. Hysteria never steers enemies to grief-build for its own sake, and never removes the player's ability to patch up during Aftermath. If a house is breached, the group presses the breach — that is fair. It does not then orbit the spawn bed.
- **Bad night memory:** Adaptation learns composition/entry/timing. It must decay. wins fade. A trick that worked three nights ago should be less sharp by now, especially if the player changed rooms, moved the arena, or simply had quiet nights. Memory is a grudge with a half-life, not a permanent counter-strategy.
- **Truce lite:** A quiet stretch — low attention, no raid success, daylight building — earns a real truce window. During truce, probes stop, leaders do not return, nights go near-vanilla. The player earns rest by playing calm. That loop must be learnable in one night.
- **Nemesis-lite leaders:** A named leader who got away can return once, with a grudge. If the player kills them, that thread ends. No leader returns more than twice. No inherited super-leader who carries a grudge across a whole playthrough and ruins every night. Let go.

### Onboarding: The First Night Teaches Everything

Most players will judge Hysteria on Night 1. Design it like a lesson, not a test.

**Day 1, before dark (plain text, in-world prompts, no wall of UI):**

1.  "Night is when they test the town. Stay near your people and your light."
    Teaches: home base matters. No need to wander into the dark to find the system.
2.  When attention first rises: "Loud gear and loud fights draw a crowd. Quiet work calms it."
    Teaches: capability proxy and attention, in one line, before it bites.
3.  On first probe: show the pause. Leader holds, group forms. Text: "See them bunch up? That's a leader. Drop the leader and watch their nerve."
    Teaches: morale, by letting it happen.

**First night raid — fixed shape:**

- Small group. One entry side. One leader.
- Player can win it with Day 1 gear and a door, or lose the door and still survive to dawn.
- Guaranteed aftermath. Guaranteed dawn off-ramp.
- If the player hides underground all night: raid breaks at dawn, no bonus, no punishment text. Lesson lands next night when a probe finds the shaft. Teach, don't scold.

**First return:**

- If a leader escaped Night 1, they return Night 2 or 3 — same name, slightly different entry. Player recognizes them. Recognition is the reward.
- If the leader died, replacement is weaker-nerve, not stronger. Success should make tomorrow easier to read, not harder to survive.

No onboarding text longer than two lines. No pop-up explaining sliders. Config explains itself in the tModLoader menu for players who go looking.

### Opt-In Challenge vs. Imposed Stress

The group dial is the world dial. The personal dial is the player's own.

- **Global Hysteria level** is set by the host. It defaults to Stirring. Raising it is a deliberate act in ModConfig. Nobody wakes up at Hysteria because they crafted better gear.
- **Per-player handicap / pressure sliders** (client scope where tModLoader allows, server-checked in multiplayer) let a geared veteran take more heat and a struggling friend take less, in the same night. Capability proxy proposes; the player's own slider disposes. A player set to low pressure gets fewer probes aimed at them and faster personal decay. A player set to high pressure opted in — steer harder at them, and they asked for it.
- **Single-player players** can set their own pressure to zero effect without turning off noses for the whole system. Calm + Gentle + low personal pressure is a valid, supported way to play. It is not a fail state.
- **No hidden escalation.** Adaptation memory, attention, and capability proxy all show their hand in plain terms in config and in short status lines. If a player cannot find why nights got harder, we hid the dial. That is imposed stress. Cut it.

Test: a player who feels overwhelmed should find the fix in under a minute in ModConfig — storyteller to Gentle, level down one step, personal pressure down. If they have to read a wiki, we failed.

### Kill Switches — Per System

All switches live in built-in ModConfig. No custom UI. Client choices respected in single-player; server host sets world kill switches in multiplayer, per-player pressure remains personal.

| System | Switch | Default | What killing it means |
| :--- | :--- | :--- | :--- |
| Director pacing / raids & probes | `EnableNightRaids` | On | Nights go vanilla for spawns. Morale and adaptation may still run on vanilla spawns if enabled below. |
| Storyteller personality | `Storyteller` (Steady/Gentle/Chaotic) | Steady | Gentle is a setting, not a kill. There is no "off" — pick-off is the off switch above. |
| Adaptation memory | `EnableAdaptation` | On | Enemies never learn entry/composition. Every night approaches fresh. |
| Morale / leader / retreat | `EnableMorale` | On | No leaders, no nerve breaks, no retreat. Enemies fight to vanilla death. |
| Faction memory / grudges / nemesis-lite | `EnableFactionMemory` | On | No named returns, no truce lite. Nightly groups have no history. |
| Friendly AI + NPC town behaviour | `EnableFriendlySmarts` | On | Vanilla NPC/friendly behaviour. Hysteria affects hostile pressure only. |
| Capability proxy (sell-value cap) | `EnableCapabilityProxy` | On | Attention ignores gear value. Loud activity still counts if attention is on. |
| Attention from loud activity | `EnableAttention` | On | Loud gear/fights do not draw crowds. Director uses clock and storyteller only. |
| Peaceful-building pressure decay | `EnableBuildingCalm` | On | Building does not lower pressure. Attention only decays with time. |
| Global difficulty layer | `HysteriaLevel` (Calm/Stirring/Frenzy/Hysteria) | Stirring | Calm is the floor. There is no level below Calm — turn systems off above for a vanilla night. |
| Per-player pressure handicap | `PersonalPressure` (per player) | Neutral | Steer this player less / more. Host can clamp range on server. |

**Master switch:** If the whole stack fights Hysteria, one switch — `EnableHysteria` — turns the systems layer off entirely and hands the world back to vanilla. A systems mod that cannot be switched off is a hostage, not a layer.

Boss exemption has no switch. It is always on. We do not steer bosses.

### Warning Signs in Playtest — And the Fix

Watch behaviour, not surveys. Players will say "fine" while quietly avoiding night entirely.

| Warning sign | What it means | Fix |
| :--- | :--- | :--- |
| Players recall / bed-spawn camp / sit underground all night | Raids feel inescapable or unfair to fight head-on | Shorten raid, strengthen leader-kill morale break, guarantee dawn end. Check telegraph time and entry readability first. |
| Players destroy beds, move NPCs out, or abandon town to dodge raids | Town targeting feels like griefing, not a fight | Cap town pressure, strengthen truce lite, make building calm faster. Never steer to housing destruction on purpose. |
| Builders stop building at night / quit after Night 2 | Rest is not real; building is punished | Raise building decay rate, lengthen Gentle/Steady lulls, check that Aftermath is never cut short. |
| Veterans hang back and let geared players carry, new players die repeatedly in co-op | Pressure is stacking on the weakest | Enforce spread targeting, respawn grace, per-player pressure defaults. Capability proxy must pull heat *off* the weak player. |
| "I never know why they came from that side" / surprise deaths | Readability failure | Add approach pause, horn/shout cue, single-side first contact. Cut any steer that cannot be read at 15 tiles. |
| Players cheese with lava pits, teleporters, or AFK farms and call it solved | Steer is predictable in a boring way, not tactical | Adaptation should try a second entry/those counters — but only after success is boring twice. Do not add anti-cheese teleport spawns. Boring cheese is a pacing problem, not a crime. |
| Fast clear followed by immediate harder raid, players sandbag on purpose | Rubber-band punishment detected | Kill the escalation. Fast clear = longer lull, lower attention. Full stop. |
| Same leader kills a player 3 nights running, player wants to quit the world | Nemesis has no cap or no decay | Hard cap returns at 2. Memory decay up. Leader replacement nerve down after a kill. |
| Playtesters set everything to Calm/Gentle in minute five | Default did not teach; first night felt like a wall | Rebuild first night smaller. Default stays Stirring/Steady, but Night 1 raid shrinks until a cold player wins it without help. |
| Long sessions get meaner with no player action to explain it | Hidden escalation — capability or adaptation leaking | Audit decay rates. Quiet play must wind pressure down visibly within one night. Show the cause in a status line. |

**Playtest pass bar:** A cold player survives Night 1, can explain leader/morale and building-calm after Night 2 without being told, chooses to stay above ground on Night 3, and — if they lose a raid — rebuilds and tries again the next night instead of reloading or quitting.

If we miss that bar, we tune pacing and telegraphs before we touch a single steer value.

### Closing Position

Hysteria should feel like a night watch in a town that is learning your habits — not a gauntlet designed to wear you down. Give the player rest, give them tells, give them a way to end the fight, and give them the dials in plain sight. Then let the night be loud.

A player who controls their own pressure will turn it up themselves.
