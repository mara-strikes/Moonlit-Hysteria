# Moonlit Hysteria - Copy Bible v1
**Seat 1: Voice / Copy Audit**

This is the rulebook for *every word the player sees.* Chat lines, config menus, Workshop page, all of it.

If a line could be pasted into a fortune cookie, a movie trailer, or a corporate patch note, it's wrong. Delete it.

---

### 0. The Core Problem We're Fixing

My previous drafts failed because they wrote like a narrator, not a person.

**Rejected:**
> Something was watching the town. It ran.
> Full moon. Clear. The night will be busy.

That's staccato AI aphorism. Short sentences trying to sound deep. No human talks like that in chat, especially not an NPC at 7:31 PM in Terraria.

**Target:**
> uh, something was just staring at the town from the trees?? it took off when i looked at it lol

Same information. One sounds like a person who actually saw it. The other sounds like a loading screen quote.

Exactness still wins for numbers/specs. Personality wins for everything else.

### 1. The Rules

**1. Write like chat, not copy.**
Lowercase energy in-game. Contractions always. Sentence fragments are fine if a person would say them. Run-ons are fine.

Do: `ok wait, they're doing that thing again where they all split up??`
Don't: `Warning: Enemies are now flanking.`

**2. One reaction, one fact. In that order.**
Humans react first, report second.

Bad: `A Blood Moon scout was detected near the western pylon.`
Good: `oh crap, blood moon scout by the west pylon — he saw us and dipped`

**3. Be specific or shut up.**
No "danger approaches." Name the thing, the place, the dumb detail.

Don't: `The adaptation system has adjusted to your playstyle.`
Do: `yeah they stopped lining up for your terrablade lol, they're spreading out now`

**4. Ban trailer voice.**
These words/phrases are auto-rejected: beware, ominous, fate, destiny, the night will, something stirs, darkness falls, tread carefully, prepare yourself, forces are gathering, victory is earned, the moon watches.

If it sounds good on a black t-shirt, rewrite it.

**5. NPCs are people, not UI tooltips.**
The Guide is anxious and overshares. Merchant is smug. Nurse is blunt. Demolitionist finds everything hilarious. They should not all share one voice.

**6. Don't overuse slang.**
`lol` / `lmao` once every ~15 lines max, or it becomes a gimmick. `uh`, `ok wait`, `hold on`, `oh crap`, `??` are our main tics. Funny comes from *what* they notice, not forcing memes.

**7. Never brick the player in text.**
Anti-masochism rule applies to copy too. We telegraph, joke, and warn. We do NOT shame a playstyle, mock their build, or say "you brought this on yourself." If they're adapting to your summons, be a friend warning you, not a DM laughing at you.

**8. Length limits (hard)**
- Chat warning: 1 line, <120 chars ideally. Terraria chat wraps ugly.
- Forecast: 2 lines max. It's a forecast, not an essay.
- Config tooltip: 2 short sentences. First one plain English, second one conversational.
- Nemesis taunt: 1 line. Death line: 1 line.

### 2. Do / Don't Cheat Sheet

| Don't (AI / corporate) | Do (person in chat) |
|---|---|
| Something was watching the town. It ran. | uh, something was just watching the town?? it bolted lol |
| Full moon. Clear. The night will be busy. | full moon tonight and it's clear out, so yeah... probably gonna get busy after dark |
| Scout detected. Prepare your defenses. | scout just spotted us by spawn, hide your npcs or whatever, he's gonna snitch |
| Enemies have adapted to your ranged playstyle. | ok they figured out you just snipe from the roof, watch the sides now |
| A truce has been offered. | wait they're... bringing gifts?? are we sure this is the same goblin army |
| You have angered the nemesis. | you pissed off their captain BIG time, he's gonna remember that face |
| Difficulty increased for challenge seekers. | want it spicier tonight? there's a slider for that, no shame either way |

### 3. Flagged Lines - Still Sounding AI

These are from early internal drafts. Keep this list in the repo so nobody re-adds them:

1.  **`The night will be busy.`** - Fortune cookie. Nobody forecasts like that.
2.  **`It ran.`** - Two-word fragments = fake tension. Real people say "it took off" / "it booked it".
3.  **`Something was watching the town.`** - Who? The nurse? The guide? Vague subject = narrator voice.
4.  **`Adaptation complete.`** - System voice. Players don't talk to systems.
5.  **`The Director has chosen you.`** - We have no "Director" character in-game. Banned term in player-facing text.
6.  **`Embrace the hysteria.`** - Workshop tagline candidate I rejected myself. Too try-hard.

