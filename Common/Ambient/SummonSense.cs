using System;
using MoonlitNeighbors.Common.Config;
using MoonlitNeighbors.Common.NPCs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MoonlitNeighbors.Common.Ambient
{
	// Summon sense: minions that act like they are on your side.
	//
	// Audit finding (2026-12-14): enemy systems were ~3.6k lines,
	// friendly ~1k, summons exactly zero. Minions are projectiles,
	// not NPCs, so every GlobalNPC system passed them by. Vanilla
	// minion AI is famously dopey: they trail behind, pick the
	// nearest thing whether it matters or not, and wander off
	// after fights. This is the same steer-don't-drive doctrine
	// as the enemy side, pointed the other way:
	//
	//  - Threat priority: a hostile actually closing on the owner
	//    (or the town) outranks a random slime at max range. The
	//    owner's whip-marked target always wins; vanilla already
	//    handles that and we never fight it.
	//  - Intercept, not chase: bias toward where the target is
	//    going, capped well under minion cruise speed, so custom
	//    modded minion AI still owns the movement.
	//  - Guard return: no threat in leash range means drift back
	//    to a loose ring around the owner instead of idling
	//    wherever the last fight ended.
	//
	// Deliberately not here: damage, attack rate, sentries
	// (stationary by design; moving one would be grief), pets
	// (cosmetic). npc.target / ai[] are never touched either;
	// projectiles have no target field we may set, so "targeting"
	// here means only which valid hostile this minion leans
	// toward, never a forced retarget of vanilla or modded AI.
	//
	// Targeting mode (#126, SummonTargetMode in world config):
	// the owner's whip-marked target wins in every mode, as
	// before. After that, ThreatPriority (the default) is the
	// pre-#126 behaviour unchanged. Nearest picks what the
	// minion reaches soonest. LowestHealth picks the non-boss
	// enemy closest to dying (absolute life, then health
	// fraction, then distance to the owner). LightCarrier picks
	// a lit enemy (light on it at or over the carrier threshold,
	// the same reading mutual darkness uses) over one standing
	// in the dark, brightest first. NpcFocus picks a hostile
	// closing on a town NPC first, closest to one next. Modes only
	// reorder candidates inside the existing leash range; nothing
	// reaches farther than ThreatPriority already did.
	// Unknown modded minions get the same capped bias as vanilla
	// ones: a velocity nudge cannot break a custom AI that is
	// already steering, it just leans on it.
	public class SummonSense : GlobalProjectile
	{
		private const float LeashRange = 60f * 16f;    // threat scan around owner
		private const float OwnerThreatRange = 28f * 16f;
		private const float GuardRing = 5f * 16f;
		private const float BiasCap = 1.1f;            // px/tick, under cruise
		private const float ReturnCap = 0.7f;

		private static MoonlitNeighborsServerConfig _cachedConfig;
		private static MoonlitNeighborsServerConfig Config =>
			_cachedConfig ??= ModContent.GetInstance<MoonlitNeighborsServerConfig>();

		public override void PostAI(Projectile proj)
		{
			if (!proj.minion || proj.sentry || !proj.active)
				return;
			// Minions are owner-simulated; steering them on a
			// client that does not own them fights the owner.
			if (Main.netMode == NetmodeID.MultiplayerClient
				&& proj.owner != Main.myPlayer)
				return;
			if ((Main.GameUpdateCount + (uint)proj.whoAmI) % 6 != 0)
				return;
			var config = Config;
			if (config == null || !config.SummonSenseEnabled)
				return;
			if (proj.owner < 0 || proj.owner >= Main.maxPlayers)
				return;
			Player owner = Main.player[proj.owner];
			if (owner == null || !owner.active || owner.dead)
				return;

			NPC target = PickTarget(proj, owner);
			if (target != null)
			{
				// Intercept point: lead by target velocity over
				// roughly the closing time, clamped so a fast
				// target does not send minions to next week.
				Vector2 toTarget = target.Center - proj.Center;
				float dist = toTarget.Length();
				if (dist < 3f * 16f)
					return; // already on it; vanilla attack owns this
				float lead = MathHelper.Clamp(dist / 24f, 0f, 30f);
				Vector2 aim = target.Center + target.velocity * lead;
				Vector2 desired = aim - proj.Center;
				if (desired.LengthSquared() < 1f)
					return;
				desired.Normalize();
				// Only lean when the minion is not already
				// closing well; a minion doing its job is left
				// completely alone.
				float closing = Vector2.Dot(
					proj.velocity.SafeNormalize(Vector2.Zero), desired);
				if (closing > 0.85f && proj.velocity.Length() > 4f)
					return;
				proj.velocity += desired * BiasCap * 0.35f;
				CapSpeed(proj, Math.Max(proj.velocity.Length(), 10f));
				return;
			}

			// No threat: guard return. Loose ring slot from the
			// projectile index so a full summoner build spreads
			// around the owner instead of stacking on one point.
			float angle = (proj.whoAmI % 12) / 12f * MathHelper.TwoPi;
			Vector2 guard = owner.Center + new Vector2(
				(float)Math.Cos(angle), (float)Math.Sin(angle) * 0.6f) * GuardRing;
			Vector2 toGuard = guard - proj.Center;
			float guardDist = toGuard.Length();
			if (guardDist < 2.5f * 16f)
				return; // in position, idle is vanilla's business
			// Far minions teleport in vanilla; only nudge the
			// ones close enough that drifting reads as intent.
			if (guardDist > 45f * 16f)
				return;
			toGuard.Normalize();
			proj.velocity += toGuard * ReturnCap * 0.25f;
		}

		private static NPC PickTarget(Projectile proj, Player owner)
		{
			// Whip mark wins, always. If vanilla is already
			// sending minions there, our job is only the lean.
			int marked = owner.MinionAttackTargetNPC;
			if (marked >= 0 && marked < Main.maxNPCs)
			{
				NPC m = Main.npc[marked];
				if (m.active && !m.friendly && m.life > 0)
					return m;
			}

			// Invalid enum values (hand-edited config) fall back
			// to the default mode instead of picking nothing.
			SummonTargetMode mode = configMode;
			if (!Enum.IsDefined(typeof(SummonTargetMode), mode))
				mode = SummonTargetMode.ThreatPriority;
			bool lightMode = mode == SummonTargetMode.LightCarrier;
			bool npcMode = mode == SummonTargetMode.NpcFocus;
			SummonTargetCandidate best = null;
			SummonTargetCandidate bestKey = default;
			bool haveBest = false;
			float leashSq = LeashRange * LeashRange;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || npc.friendly || npc.townNPC
					|| npc.life <= 0 || npc.dontTakeDamage)
					continue;
				// Critters and harmless ambient life are not
				// threats; minions already ignore most, and
				// leaning toward a bunny is the opposite of sense.
				if (npc.damage <= 0 && !npc.boss)
					continue;
				float distOwnerSq = Vector2.DistanceSquared(npc.Center, owner.Center);
				if (distOwnerSq > leashSq)
					continue;
				Vector2 toOwner = owner.Center - npc.Center;
				float distOwner = (float)Math.Sqrt(distOwnerSq);
				bool closingOnOwner = false;
				if (distOwner > 1f && distOwner < OwnerThreatRange)
				{
					float toward = Vector2.Dot(
						npc.velocity, toOwner / distOwner);
					closingOnOwner = toward > 0.5f;
				}
				var cand = new SummonTargetCandidate
				{
					Npc = npc,
					DistOwnerSq = distOwnerSq,
					DistProjSq = Vector2.DistanceSquared(npc.Center, proj.Center),
					ClosingOnOwner = closingOnOwner,
					Boss = npc.boss,
					Life = npc.life,
					LifeFrac = npc.lifeMax > 0 ? npc.life / (float)npc.lifeMax : 1f,
					Light = lightMode ? Affinities.LightAt(npc.Center) : 0f,
					Lit = false,
				};
				cand.Lit = cand.Light >= LightCarrierThreshold;
				if (npcMode)
				{
					NearestTownNpcInfo(npc, out cand.NpcDistSq, out cand.ClosingOnNpc);
				}
				if (!haveBest || SummonTargeting.Before(cand, bestKey, mode))
				{
					best = cand;
					bestKey = cand;
					haveBest = true;
				}
			}
			return best?.Npc;
		}

		// Nearest active town NPC to a hostile, and whether the
		// hostile is moving toward that NPC. One scan per hostile
		// in NpcFocus mode only; town NPCs are few, and this runs
		// on the existing 6-tick stagger. Hostiles well outside
		// town range still get a large distance, never a miss.
		internal static void NearestTownNpcInfo(NPC hostile,
			out float distSq, out bool closing)
		{
			const float range = 40f * 16f;
			distSq = range * range;
			closing = false;
			Vector2 nearest = Vector2.Zero;
			bool found = false;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC town = Main.npc[i];
				if (!town.active || !town.townNPC || town.life <= 0)
					continue;
				float dSq = Vector2.DistanceSquared(town.Center, hostile.Center);
				if (dSq < distSq)
				{
					distSq = dSq;
					nearest = town.Center;
					found = true;
				}
			}
			if (!found)
				return;
			Vector2 toNpc = nearest - hostile.Center;
			float d = (float)Math.Sqrt(distSq);
			if (d > 1f)
			{
				float toward = Vector2.Dot(hostile.velocity, toNpc / d);
				closing = toward > 0.5f;
			}
		}

		private static void CapSpeed(Projectile proj, float cap)
		{
			float len = proj.velocity.Length();
			if (len > cap && len > 0.01f)
				proj.velocity *= cap / len;
		}
	}
}
