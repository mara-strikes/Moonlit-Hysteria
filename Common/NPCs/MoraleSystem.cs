using System;
using Hysteria.Common.Config;
using Hysteria.Common.Features;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Hysteria.Common.NPCs
{
	// Morale and fleeing. Context decides everything:
	// - Bosses, event enemies, ambient grind, segments, critters, and
	//   unknown modded enemies NEVER flee. That is most of what a player
	//   kills in a night, and grind stays grind.
	// - Humanoid-ish known hostiles may panic when mauled; scouts and
	//   leaders (marked by the director) flee on purpose. That is the
	//   memory mechanic, and the chase is capped so it stays a moment,
	//   not a commute.
	// - AFK farms: a stationary/idle player suppresses ambient morale
	//   entirely. Farm-friendly is the default, not a setting to find.
	public class MoraleSystem : ModSystem
	{
		// Per-player idle tracking for farm detection.
		private static readonly Vector2[] LastPlayerPos = new Vector2[Main.maxPlayers];
		private static readonly int[] StillTicks = new int[Main.maxPlayers];
		private const int IdleThresholdTicks = 60 * 8; // 8 seconds still

		public override void PostUpdateEverything()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p == null || !p.active || p.dead)
				{
					StillTicks[i] = 0;
					continue;
				}
				// Moving, swinging, or grappling all count as present.
				bool active = Vector2.DistanceSquared(p.Center, LastPlayerPos[i]) > 4f
					|| p.itemAnimation > 0 || p.grappling[0] >= 0;
				StillTicks[i] = active ? 0 : StillTicks[i] + 1;
				LastPlayerPos[i] = p.Center;
			}
		}

		public static bool IsPlayerIdle(int playerIndex)
		{
			return playerIndex >= 0 && playerIndex < Main.maxPlayers &&
				StillTicks[playerIndex] >= IdleThresholdTicks;
		}

		public static bool NearestPlayerIdle(Vector2 center)
		{
			int best = -1;
			float bestDist = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p == null || !p.active || p.dead)
					continue;
				float d = Vector2.DistanceSquared(p.Center, center);
				if (d < bestDist)
				{
					bestDist = d;
					best = i;
				}
			}
			return best >= 0 && IsPlayerIdle(best);
		}

		// Era + level scaling for flee chance. Calm means calm: no fleeing
		// is snuck back in.
		public static float FleeChanceMultiplier()
		{
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			float level = config.Level switch
			{
				HysteriaLevel.Calm => 0f,
				HysteriaLevel.Stirring => 0.7f,
				HysteriaLevel.Frenzy => 1.0f,
				HysteriaLevel.Hysteria => 1.4f,
				_ => 0.7f
			};
			float era = !Main.hardMode ? 0.5f
				: NPC.downedMoonlord ? 1.25f
				: 1.0f;
			return level * era * Presets.Current.FleeChanceMultiplier;
		}
	}

	public class MoraleGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private const int ChaseCapTicks = 60 * 15; // fleeing ends after ~15s
		private const int FleeCooldownTicks = 60 * 20;

		private int recentDamage;       // damage taken in the last window
		private int recentDamageTick;   // when the window started
		private int allyDeathsNearby;   // may-flee allies killed near us
		private int allyDeathTick;
		private int fleeUntilTick;
		private int fleeCooldownUntilTick;
		private int lastAttacker = -1;  // player index, for flee direction
		private string lastAttackerKey = "";
		private int lastAttackerTick;
		private int rolledEpisode = -1; // one morale roll per wound episode

		// Director marks. Scouts/leaders are existing enemies given a job;
		// marking one is the only way an ambient-class enemy may flee.
		public bool IsScout { get; private set; }
		public bool IsLeader { get; private set; }
		public bool IsFleeing => (int)Main.GameUpdateCount < fleeUntilTick;

		public static void MarkScout(NPC npc) =>
			npc.GetGlobalNPC<MoraleGlobalNPC>().IsScout = true;

		public static void MarkLeader(NPC npc) =>
			npc.GetGlobalNPC<MoraleGlobalNPC>().IsLeader = true;

		// Director-ordered retreat (scout done watching, leader mauled).
		// Still respects the never-flee classes unless explicitly marked.
		public static void OrderRetreat(NPC npc, Vector2 awayFrom)
		{
			var morale = npc.GetGlobalNPC<MoraleGlobalNPC>();
			EnemyTraits traits = TraitClassifier.Classify(npc);
			bool marked = morale.IsScout || morale.IsLeader;
			if ((traits.Handling != Handling.MayFlee && !marked) ||
				traits.IsSegment || traits.IsEventEnemy || traits.IsBoss)
				return;
			if (MoraleSystem.FleeChanceMultiplier() <= 0f)
				return; // Calm means calm, marked or not
			morale.StartFleeing(npc, awayFrom);
		}

		public override void OnHitByItem(NPC npc, Player player, Item item,
			NPC.HitInfo hit, int damageDone)
		{
			RecordDamage(npc, player.whoAmI, damageDone);
		}

		public override void OnHitByProjectile(NPC npc, Projectile projectile,
			NPC.HitInfo hit, int damageDone)
		{
			if (projectile.owner >= 0 && projectile.owner < Main.maxPlayers)
				RecordDamage(npc, projectile.owner, damageDone);
		}

		private void RecordDamage(NPC npc, int attacker, int damageDone)
		{
			int now = (int)Main.GameUpdateCount;
			if (now - recentDamageTick > 60 * 6)
			{
				recentDamage = 0;
				recentDamageTick = now;
			}
			recentDamage += damageDone;
			lastAttacker = attacker;
			lastAttackerTick = now;
			lastAttackerKey = attacker >= 0 && attacker < Main.maxPlayers
				? Main.player[attacker]?.name ?? "" : "";
		}

		public override void OnKill(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			EnemyTraits traits = TraitClassifier.Classify(npc);
			if (traits.Handling != Handling.MayFlee)
				return;
			// Squad mauling: nearby may-flee survivors notice.
			int now = (int)Main.GameUpdateCount;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC other = Main.npc[i];
				if (!other.active || other.whoAmI == npc.whoAmI)
					continue;
				if (Vector2.DistanceSquared(other.Center, npc.Center) > 800f * 800f)
					continue;
				EnemyTraits otherTraits = TraitClassifier.Classify(other);
				var morale = other.GetGlobalNPC<MoraleGlobalNPC>();
				if (otherTraits.Handling != Handling.MayFlee &&
					!morale.IsScout && !morale.IsLeader)
					continue;
				if (ThreatLedger.FactionForNPC(other) !=
					ThreatLedger.FactionForNPC(npc))
					continue;
				if (now - morale.allyDeathTick > 60 * 8)
				{
					morale.allyDeathsNearby = 0;
					morale.allyDeathTick = now;
				}
				morale.allyDeathsNearby++;
			}
		}

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			int now = (int)Main.GameUpdateCount;

			// Expiry first: IsFleeing is already false at the cap, so
			// checking it first made cooldown unreachable and flee
			// could re-trigger forever.
			if (fleeUntilTick != 0 && now >= fleeUntilTick)
			{
				fleeUntilTick = 0;
				SteerGlobalNPC.ClearSteer(npc);
				fleeCooldownUntilTick = now + FleeCooldownTicks;
				allyDeathsNearby = 0;
				recentDamage = 0;
				return;
			}
			if (IsFleeing)
			{
				Vector2 threat = ThreatPosition(npc);
				SteerGlobalNPC.SetSteer(npc, SteerMode.BiasAway, threat,
					SteerGlobalNPC.MaxWeight, 30, 0f, SteerPriority.Critical);
				return;
			}

			// Staggered morale checks: cheap, invisible.
			if ((now + npc.whoAmI) % 30 != 0)
				return;

			// Ally deaths and burst damage decay; neither is a
			// permanent flee licence.
			if (now - allyDeathTick > 60 * 8)
				allyDeathsNearby = 0;
			if (now - recentDamageTick > 60 * 6)
				recentDamage = 0;

			EnemyTraits traits = TraitClassifier.Classify(npc);
			bool marked = IsScout || IsLeader;
			// Steerable is not MayFlee: slimes/bats/eyes never flee.
			if ((traits.Handling != Handling.MayFlee && !marked) ||
				traits.IsSegment || traits.IsEventEnemy || traits.IsBoss)
				return;
			if (now < fleeCooldownUntilTick)
				return;

			float mult = MoraleSystem.FleeChanceMultiplier();
			if (mult <= 0f)
				return; // Calm: no marked bypass

			// AFK farm friendly: ambient morale is suppressed near an
			// idle player. Marked scouts/leaders are raid context, not
			// farm context, and the director does not send them to farms.
			if (!marked && MoraleSystem.NearestPlayerIdle(npc.Center))
				return;

			// Event backstop: during invasions/blood moon/eclipse,
			// unmarked enemies never flee even if classification missed.
			if (Main.invasionType > 0 || Main.bloodMoon || Main.eclipse ||
				Main.pumpkinMoon || Main.snowMoon)
				return;

			float hpFrac = npc.lifeMax > 0 ? (float)npc.life / npc.lifeMax : 1f;

			// Wounded tiers: hobbled, still fighting. Speed is nudged
			// via steering authority, not by rewriting stats.
			if (hpFrac > 0.5f && allyDeathsNearby < 2)
				rolledEpisode = -1; // recovered: next mauling is new
			if (hpFrac > 0.25f && allyDeathsNearby < 3 &&
				!(IsScout && hpFrac < 0.60f) && !(IsLeader && hpFrac < 0.35f))
				return;

			float chance = 0f;
			if (hpFrac < 0.25f)
				chance = 0.20f;
			if (allyDeathsNearby >= 3)
				chance += 0.25f; // squad breaks
			else if (allyDeathsNearby == 2)
				chance += 0.10f;
			if (IsLeader && hpFrac < 0.35f)
				chance += 0.35f; // leaders live to hold grudges
			if (IsScout && hpFrac < 0.60f)
				chance += 0.50f; // scouts run; that is the job

			if (npc.lifeMax > 0 && recentDamage > npc.lifeMax * 0.25f)
				chance += 0.15f; // just got mauled, not just wounded
			chance *= mult;
			if (chance <= 0f)
				return;

			// One roll per episode, not every 30 ticks compounding
			// to certainty. A worse episode (more ally deaths, or
			// crossing into critical HP) earns a fresh roll.
			int episode = allyDeathsNearby * 10 + (hpFrac < 0.15f ? 2 : hpFrac < 0.25f ? 1 : 0);
			if (episode == rolledEpisode)
				return;
			rolledEpisode = episode;
			if (Main.rand.NextFloat() < Math.Min(chance, 0.85f))
				StartFleeing(npc, ThreatPosition(npc));
		}

		private Vector2 ThreatPosition(NPC npc)
		{
			if (lastAttacker >= 0 && lastAttacker < Main.maxPlayers &&
				(int)Main.GameUpdateCount - lastAttackerTick < 60 * 10)
			{
				Player p = Main.player[lastAttacker];
				if (p != null && p.active && !p.dead && p.name == lastAttackerKey)
					return p.Center;
			}
			int target = npc.target;
			if (target >= 0 && target < Main.maxPlayers)
			{
				Player p = Main.player[target];
				if (p != null && p.active)
					return p.Center;
			}
			return npc.Center + new Vector2(-npc.direction * 200f, 0f);
		}

		private void StartFleeing(NPC npc, Vector2 awayFrom)
		{
			int now = (int)Main.GameUpdateCount;
			fleeUntilTick = now + ChaseCapTicks;
			SteerGlobalNPC.SetSteer(npc, SteerMode.BiasAway, awayFrom,
				SteerGlobalNPC.MaxWeight, ChaseCapTicks, 0f, SteerPriority.Critical);
			npc.netUpdate = true;
		}
	}
}