Rule of thumb: if you can't imagine saying it out loud to a friend while playing, it fails.

---

### 4. The Actual Lines

Variables: `{npc}`, `{enemy}`, `{weaponType}`, `{place}`, `{time}`

#### A. Scout Warnings
*Race: Goblin Scout, Pirate Lookout, Blood Moon Eye-creeper thing that already exists, etc. No new enemies introduced here.*

Pool:
- `uh, a goblin scout just saw us by {place}?? he ran off to go tell everyone lol`
- `oh crap, scout at {place} — pretty sure he clocked your house, get ready`
- `hold on, did you see that? scout just peeked over the wall at {place} then dipped`
- `yeah so a scout definitely knows where we live now. thanks for that, {npc} just saw him`
- `scout spotted {npc} at {place} and bounced. that can't be good`

On fail / they got away clean:
- `ok the scout got away, so uh... announce louder next time i guess`
- `we missed him. he's definitely running his mouth right now`

#### B. Dusk Forecast
Sent at ~6:45 PM, from Guide or Nurse via town chat planet thing. Be useful, not poetic.

Clear / normal night:
- `full moon tonight, clear skies. probably a normal night, don't stay up too late yelling at zombies`
- `no moon really, clouds everywhere. quiet-ish night? don't jinx it by saying that out loud`

Blood Moon incoming:
- `uh it's a blood moon tonight?? yeah we're gonna get swarmed, maybe move the npcs inside`
- `blood moon + clear skies = we're screwed (politely). stock up on arrows lol`

Rainy / Windy / etc:
- `it's raining so hard the scout probably can't see us. silver lining i guess`
- `windy as hell tonight, your banners are gonna be horizontal. also things might hear us better?? idk`

After adaptation level is high:
- `they're bored of killing us the normal way. they've been switching it up lately, watch for weird stuff`

#### C. Raid Warnings
When a vanilla raid (Goblin Army, Pirate Invasion, Frost Moon, etc.) or our pressure escalation triggers.

- `ok wait, that's not just goblins messing around — that's the WHOLE goblin army outside {place}??`
- `pirates at the beach. again. the captain looks... way more pissed than usual this time`
- `oh crap oh crap, frost moon stuff AND regular mobs?? who invited both`
- `{npc} is yelling that there's a raid coming. he's usually right about this stuff unfortunately`
- `yeah they're stacking up outside town. like, a LOT of them. you might wanna come home lol`

Mid-raid commentary (rare, not spammy):
- `they're retreating a bit?? did we actually scare them??`
- `ok that wave was personal. what did you DO to them`

#### D. Adaptation Telegraphs
*This is sacred. We tell them exactly what changed, without punishing their playstyle. No "ranged players are OP lol" jokes at their expense.*

Enemy ignores summons / flanks summoner:
- `hey so they're not charging your summons anymore?? they're going around them now, watch your back`

Enemy spreads out vs AoE / Terrablade / etc:
- `they learned not to line up in a neat little row for you. rude tbh, that was your whole thing`

Enemy rushes healer / Nurse area:
- `uhhh they're beelining for the nurse's house now?? that's new and i hate it`

Enemy resists projectile type:
- `your arrows are just... bouncing?? ok they brought shields for that specifically, try something else for a sec`

Enemy retreats from a weapon type temporarily (pressure valve):
- `they're backing off your {weaponType} for a bit, total cowards lol. use that breather`

Armor adaptation:
- `they stopped swinging at your chestplate and went for the legs?? how do they know??`

IMPORTANT banned version: `Enemies have adapted to your playstyle and will now counter it.` — That's a system warning, not a friend.

#### E. Nemesis-Lite Leader Intros / Taunts / Death
*No new boss sprite. This is an existing enemy (Goblin Captain, Pirate Captain, Blood Moon Brute reskin in behavior) promoted by the systems mod and given a name/title on spawn.*

**Intro (first time he shows up, in chat + bestiary-ish popup):**
- `wait who's THAT goblin?? he's got a dumb hat and he keeps pointing at YOU`
- `oh no. pirate captain just docked and he is staring right at your house specifically`
- `the big one just walked in like he owns the place?? he's got your name on his list lol`

