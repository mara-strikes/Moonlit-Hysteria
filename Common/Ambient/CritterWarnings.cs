using System;
using System.Collections.Generic;
using Hysteria.Common.Config;
using Hysteria.Common.Systems;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Hysteria.Common.Ambient
{
	// Critters as a warning language, not a simulation.
	//
	// Vanilla critters keep their vanilla AI. In PostAI we add a small,
	// capped velocity bias away from a cached threat point, so birds burst
	// up, bunnies freeze then bolt, and fireflies drop low before trouble
	// arrives. Ignoring them costs nothing; they are telegraphs only.
	//
	// Hard rules (SPEC.md, planning/round3/02-critter-behaviour.md):
	//  - Allowlist of vanilla critter types only. Unknown/modded critters
	//    are never touched, whatever their catchItem says.
	//  - Never write npc.ai[], never set npc.target, never teleport.
	//  - Stagger-ticked and capped per tick; threat scan is cached.
	//  - Server/singleplayer only: clients receive synced NPCs, so biasing
	//    on the client would just fight the server.
	//  - No text, no sounds. The behaviour is the message.
	public class CritterWarnings : GlobalNPC
	{
		// Per-entity state: which alert tier we last applied, so the freeze
		// reads as a deliberate stop instead of jitter.
		public override bool InstancePerEntity => true;

		private int _freezeTicks;

		private enum CritterClass
		{
			None,
			Ground,
			Flyer,
			Firefly, // flyer that drops low instead of bursting up
			Swimmer,
			Crawler
		}

		// Vanilla types only. Anything not listed here is left completely
		// alone, including modded critters that look identical.
		private static readonly Dictionary<int, CritterClass> Allowlist = new()
		{
			// Ground
			[NPCID.Bunny] = CritterClass.Ground,
			[NPCID.Squirrel] = CritterClass.Ground,
			[NPCID.Mouse] = CritterClass.Ground,
			[NPCID.Frog] = CritterClass.Ground,
			[NPCID.Duck] = CritterClass.Ground,
			[NPCID.Penguin] = CritterClass.Ground,
			[NPCID.Crab] = CritterClass.Ground,
			[NPCID.Grasshopper] = CritterClass.Ground,
			// Flyers
			[NPCID.Bird] = CritterClass.Flyer,
			[NPCID.BirdBlue] = CritterClass.Flyer,
			[NPCID.BirdRed] = CritterClass.Flyer,
			[NPCID.GoldBird] = CritterClass.Flyer,
			[NPCID.Butterfly] = CritterClass.Flyer,
			[NPCID.Owl] = CritterClass.Flyer,
			// Fireflies drop and dim instead of scattering upward.
			[NPCID.Firefly] = CritterClass.Firefly,
			[NPCID.LightningBug] = CritterClass.Firefly,
			// Swimmers
			[NPCID.Goldfish] = CritterClass.Swimmer,
			// Crawlers
			[NPCID.Worm] = CritterClass.Crawler,
			[NPCID.Snail] = CritterClass.Crawler,
			[NPCID.GlowingSnail] = CritterClass.Crawler,
		};

		// How many critters we may bias in one tick. With the stagger gate
		// below this is a backstop, not the main limiter.
		private const int MaxTouchedPerTick = 24;
		private static uint _budgetTick;
		private static int _touchedThisTick;

		private static bool TrySpendBudget()
		{
			if (_budgetTick != Main.GameUpdateCount)
			{
				_budgetTick = Main.GameUpdateCount;
				_touchedThisTick = 0;
			}
			return _touchedThisTick++ < MaxTouchedPerTick;
		}

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!Allowlist.TryGetValue(npc.type, out CritterClass cls))
				return;
			if (!ModContent.GetInstance<HysteriaServerConfig>().CritterWarningsEnabled)
				return;

			// Stagger: each critter is considered every 15 ticks, spread
			// across frames by whoAmI. Freeze countdown runs every tick so
			// the stop does not stutter.
			if (_freezeTicks > 0)
			{
				_freezeTicks--;
				npc.velocity.X *= 0.8f;
				return;
			}
			if ((Main.GameUpdateCount + (uint)npc.whoAmI) % 15 != 0)
				return;
			if (!TrySpendBudget())
				return;

			if (!ThreatCache.TrySample(npc.Center, out Vector2 awayFromThreat, out float strength))
				return; // calm: vanilla behaviour, zero touch

			// Alert tier: stop and face the threat. This freeze is the
			// tell players learn first.
			if (strength < 0.45f)
			{
				npc.direction = awayFromThreat.X > 0f ? -1 : 1;
				npc.spriteDirection = npc.direction;
				_freezeTicks = 20 + Main.rand.Next(20);
				npc.velocity.X *= 0.5f;
				return;
			}

			// Panic tier: capped flee bias. Horizontal for ground types
			// (vanilla hop AI owns Y), full 2D for flyers, down for
			// fireflies, sideways-and-down for swimmers in water.
			float cap = cls switch
			{
				CritterClass.Ground => 3.2f,
				CritterClass.Flyer => 4.0f,
				CritterClass.Firefly => 1.6f,
				CritterClass.Swimmer => 2.4f,
				CritterClass.Crawler => 0.8f,
				_ => 0f
			};
			float targetX = MathHelper.Clamp(awayFromThreat.X * cap * strength, -cap, cap);
			npc.velocity.X = MathHelper.Lerp(npc.velocity.X, targetX, 0.35f);
			if (targetX != 0f)
			{
				npc.direction = targetX > 0f ? 1 : -1;
				npc.spriteDirection = npc.direction;
			}

			switch (cls)
			{
				case CritterClass.Flyer when !npc.collideY:
					// Burst upward and away.
					npc.velocity.Y = MathHelper.Lerp(npc.velocity.Y, -2.2f * strength, 0.3f);
					break;
				case CritterClass.Firefly:
					// Drop toward the ground and go quiet.
					npc.velocity.Y = MathHelper.Lerp(npc.velocity.Y, 1.2f, 0.2f);
					break;
				case CritterClass.Swimmer when npc.wet:
					npc.velocity.Y = MathHelper.Lerp(npc.velocity.Y, 0.8f, 0.2f);
					break;
			}
		}
	}

	// Cached threat point, refreshed on a timer instead of per critter.
	// Sources: active bosses, invasions/events, blood moon / eclipse
	// (directionless skittishness), plus anything the director registers
	// through SetExternalThreat (probes/raids) without this file needing
	// to know the director exists.
	public class ThreatCache : ModSystem
	{
		private const float ThreatRadius = 75f * 16f; // 75 tiles
		private const int RefreshInterval = 30;        // ticks

		private static Vector2 _threatCenter;
		private static bool _hasThreat;
		private static bool _directionless; // blood moon / eclipse: no safe direction
		private static Vector2 _externalCenter;
		private static float _externalStrength;
		private static int _externalTicks;

		/// <summary>
		/// Director hook: register a probe/raid position critters should
		/// react to. Strength 0..1, lasts <paramref name="ticks"/> ticks.
		/// Safe to call every director tick; latest call wins.
		/// </summary>
		public static void SetExternalThreat(Vector2 center, float strength, int ticks)
		{
			_externalCenter = center;
			_externalStrength = MathHelper.Clamp(strength, 0f, 1f);
			_externalTicks = Math.Max(_externalTicks, ticks);
		}

		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (_externalTicks > 0)
				_externalTicks--;
			if (!PerfSystem.AmbientDue(RefreshInterval))
				return;

			_hasThreat = false;
			_directionless = Main.bloodMoon || Main.eclipse;

			// Bosses and invasion/event NPCs are the signal. Ordinary
			// wandering trash mobs deliberately do not count, or critters
			// would bolt all night and players would learn to ignore them.
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.friendly || npc.townNPC)
					continue;
				bool isThreat = npc.boss || Main.invasionType > 0;
				if (!isThreat)
					continue;
				_threatCenter = npc.Center;
				_hasThreat = true;
				break; // nearest-enough: first found is fine for a telegraph
			}

			if (!_hasThreat && _externalTicks > 0)
			{
				_threatCenter = _externalCenter;
				_hasThreat = true;
			}
		}

		/// <summary>
		/// Sample threat at a position. Returns false when calm.
		/// <paramref name="awayFromThreat"/> is a unit-ish direction to flee;
		/// <paramref name="strength"/> is 0..1, 1 at the threat itself.
		/// </summary>
		public static bool TrySample(Vector2 position, out Vector2 awayFromThreat, out float strength)
		{
			awayFromThreat = Vector2.Zero;
			strength = 0f;

			if (_hasThreat)
			{
				Vector2 delta = position - _threatCenter;
				float dist = delta.Length();
				if (dist >= ThreatRadius)
					return false;
				strength = 1f - dist / ThreatRadius;
				if (_externalTicks > 0)
					strength = Math.Max(strength, _externalStrength * strength);
				awayFromThreat = dist > 1f ? delta / dist : new Vector2(1f, 0f);
				return strength > 0.05f;
			}

			if (_directionless)
			{
				// No direction to run: low, constant skittishness. Fireflies
				// drop, ground critters freeze now and then. Strength stays
				// in the alert tier so nothing panics all night.
				strength = 0.3f;
				awayFromThreat = new Vector2(position.X % 2f < 1f ? 1f : -1f, 0f);
				return true;
			}

			return false;
		}

		public override void OnWorldUnload()
		{
			_hasThreat = false;
			_directionless = false;
			_externalTicks = 0;
		}
	}
}
