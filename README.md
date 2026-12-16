<div align="center">

<img src="icon_workshop.png" width="160" height="160" alt="A hooded visitor looks in on a cabin under a crescent moon" />

# Moonlit Neighbors

*A Terraria mod for tModLoader*

</div>

You’re halfway home when you spot something standing just beyond the reach of your torch.

Usually by now it would’ve jumped at you.

You take a few steps closer. It backs away. Your pockets are full of ore. You let it go.

**It got a good look at you.**

A watcher that gets away draws a little more attention to your town. You might go a few nights without giving it another thought. Then the forecast at dusk gives you a reason to check the doors.

> **Still in development.** There’s no public download yet. [Build from source](#building-from-source) · [Follow the playtests](https://github.com/mara-strikes/Moonlit-Neighbors/issues/66)

## Things worth trying after dark

**Leave a torch behind.** Down in a cave, put a torch near a pursuing enemy and slip back into the dark. With mutual darkness on, a lit enemy can have trouble seeing past its own light. A clever one may go looking for you where you were last standing.

**Watch the rest of the squad.** Bring down a raid leader and you might see the survivors scatter. Some factions charge instead. If the leader gets away, remember the name.

**Keep an eye on the rabbits.** Sometimes the first warning you get is a patch of grass suddenly empty of anything with ears.

Most slimes will still jump straight at you. They have a system.

## What we’re trying for 0.1.0

Imagine jumping over an archer’s first two shots. On the third, you keep your feet on the ground and watch the arrow sail over your head.

The fun part is getting to fool it.

That’s [one of the experiments](https://github.com/mara-strikes/Moonlit-Neighbors/issues/191) we’re planning for the first release. We also want to see what happens when [a charge misses](https://github.com/mara-strikes/Moonlit-Neighbors/issues/184), [a rabbit stops for a bite](https://github.com/mara-strikes/Moonlit-Neighbors/issues/165), or [your pet gets bored](https://github.com/mara-strikes/Moonlit-Neighbors/issues/163) while you spend ten minutes sorting chests.

## If it’s just the bats

In single-player, point at the offending bat and press **L** to inspect it. Or press **K** to browse creatures by name.

Choose **Session**, pick **Vanilla**, then **Apply**. That gives this kind of bat back to Terraria for the rest of the session. The rest of the cave carries on as before.

Use **World** to save an exception with that world. **Inherit** clears the rule at the selected level. Both keys are rebindable in Controls.

## Pick your first night

- **Stirring** is the default. Keep the dusk forecast on and watch for
  scouts as pressure builds. Raids can make combat harder.
- **Cozy Builder** sets the game master to Calm and disables probes. Choose
  it before building to avoid new raids. A raid already underway finishes.
  Critters still quietly turn to face nearby trouble on Calm.
- **Hold the Town** opts into tower defence, including temporary door
  barricades. Leave it off if you want doors left alone.

## A few things to know before you build

- A scout can bring trouble home. Factions remember grudges and truces across nights. Named raid leaders get 50% more health.
- Townsfolk take shelter during alerts. Temporary door barricades belong to the optional tower defence setting.
- In multiplayer the host controls world rules. Each player can tune personal pressure. Everyone still shares the same town.
- You’ll meet Terraria’s own creatures. There’s no extra boss to beat or new set of gear to collect.

<details>
<summary><strong>Playing with other mods</strong></summary>

Moonlit Neighbors gives ordinary enemies small steering cues alongside their own AI. Bosses keep their own routines. Unrecognized modded enemies get a conservative fallback. Mod authors can [register traits and factions or opt out](Common/Features/ModCallApi.cs).

If something moves strangely, include the creature name, your mod list and what changed when you switched that type to Vanilla in a [bug report](https://github.com/mara-strikes/Moonlit-Neighbors/issues/new).

</details>

<details>
<summary><strong>What’s been tested</strong></summary>

In a dedicated-server cave test, a zombie stayed about 680 pixels away in darkness. A torch beside the player drew it closer. A torch beside the zombie shortened its range.

An 11-mod test loaded Calamity, Thorium, Spirit, Fargo’s Souls and Mutant, Magic Storage, Boss Checklist and dependencies together. The rig spawned and classified 839 of 841 modded enemy types. It used progression flags to test raids at three stages.

Those runs leave real progression, multiplayer controls and human playtesting open. See the [shipping checklist](SHIPPING.md).

</details>

## Building from source

Target versions are Terraria 1.4.4.9 and tModLoader v2026.10.3.1.

1. In tModLoader, open **Workshop → Develop Mods** and open the Mod Sources folder.
2. Clone this repository there under its internal name.

   ```sh
   git clone https://github.com/mara-strikes/Moonlit-Neighbors.git MoonlitNeighbors
   ```

3. Return to **Develop Mods** and build **MoonlitNeighbors**. Enable it in the Mods menu and reload.

[![Static checks](https://img.shields.io/github/actions/workflow/status/mara-strikes/Moonlit-Neighbors/static-checks.yml?branch=main&style=flat-square)](https://github.com/mara-strikes/Moonlit-Neighbors/actions/workflows/static-checks.yml)
[![License](https://img.shields.io/github/license/mara-strikes/Moonlit-Neighbors?style=flat-square)](LICENSE)

[MIT license](LICENSE) · Built with AI assistance and human direction.