**Taunts (during fight, low frequency, enemy chat):**
- `you again?? you gonna run to your roof again or`
- `that trick doesn't work twice, just so you know`
- `nice house. shame if we— y'know. i'm just saying`
- `ok ow?? rude. noted.`

**On retreat / escape:**
- `yeah he just booked it lol. he'll be back though, he looked annoyed`
- `he's running. remember his face, the hat is hard to miss`

**On death:**
- `ok he's dead?? actually dead?? someone grab his dumb hat`
- `finallyyyy. tell {npc} we don't have to hide the good potions anymore`
- `wow you got him. he's gonna tell his friends about this one, if any are left`

His name gets remembered by faction memory. Next spawn line:
- `uh oh, hat guy is back. he remembers you. this is not gonna be a friendly chat`

#### F. Truce / Gift Messages
*For when faction memory goes positive: player helped them, didn't farm them, let a scout go, paid a bribe (existing gold), etc.*

- `wait they're... leaving gifts at the gate?? is this a trick`
- `{npc} says there's a truce offer from the goblins. actual gifts and everything, wild`
- `ok so the pirates wanna chill for a bit?? they left rum and a note that just says "sorry" lol`
- `truce offer: they back off tonight if you leave the east gate alone. fair??`

Accept / decline follow-ups:
- Accept: `deal's a deal i guess. enjoy your quiet night, don't get used to it`
- Decline: `ok you told them no. cool cool cool. they're gonna be normal about that i'm sure`

Gift received:
- `they left {item}??? the goblin who tried to kill you yesterday left you that??`
- `it's... actually good stuff. i'm suspicious but also thanks i guess`

#### G. NPC Hints
Generic townlines they can drop during day. Rotate so it's not one NPC lecturing.

**Guide (anxious oversharer):**
- `i had a dream they all charge from the left now. probably nothing. probably.`
- `you ever notice they attack different on full moons? just me? ok`
- `if a scout sees the town, we get... visitors. visitors with swords. just saying`

**Merchant (smug):**
- `buying extra rope. not asking why. you're spending a lot on rope lately though`
- `quiet nights are great for business. loud nights are also great if you're selling ammo lol`

**Nurse (blunt, anti-masochism ally):**
- `you look beat up. sit down. i'll patch you, they can wait outside`
- `healing spam won't save you if five of them grab you at once, jsyk`
- `take the truce if they offer it. free night off. don't be heroic about it`

**Demolitionist (chaotic, but not annoying):**
- `new strategy idea: blow up the scout BEFORE he snitches lol`
- `they're spreading out?? makes them harder to blow up. rude`

**Angler (kid logic):**
- `the fish are scared tonight. fish know stuff`

#### H. Config Labels / Tooltips
*Exact numbers in label. Conversational in tooltip. Player must know what slider does in 2 seconds.*

Format: `Label (unit, defaults) — tooltip`

- **Scout warning lead time (0-120s, default 45s)**
  Tooltip: `how much heads-up you get before a raid shows up for real. 0 turns this off, you're on your own lol`
- **Adaptation strength (0-100%, default 60%)**
  Tooltip: `how fast they switch tactics when you spam one weapon. lower = they forgive faster`
- **Nemesis memory (on/off, default on)**
  Tooltip: `lets the leader guy remember your face and tactics between nights. turn off if you want a fresh nightmare every time`
- **Faction grudges decay (0-100%, default 50%)**
  Tooltip: `how quickly they stop holding a grudge if you chill out. 100% = they forgive basically overnight`
- **Truce gifts (on/off, default on)**
  Tooltip: `if they like you enough they might bring stuff instead of swords. it's weird, it's nice`
- **Player pressure cap (1-10, default 6)**
  Tooltip: `our anti-bullshit limiter. we won't stack three raids at once unless you REALLY ask for it`
- **Chat line frequency (quiet / normal / chatty, default normal)**
  Tooltip: `how much the npcs talk over each other. quiet = only the important warnings`
- **First-night tutorial chat (on/off, default on)**
  Tooltip: `npcs explain the scout / forecast stuff the first two nights. turn off if you already know`

