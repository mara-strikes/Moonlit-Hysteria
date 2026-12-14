using System;
using System.Collections.Generic;
using Hysteria.Common.Config;
using Hysteria.Common.Features;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Hysteria.Common.NPCs
{
	// How much brain this enemy is allowed to have. Appropriateness is
	// the whole point: a slime that kites you is wrong, a caster that
	// walks into your sword is also wrong. Tiers come from observed
	// traits (TraitClassifier), never from a hardcoded type list, and
	// unknown modded enemies are capped low: we do not know what they
	// are, so we do not hand them tactics.
	public enum Intelligence
	{
		Dumb,      // slimes, passive things, unknowns: vanilla, suicidal
		Instinct,  // bats, eyes, beasts: scatter, swarm, no planning
		Cunning,   // fighters, archers: spacing, flanking, damage reaction
		Tactician  // casters, humanoid leaders: bait, press, coordinate
	}

	public enum PanicMode
	{
		None,
		Flee,   // break and run
		Frenzy  // leader is dead, charge anyway
	}

	public static class Behaviour
	{
		public static Intelligence TierFor(NPC npc, EnemyTraits traits)
		{
			if (traits.Handling == Handling.Exempt ||
				traits.Attack == AttackStyle.Passive)
				return Intelligence.Dumb;

			// Unknown or ambient-only (unregistered modded, event,
			// segment): at most animal instinct, usually nothing.
			if (traits.Handling == Handling.AmbientOnly)
				return traits.Movement == MovementFamily.Fly
					? Intelligence.Instinct
					: Intelligence.Dumb;

			// Slime-family and tiny low-threat bodies stay dumb even
			// though we understand them. They throw themselves at you.
			// That is their job and it is funny.
			if (npc.aiStyle == 1 || traits.LifeMax < 40)
				return Intelligence.Dumb;

			if (traits.Attack == AttackStyle.Caster && traits.Humanoid)
				return Intelligence.Tactician;
			if (traits.Humanoid)
				return Intelligence.Cunning;
			if (traits.Attack == AttackStyle.Ranged ||
				traits.Attack == AttackStyle.Summoner)
				return Intelligence.Cunning;
			if (traits.Movement == MovementFamily.Fly ||
				traits.Movement == MovementFamily.Swim ||
				traits.Movement == MovementFamily.Burrow)
				return Intelligence.Instinct;
			// Big ground bodies with real stats get spacing sense.
			if (traits.LifeMax >= 300 && traits.Damage >= 30)
				return Intelligence.Cunning;
			return Intelligence.Instinct;
		}

		// What this faction does when its leader drops. Evil biomes
		// frenzy, organised ones break, wild things scatter. Trait
		// bends it per individual in the panic roll.
		public static PanicMode FactionPanic(Faction faction) => faction switch
		{
			Faction.Corruption => PanicMode.Frenzy,
			Faction.Crimson => PanicMode.Frenzy,
			Faction.Underworld => PanicMode.Frenzy,
			Faction.Hallow => PanicMode.Frenzy,
			Faction.Dungeon => PanicMode.Flee,
			Faction.Jungle => PanicMode.Flee,
			Faction.Snow => PanicMode.Flee,
			Faction.Desert => PanicMode.Flee,
			Faction.Ocean => PanicMode.Flee,
			_ => PanicMode.Flee
		};
	}

	// Shared, throttled observation. One scan builds the leader list,
	// per-player weapon/potion reads, ambient faction skirmishes, and
	// far-apart-player pressure. Nothing here runs per tick over all
	// NPCs: intervals are 15-180 ticks and candidate lists are capped,
	// because base game lags as is and we are not adding to it.
	public class BehaviourSystem : ModSystem
	{
		private const int MaxCandidates = 64;
		private const int MaxSkirmishPairs = 4;
		private const int MaxFarPressurePerPlayer = 2;

		private static readonly List<NPC> Leaders = new List<NPC>();
		private static readonly List<int> LeaderTypes = new List<int>();
		private static readonly DamageClass[] PlayerWeapon = new DamageClass[Main.maxPlayers];
		private static readonly int[] PlayerPotionTick = new int[Main.maxPlayers];
		private static readonly int[] PlayerHealTick = new int[Main.maxPlayers];
		private static readonly int[] PlayerLastLife = new int[Main.maxPlayers];
		private static readonly bool[] PlayerWasSick = new bool[Main.maxPlayers];

		private int leaderTimer;
		private int observeTimer;
		private int skirmishTimer;
		private int farTimer;

		public static IReadOnlyList<NPC> ActiveLeaders => Leaders;
		public static bool LeaderSlotValid(int i) =>
			i < Leaders.Count && i < LeaderTypes.Count &&
			Leaders[i] != null && Leaders[i].active &&
			Leaders[i].type == LeaderTypes[i] &&
			(Leaders[i].GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
			 Leaders[i].GetGlobalNPC<RaidNPC>().IsLeader);

		public static DamageClass WeaponOf(int playerIndex) =>
			playerIndex >= 0 && playerIndex < Main.maxPlayers
				? PlayerWeapon[playerIndex]
				: null;

		// Ticks since this player drank a healing potion (potion
		// sickness appeared), or int.MaxValue if never observed.
		// Smart enemies press during sickness: you cannot heal again.
		public static int TicksSincePotion(int playerIndex)
		{
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers ||
				PlayerPotionTick[playerIndex] == 0)
				return int.MaxValue;
			return (int)Main.GameUpdateCount - PlayerPotionTick[playerIndex];
		}

		public static int TicksSinceHeal(int playerIndex)
		{
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers ||
				PlayerHealTick[playerIndex] == 0)
				return int.MaxValue;
			return (int)Main.GameUpdateCount - PlayerHealTick[playerIndex];
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;

			if (++leaderTimer >= 30)
			{
				leaderTimer = 0;
				RefreshLeaders();
			}
			if (++observeTimer >= 15)
			{
				observeTimer = 0;
				ObservePlayers();
			}
			if (++skirmishTimer >= 150)
			{
				skirmishTimer = 0;
				AmbientSkirmishes();
			}
			if (++farTimer >= 180)
			{
				farTimer = 0;
				FarApartPressure();
			}
		}

		private static void RefreshLeaders()
		{
			Leaders.Clear();
			LeaderTypes.Clear();
			for (int i = 0; i < Main.maxNPCs && Leaders.Count < 16; i++)
			{
				NPC npc = Main.npc[i];
				if (npc == null || !npc.active || npc.boss || npc.friendly)
					continue;
				if (npc.GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
					npc.GetGlobalNPC<RaidNPC>().IsLeader)
				{
					Leaders.Add(npc);
					LeaderTypes.Add(npc.type);
				}
			}
		}

		private static void ObservePlayers()
		{
			int now = (int)Main.GameUpdateCount;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p == null || !p.active || p.dead)
					continue;
				Item held = p.HeldItem;
				if (held != null && !held.IsAir && held.damage > 0)
					PlayerWeapon[i] = held.DamageType;
				// Potion sickness appearing = they just drank. A big
				// life jump without sickness = some other heal.
				bool sick = p.HasBuff(BuffID.PotionSickness);
				if (sick && !PlayerWasSick[i])
					PlayerPotionTick[i] = now;
				PlayerWasSick[i] = sick;
				if (PlayerLastLife[i] > 0 && p.statLife - PlayerLastLife[i] >= 40)
					PlayerHealTick[i] = now;
				PlayerLastLife[i] = p.statLife;
			}
		}

		// Enemies stalking enemies. Two different factions that meet
		// away from any player circle each other instead of both
		// beelining for you. No damage is dealt by us: this is
		// theatre and positioning, never a farm or a grief. One
		// side gives up and drifts off after a while.
		private static void AmbientSkirmishes()
		{
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config == null || config.Level == HysteriaLevel.Calm)
				return;
			if (TraitClassifier.EventActive())
				return;

			var candidates = new List<NPC>(MaxCandidates);
			for (int i = 0; i < Main.maxNPCs && candidates.Count < MaxCandidates; i++)
			{
				NPC npc = Main.npc[i];
				if (!Usable(npc))
					continue;
				EnemyTraits traits = TraitClassifier.Classify(npc);
				if (traits.Handling != Handling.Steerable &&
					traits.Handling != Handling.MayFlee)
					continue;
				if (Behaviour.TierFor(npc, traits) == Intelligence.Dumb)
					continue;
				// Only where no player is being fought right now:
				// a skirmish next to a player reads as a bug.
				if (NearestPlayerDistance(npc.Center) < 700f)
					continue;
				candidates.Add(npc);
			}

			int pairs = 0;
			for (int a = 0; a < candidates.Count && pairs < MaxSkirmishPairs; a++)
			{
				for (int b = a + 1; b < candidates.Count && pairs < MaxSkirmishPairs; b++)
				{
					NPC x = candidates[a];
					NPC y = candidates[b];
					if (ModCallApi.FactionFor(x) == ModCallApi.FactionFor(y))
						continue;
					float dist = Vector2.Distance(x.Center, y.Center);
					if (dist < 200f || dist > 1100f)
						continue;
					// Stalk: hold a ring around each other, offset so
					// it reads as circling, not a staring contest.
					Vector2 offset = new Vector2(0f, -60f);
					SteerGlobalNPC.SetSteer(x, SteerMode.HoldRange,
						y.Center + offset, 0.18f, 150, 260f, SteerPriority.Ambient);
					SteerGlobalNPC.SetSteer(y, SteerMode.HoldRange,
						x.Center - offset, 0.18f, 150, 260f, SteerPriority.Ambient);
					pairs++;
					break;
				}
			}
		}

		// Async multiplayer fix. Raids are single-anchor (the town),
		// and raid target weights are distance-damped, so a player
		// across the map got no pressure at all while their friend
		// defended town. That stays true for the raid itself, on
		// purpose, but far-apart players now get local pressure:
		// existing ambient hostiles near them are steered in, capped
		// per player, no spawns, no raid budget spent. Idle/farming
		// and truce players are skipped, same as everywhere else.
		private static void FarApartPressure()
		{
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config == null || config.Level == HysteriaLevel.Calm)
				return;
			if (Main.dayTime && config.Level == HysteriaLevel.Stirring)
				return; // daytime stirring stays gentle
			// Never stack on a boss/event night: that player already
			// has a problem with a health bar.
			if (TraitClassifier.EventActive())
				return;
			for (int i = 0; i < Main.maxNPCs; i++)
				if (Main.npc[i].active && Main.npc[i].boss)
					return;

			Vector2 anchor = RaidSystem.TownAnchor();
			ThreatLedger ledger = ThreatLedger.Instance;

			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p == null || !p.active || p.dead)
					continue;
				if (Vector2.Distance(p.Center, anchor) < 2500f)
					continue; // near town: the raid already covers them
				if (MoraleSystem.IsPlayerIdle(i))
					continue;
				var hp = p.GetModPlayer<HysteriaPlayer>();
				if (hp.TargetWeight < 0.3f)
					continue; // low-pressure player asked for quiet

				int steered = 0;
				int nearby = 0;
				for (int n = 0; n < Main.maxNPCs && steered < MaxFarPressurePerPlayer; n++)
				{
					NPC npc = Main.npc[n];
					if (!Usable(npc))
						continue;
					float dist = Vector2.Distance(npc.Center, p.Center);
					if (dist > 1700f)
						continue;
					nearby++;
					if (dist < 500f)
						continue; // already on them, vanilla is handling it
					EnemyTraits traits = TraitClassifier.Classify(npc);
					// Only understood, steerable, non-dumb ambient
					// hostiles. Never raid/scout/leader/segment/
					// event/dumb diverted from their actual job.
					if (traits.Handling != Handling.Steerable &&
						traits.Handling != Handling.MayFlee)
						continue;
					if (traits.IsSegment || traits.IsEventEnemy)
						continue;
					if (Behaviour.TierFor(npc, traits) == Intelligence.Dumb)
						continue;
					if (npc.GetGlobalNPC<RaidNPC>().IsRaid ||
						npc.GetGlobalNPC<MoraleGlobalNPC>().IsScout ||
						npc.GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
						npc.GetGlobalNPC<MoraleGlobalNPC>().IsFleeing)
						continue;
					Faction faction = ModCallApi.FactionFor(npc);
					if (ledger != null && ledger.Of(faction).IsAtTruce(hp.PlayerKey))
						continue;
					float w = 0.22f * MathHelper.Clamp(hp.TargetWeight, 0.3f, 1.5f);
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						p.Center, w, 180, 0f, SteerPriority.Ambient);
					steered++;
				}
				_ = nearby; // counted for future tuning hooks
			}
		}

		internal static bool Usable(NPC npc)
		{
			if (npc == null || !npc.active || npc.boss || npc.friendly ||
				npc.townNPC || npc.life <= 0)
				return false;
			var raid = npc.GetGlobalNPC<RaidNPC>();
			if (raid.IsRaid && raid.Retreating)
				return false;
			return true;
		}

		internal static float NearestPlayerDistance(Vector2 center)
		{
			float best = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player p = Main.player[i];
				if (p == null || !p.active || p.dead)
					continue;
				float d = Vector2.Distance(center, p.Center);
				if (d < best)
					best = d;
			}
			return best;
		}
	}

	// Per-enemy behaviour. Decisions are staggered: each NPC thinks
	// every 20 ticks on its own offset, so a full screen of enemies
	// spreads its thinking across the second instead of spiking one
	// frame. All output is capped steering bias; npc.ai[] is never
	// written and vanilla/modded AI keeps the wheel.
	public class BehaviourGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		private const int ThinkInterval = 20;
		private const float LeaderRadius = 950f;

		private Intelligence tier = Intelligence.Dumb;
		private bool tierKnown;
		private int repositionUntilTick;
		private int repositionCooldownUntilTick;
		private int panicUntilTick;
		private PanicMode panic = PanicMode.None;
		private int lastAttacker = -1;
		private string lastAttackerKey = "";
		private int lastAttackerTick;
		private int tierTick;
		private float flankSign = 1f;

		public Intelligence Tier => tier;
		public PanicMode Panic =>
			(int)Main.GameUpdateCount < panicUntilTick ? panic : PanicMode.None;

		// Discipline read for other systems (morale): near a living
		// leader, flee chance should be multiplied by this. 1 = no
		// leader, 0.35 = leader right there. Morale does not read
		// this yet; cohesion steering below is live regardless.
		public float DisciplineFactor(NPC npc)
		{
			NPC leader = NearestLeader(npc);
			if (leader == null)
				return 1f;
			float dist = Vector2.Distance(npc.Center, leader.Center);
			return MathHelper.Lerp(0.35f, 1f,
				MathHelper.Clamp(dist / LeaderRadius, 0f, 1f));
		}

		public override void OnHitByItem(NPC npc, Player player, Item item,
			NPC.HitInfo hit, int damageDone)
		{
			ReactToDamage(npc, player.whoAmI, damageDone);
		}

		public override void OnHitByProjectile(NPC npc, Projectile projectile,
			NPC.HitInfo hit, int damageDone)
		{
			if (projectile.owner >= 0 && projectile.owner < Main.maxPlayers)
				ReactToDamage(npc, projectile.owner, damageDone);
		}

		// Dynamic behaviour on taking damage, by tier. Dumb: nothing,
		// it keeps walking into you. Instinct: a startled scatter.
		// Cunning/tactician: a burst of damage means reposition
		// sideways or out of the line, on a cooldown so it reads as
		// a decision, not jitter.
		private void ReactToDamage(NPC npc, int attacker, int damageDone)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			lastAttacker = attacker;
			lastAttackerTick = (int)Main.GameUpdateCount;
			lastAttackerKey = attacker >= 0 && attacker < Main.maxPlayers
				? Main.player[attacker]?.name ?? "" : "";
			EnsureTier(npc);
			int now = (int)Main.GameUpdateCount;
			if (now < repositionCooldownUntilTick || Panic != PanicMode.None)
				return;
			if (npc.GetGlobalNPC<MoraleGlobalNPC>().IsFleeing)
				return;

			float burst = npc.lifeMax > 0 ? damageDone / (float)npc.lifeMax : 0f;
			Player p = attacker >= 0 && attacker < Main.maxPlayers
				? Main.player[attacker]
				: null;
			if (p == null || !p.active)
				return;

			switch (tier)
			{
				case Intelligence.Dumb:
					return;
				case Intelligence.Instinct:
					if (burst < 0.10f)
						return;
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasAway,
						p.Center, 0.20f, 25, 0f, SteerPriority.High);
					repositionCooldownUntilTick = now + 90;
					break;
				default: // Cunning, Tactician
					if (burst < 0.06f)
						return;
					// Step off the line: perpendicular anchor, side
					// chosen per individual so a squad spreads
					// instead of shuffling in unison.
					Vector2 away = npc.Center - p.Center;
					if (away.LengthSquared() < 1f)
						away = new Vector2(npc.direction, 0f);
					away.Normalize();
					Vector2 side = new Vector2(-away.Y, away.X) * flankSign;
					Vector2 anchor = npc.Center + side * 220f + away * 90f;
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						anchor, SteerGlobalNPC.MaxWeight, 35, 0f, SteerPriority.High);
					repositionUntilTick = now + 35;
					repositionCooldownUntilTick = now + (tier == Intelligence.Tactician ? 100 : 140);
					break;
			}
		}

		// Leader death panic. One capped scan around the corpse;
		// same-faction or same-raid survivors roll flee vs frenzy.
		// Dumb things frenzy (nothing to lose, no plan), tacticians
		// break in order, everyone else follows faction nature with
		// randomness. Leaders themselves never panic.
		public override void OnKill(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			bool wasLeader = npc.GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
				npc.GetGlobalNPC<RaidNPC>().IsLeader;
			if (!wasLeader)
				return;

			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config != null && config.Level == HysteriaLevel.Calm)
				return;

			Faction faction = npc.GetGlobalNPC<RaidNPC>().IsRaid
				? npc.GetGlobalNPC<RaidNPC>().Faction
				: ModCallApi.FactionFor(npc);
			PanicMode factionMode = Behaviour.FactionPanic(faction);
			int now = (int)Main.GameUpdateCount;
			int affected = 0;

			for (int i = 0; i < Main.maxNPCs && affected < 24; i++)
			{
				NPC other = Main.npc[i];
				if (!BehaviourSystem.Usable(other) || other.whoAmI == npc.whoAmI)
					continue;
				if (Vector2.DistanceSquared(other.Center, npc.Center) >
					1000f * 1000f)
					continue;
				var otherRaid = other.GetGlobalNPC<RaidNPC>();
				bool sameSide = otherRaid.IsRaid
					? otherRaid.Faction == faction
					: !npc.GetGlobalNPC<RaidNPC>().IsRaid &&
					  ModCallApi.FactionFor(other) == faction;
				if (!sameSide)
					continue;
				if (other.GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
					otherRaid.IsLeader)
					continue;
				EnemyTraits otherTraits = TraitClassifier.Classify(other);
				if (otherTraits.Handling == Handling.Exempt ||
					otherTraits.Handling == Handling.AmbientOnly ||
					otherTraits.IsSegment || otherTraits.IsEventEnemy)
					continue;
				ThreatLedger ledger = ThreatLedger.Instance;
				if (ledger != null && other.target >= 0 &&
					other.target < Main.maxPlayers)
				{
					Player tp = Main.player[other.target];
					if (tp != null && tp.active &&
						ledger.Of(faction).IsAtTruce(tp.name))
						continue;
				}

				var behaviour = other.GetGlobalNPC<BehaviourGlobalNPC>();
				behaviour.EnsureTier(other);
				PanicMode mode = factionMode;
				if (behaviour.tier == Intelligence.Dumb)
					mode = PanicMode.Frenzy;
				else if (behaviour.tier == Intelligence.Tactician)
					mode = PanicMode.Flee;
				else if (Main.rand.NextFloat() < 0.30f)
					mode = mode == PanicMode.Flee ? PanicMode.Frenzy : PanicMode.Flee;

				behaviour.panic = mode;
				behaviour.panicUntilTick = now + 60 * (mode == PanicMode.Flee ? 6 : 8);
				affected++;
			}
		}

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			int now = (int)Main.GameUpdateCount;
			if ((now + npc.whoAmI) % ThinkInterval != 0)
				return;
			if (!BehaviourSystem.Usable(npc))
				return;

			var serverConfig = ModContent.GetInstance<HysteriaServerConfig>();
			if (serverConfig != null && serverConfig.Level == HysteriaLevel.Calm &&
				Panic == PanicMode.None)
				return;
			EnsureTier(npc);
			if (tier == Intelligence.Dumb && Panic == PanicMode.None)
				return; // dumb stays dumb, vanilla drives

			Player target = TargetPlayer(npc);
			if (target == null)
				return;
			if (MoraleSystem.IsPlayerIdle(target.whoAmI) &&
				!npc.GetGlobalNPC<RaidNPC>().IsRaid)
				return; // farm-friendly, same rule as morale
			// Personal pressure is real ambiently too: a low-pressure
			// player does not get stalked/adapted against.
			if (!npc.GetGlobalNPC<RaidNPC>().IsRaid &&
				target.GetModPlayer<HysteriaPlayer>().TargetWeight < 0.3f)
				return;

			EnemyTraits traits = TraitClassifier.Classify(npc);

			// Panic overrides tactics.
			if (Panic == PanicMode.Flee)
			{
				if (!traits.NeverFlees)
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasAway,
						target.Center, SteerGlobalNPC.MaxWeight, ThinkInterval + 5,
						0f, SteerPriority.Critical);
				return;
			}
			if (Panic == PanicMode.Frenzy)
			{
				SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
					target.Center, SteerGlobalNPC.MaxWeight, ThinkInterval + 5,
					0f, SteerPriority.Critical);
				return;
			}

			if (now < repositionUntilTick)
				return; // mid-reposition, let it finish
			if (npc.GetGlobalNPC<MoraleGlobalNPC>().IsFleeing)
				return;

			float dist = Vector2.Distance(npc.Center, target.Center);
			if (dist > 1500f)
				return; // not engaged, do not spend thought

			// Truce: this faction leaves this player alone ambiently.
			ThreatLedger ledger = ThreatLedger.Instance;
			Faction faction = npc.GetGlobalNPC<RaidNPC>().IsRaid
				? npc.GetGlobalNPC<RaidNPC>().Faction
				: ModCallApi.FactionFor(npc);
			if (ledger != null && !npc.GetGlobalNPC<RaidNPC>().IsRaid &&
				ledger.Of(faction).IsAtTruce(target.name))
				return;

			// Leader discipline: fall into line. Cohesion toward a
			// slot near the leader, and focus the leader's target.
			NPC leader = NearestLeader(npc);
			bool disciplined = leader != null && leader.whoAmI != npc.whoAmI;
			if (disciplined)
			{
				if (leader.target >= 0 && leader.target < Main.maxPlayers)
				{
					Player leaderTarget = Main.player[leader.target];
					if (leaderTarget != null && leaderTarget.active && !leaderTarget.dead)
						npc.target = leader.target;
				}
				float leaderDist = Vector2.Distance(npc.Center, leader.Center);
				if (leaderDist > 420f && dist > 500f)
				{
					// Regroup before engaging. Offset slot per
					// individual so the squad does not stack.
					Vector2 slot = leader.Center +
						new Vector2(flankSign * 90f, 0f);
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						slot, 0.24f, ThinkInterval + 5, 0f, SteerPriority.High);
					return;
				}
			}

			// Weapon/potion adaptation, smart tiers only. Ledger
			// composition knobs already adapt raid makeup between
			// nights; this is the in-fight read.
			if (tier >= Intelligence.Cunning)
			{
				if (AdaptToPlayer(npc, target, traits, dist, disciplined))
					return;
			}

			// Baseline spacing by attack style.
			if (traits.Attack == AttackStyle.Ranged ||
				traits.Attack == AttackStyle.Caster)
			{
				// Keep distance: spitters and casters do not hug.
				SteerGlobalNPC.SetSteer(npc, SteerMode.HoldRange,
					target.Center, 0.26f, ThinkInterval + 5,
					tier == Intelligence.Tactician ? 520f : 430f);
			}
			else if (tier >= Intelligence.Cunning && dist > 620f)
			{
				// Stalk: approach on a flank arc instead of the
				// straight line, tighter if the player is looking
				// the other way.
				bool playerFacingAway =
					Math.Sign(target.Center.X - npc.Center.X) != target.direction;
				Vector2 flank = target.Center +
					new Vector2(flankSign * (playerFacingAway ? 160f : 340f), -40f);
				SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
					flank, playerFacingAway ? 0.28f : 0.20f,
					ThinkInterval + 5);
			}
			else if (tier == Intelligence.Instinct && dist < 260f &&
				Main.rand.NextFloat() < 0.25f)
			{
				// Beasts dart in and out. Not planning, just nerves.
				SteerGlobalNPC.SetSteer(npc, SteerMode.BiasAway,
					target.Center, 0.16f, ThinkInterval + 5);
			}
		}

		// Returns true if it issued steering. Reads: what weapon
		// class the player is actually using, whether they just
		// drank (press, they cannot heal again), whether they are
		// low and have not drunk (tacticians bait the drink by
		// holding range, then press when it happens).
		private bool AdaptToPlayer(NPC npc, Player target,
			EnemyTraits traits, float dist, bool disciplined)
		{
			DamageClass weapon = BehaviourSystem.WeaponOf(target.whoAmI);
			int sincePotion = BehaviourSystem.TicksSincePotion(target.whoAmI);
			float hpFrac = target.statLifeMax2 > 0
				? target.statLife / (float)target.statLifeMax2
				: 1f;

			// They just drank: potion sickness means the next heal
			// is a minute away. Press now.
			if (sincePotion < 60 * 8 && dist > 180f)
			{
				SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
					target.Center, 0.30f, ThinkInterval + 5);
				return true;
			}

			// Low, has not drunk, tactician: hold off and bait it.
			// Cunning does not think this far ahead.
			if (tier == Intelligence.Tactician && hpFrac < 0.35f &&
				sincePotion > 60 * 60 && dist < 700f) // sickness is 60s
			{
				SteerGlobalNPC.SetSteer(npc, SteerMode.HoldRange,
					target.Center, 0.22f, ThinkInterval + 5, 560f);
				return true;
			}

			if (weapon == null)
				return false;

			if (weapon.CountsAsClass(DamageClass.Melee))
			{
				// Melee player: do not feed the sword. Ranged and
				// caster hold further out; melee enemies circle at
				// the edge instead of trading face-first, unless a
				// leader is holding them in line.
				if (traits.Attack == AttackStyle.Ranged ||
					traits.Attack == AttackStyle.Caster)
				{
					SteerGlobalNPC.SetSteer(npc, SteerMode.HoldRange,
						target.Center, 0.28f, ThinkInterval + 5, 600f);
					return true;
				}
				if (!disciplined && dist < 300f)
				{
					Vector2 circle = target.Center +
						new Vector2(flankSign * 330f, -30f);
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						circle, 0.22f, ThinkInterval + 5);
					return true;
				}
				return false;
			}

			if (weapon.CountsAsClass(DamageClass.Ranged) || weapon.CountsAsClass(DamageClass.Magic))
			{
				// Shooter/caster player: straight lines die. Close
				// on a zigzag flank, side flips occasionally so the
				// pattern cannot be memorised in one fight.
				if (Main.rand.NextFloat() < 0.08f)
					flankSign = -flankSign;
				if (dist > 240f)
				{
					Vector2 approach = target.Center +
						new Vector2(flankSign * Math.Min(dist * 0.45f, 380f), -60f);
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						approach, 0.28f, ThinkInterval + 5);
					return true;
				}
				return false;
			}

			if (weapon.CountsAsClass(DamageClass.Summon))
			{
				// Summoner: minions are not the problem, the player
				// is. Ignore the swarm, go for the source.
				if (dist > 200f)
				{
					SteerGlobalNPC.SetSteer(npc, SteerMode.BiasToward,
						target.Center, 0.26f, ThinkInterval + 5);
					return true;
				}
			}
			return false;
		}

		private void EnsureTier(NPC npc)
		{
			int now = (int)Main.GameUpdateCount;
			// Re-evaluate periodically: promotion, registration, and
			// instance flag flips must not freeze at first sight.
			if (tierKnown && now - tierTick < 300)
				return;
			tierKnown = true;
			tierTick = now;
			EnemyTraits traits = TraitClassifier.Classify(npc);
			tier = Behaviour.TierFor(npc, traits);
			flankSign = (npc.whoAmI % 2 == 0) ? 1f : -1f;
			// Leader floor, capped by appropriateness: a slime or
			// unknown promoted to leader does not gain tactics.
			bool leader = npc.GetGlobalNPC<MoraleGlobalNPC>().IsLeader ||
				npc.GetGlobalNPC<RaidNPC>().IsLeader;
			if (leader && tier < Intelligence.Cunning &&
				(traits.Handling == Handling.MayFlee ||
				 traits.Handling == Handling.Steerable) &&
				!traits.IsSegment && !traits.IsEventEnemy &&
				npc.aiStyle != 1 && traits.LifeMax >= 40)
				tier = Intelligence.Cunning;
		}

		private NPC NearestLeader(NPC npc)
		{
			NPC best = null;
			float bestDist = LeaderRadius * LeaderRadius;
			IReadOnlyList<NPC> leaders = BehaviourSystem.ActiveLeaders;
			Faction myFaction = npc.GetGlobalNPC<RaidNPC>().IsRaid
				? npc.GetGlobalNPC<RaidNPC>().Faction
				: ThreatLedger.FactionForNPC(npc);
			for (int i = 0; i < leaders.Count; i++)
			{
				if (!BehaviourSystem.LeaderSlotValid(i))
					continue; // stale / slot-reused leader
				NPC leader = leaders[i];
				if (leader.whoAmI == npc.whoAmI)
					continue;
				Faction leaderFaction = leader.GetGlobalNPC<RaidNPC>().IsRaid
					? leader.GetGlobalNPC<RaidNPC>().Faction
					: ThreatLedger.FactionForNPC(leader);
				if (leaderFaction != myFaction)
					continue; // no cross-faction cohesion
				float d = Vector2.DistanceSquared(npc.Center, leader.Center);
				if (d < bestDist)
				{
					bestDist = d;
					best = leader;
				}
			}
			return best;
		}

		private Player TargetPlayer(NPC npc)
		{
			if (lastAttacker >= 0 && lastAttacker < Main.maxPlayers &&
				(int)Main.GameUpdateCount - lastAttackerTick < 60 * 10)
			{
				Player attacker = Main.player[lastAttacker];
				if (attacker != null && attacker.active && !attacker.dead &&
					attacker.name == lastAttackerKey &&
					Vector2.Distance(npc.Center, attacker.Center) < 1600f)
					return attacker;
			}
			if (npc.target >= 0 && npc.target < Main.maxPlayers)
			{
				Player p = Main.player[npc.target];
				if (p != null && p.active && !p.dead)
					return p;
			}
			return null;
		}
	}
}