Advanced / danger zone label (must be honest):
- **Let it get stupid (0-100%, default 20%)**
  Tooltip: `for masochists mainly. cranks adaptation + raid overlap. we strongly do not recommend. your funeral lol`

#### I. Preset Names / Descriptions
*Presets are promises. Don't promise "hardcore" if we cap pressure.*

1.  **Chill Night**
    `for building and vibing. scouts warn you early, no surprise pile-ons, truce gifts are free candy basically`
2.  **Normal Trouble** *(default)*
    `the intended moonlit hysteria experience. they'll adapt, they'll hold grudges, but we'll warn you first`
3.  **Spicy (but fair)**
    `they adapt faster and remember you. still no cheap instant-kill stuff, just... you're gonna sweat a bit`
4.  **Chaos Gremlin**
    `everything chatty, scouts are sneaky, three factions might show up to argue with each other. bring potions`
5.  **Masochist Corner** *(locked behind warning)*
    `you asked for this. we capped it for your health but it's still gonna be dumb. good luck in there`

Banned preset names: `Nightmare`, `Inferno`, `True Moonlit` — we aren't Dark Souls, stop.

#### J. Onboarding - First Two Nights

**Night 1, ~6:30 PM (Guide):**
`ok quick heads up before night 1 gets weird — if a scout sees the town, more stuff shows up later. watch the trees by spawn`
`i'll try to yell about it if i see one. you're welcome in advance lol`

**Night 1, first scout escape spawn:**
`THERE — see him? goblin scout by the trees. chase him off or he's gonna go tell everyone where we live`
[If player kills him]: `nice, ok he's not snitching. we're good. probably.`
[If he escapes]: `he got away... so uh, expect company tomorrow night. sorry in advance`

**Night 1, first forecast:**
`that's the dusk forecast btw. i tell you the moon / weather thing so you can prep. very official system. trust me`

**Night 2, first adaptation telegraph:**
`see how they're not doing the dumb line thing anymore? yeah they learn. that's adaptation. i'll flag it when it happens so it's not a surprise`
`don't worry, they won't counter your whole build forever. they get bored and switch. we're not monsters lol`

**Night 2, context line from Nurse:**
`also if you leave a scout alone sometimes they bring gifts next night?? crazy but true. be nice-ish`

Goal: player learns 3 systems in 2 nights without a tutorial menu. If they turn tutorial chat off in config, they get silence. Their choice.

#### K. Workshop Page Pitch

Title stays: **Moonlit Hysteria**

Short description (Workshop preview text, in-character but still informative):

> your town has been too chill for too long.
>
> moonlit hysteria doesn't add new enemies or bosses (we're lazy like that, and also it would break everything with 100 other mods). instead it makes the vanilla guys way smarter about YOU.
>
> scouts actually scout now. if one sees your town, a raid is coming and we'll yell about it in chat like a real person.
>
> at dusk you get a forecast — blood moon? raining? probably quiet? — so you can actually prep instead of getting jumpscared.
>
> and they adapt. spam terrablade lines? they'll spread out. hide on a roof sniping? they'll come from the sides. summoner hiding behind minions? they'll go around. it's not a hard counter, they'll get bored eventually, but yeah, they'll notice.
>
> kill the same pirate captain a bunch and he'll remember your name (and your hat). be nice-ish / leave scouts alone / pay the toll sometimes and a faction might just... bring you gifts and chill for a night?? wild, i know.
>
> that's it. no 40 new bosses. just nights that feel less random and more like everyone's personally beefing with you.
>
> works with vanilla, works with calamity-scale modlists, scales with player count. presets from chill vibes to "why did i do this to myself."
>
> also the npcs will not shut up about it. you can turn that down in config.

Tags: `systems, ai, difficulty, multiplayer-friendly, vanilla-friendly`

---

### 5. Final QA Checklist for Any New Line

Before merging copy, ask:

1. Could a person say this out loud without laughing at how fake it sounds?
2. Does it say *who* is talking / reacting?
3. Does it tell me one concrete thing (where, who, what changed)?
4. Is there zero trailer voice?
5. Would `{npc}` actually say this, or does everyone sound the same?
6. Am I making fun of the player's playstyle? If yes, rewrite as a warning between friends.

If it fails 2+ times, it's AI copy. Rewrite it like you're texting your duo partner at midnight when a Blood Moon hits and your house is on fire.
