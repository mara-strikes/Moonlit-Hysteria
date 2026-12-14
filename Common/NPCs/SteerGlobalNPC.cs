using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Hysteria.Common.NPCs
{
	public enum SteerPriority
	{
		Ambient = 0, // skirmish, far-pressure: first to be overwritten
		Normal = 1,  // behaviour spacing/stalking
		High = 2,    // raid cohesion, repositioning
		Critical = 3 // flee, panic, scout/leader retreat
	}

	public enum SteerMode
	{
		None,
		BiasToward, // drift toward a point (entry arc, regroup, scout path)
		BiasAway,   // drift away from a point (retreat, flee, scatter)
		HoldRange   // keep roughly this distance from a point (spitters)
	}

	// Steer, don't drive. We never replace enemy AI and never write
	// npc.ai[]. PostAI applies a capped velocity bias on top of whatever
	// the enemy's own AI (vanilla or modded) already decided. If the bias
	// and the AI disagree, the AI mostly wins; that is the point. This is
	// what lets Hysteria sit in a 100+ mod stack without fighting it.
	public class SteerGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		// Hard caps from the planning consensus. Do not raise casually:
		// w <= 0.35 of cruise speed as bias authority, speed stays near
		// the enemy's own cruise.
		public const float MaxWeight = 0.35f;
		private const float MaxAccelPerTick = 0.14f;

		private SteerMode mode = SteerMode.None;
		private Vector2 anchor;
		private float weight;
		private float holdDistance;
		private int expiryTick;
		private SteerPriority priority;
		private float cruiseSpeed; // observed, smoothed

		public bool IsSteering => mode != SteerMode.None;
		public SteerMode Mode => mode;

		// Director/morale entry point. Weight is clamped; duration in ticks.
		public static void SetSteer(NPC npc, SteerMode mode, Vector2 anchor,
			float weight, int durationTicks, float holdDistance = 0f,
			SteerPriority priority = SteerPriority.Normal)
		{
			if (npc == null || !npc.active)
				return;
			EnemyTraits traits = TraitClassifier.Classify(npc);
			if (traits.Handling == Handling.Exempt || traits.IsSegment ||
				traits.IsEventEnemy)
				return;
			var existing = npc.GetGlobalNPC<SteerGlobalNPC>();
			// A live higher-priority order (flee/panic/raid) is never
			// overwritten by ambient theatre.
			if (existing.mode != SteerMode.None &&
				(int)Main.GameUpdateCount < existing.expiryTick &&
				priority < existing.priority)
				return;
			// Unknown/ambient enemies only ever get the gentlest bias,
			// and never a flee order (morale enforces that too).
			float cap = traits.Handling == Handling.AmbientOnly ? 0.12f : MaxWeight;

			var steer = existing;
			steer.priority = priority;
			steer.mode = mode;
			steer.anchor = anchor;
			steer.weight = MathHelper.Clamp(weight, 0f, cap);
			steer.holdDistance = holdDistance;
			steer.expiryTick = (int)Main.GameUpdateCount + Math.Max(1, durationTicks);
		}

		public static void ClearSteer(NPC npc)
		{
			if (npc == null)
				return;
			var steer = npc.GetGlobalNPC<SteerGlobalNPC>();
			steer.mode = SteerMode.None;
			steer.priority = SteerPriority.Ambient;
		}

		public override void PostAI(NPC npc)
		{
			// Steering is authoritative. Clients see synced velocity.
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (mode == SteerMode.None)
				return;
			if ((int)Main.GameUpdateCount >= expiryTick || !npc.active)
			{
				mode = SteerMode.None;
				return;
			}

			EnemyTraits traits = TraitClassifier.Classify(npc);
			if (traits.Handling == Handling.Exempt)
			{
				mode = SteerMode.None;
				return;
			}

			// AFK farm friendly: ambient steering does not apply while
			// the nearest player is idle/stationary. Fleeing scouts and
			// leaders (BiasAway at high weight) are exempt from this;
			// morale only issues those in raid/probe contexts anyway.
			if (traits.Handling == Handling.AmbientOnly &&
				MoraleSystem.NearestPlayerIdle(npc.Center))
				return;

			// Track the enemy's own cruise speed so bias authority and
			// final speed stay proportional to what it already does.
			float speed = npc.velocity.Length();
			if (speed > 0.1f)
				cruiseSpeed = cruiseSpeed <= 0f
					? speed
					: MathHelper.Lerp(cruiseSpeed, Math.Max(cruiseSpeed * 0.995f, speed), 0.05f);
			float cruise = MathHelper.Clamp(cruiseSpeed, 1.5f, 9f);

			Vector2 toAnchor = anchor - npc.Center;
			float dist = toAnchor.Length();
			if (dist < 8f && mode == SteerMode.BiasToward)
			{
				mode = SteerMode.None;
				return;
			}
			Vector2 dir = dist > 0.01f ? toAnchor / dist : Vector2.Zero;

			Vector2 desired;
			switch (mode)
			{
				case SteerMode.BiasToward:
					desired = dir * cruise;
					break;
				case SteerMode.BiasAway:
					desired = -dir * cruise;
					break;
				case SteerMode.HoldRange:
					float err = dist - holdDistance;
					desired = dir * MathHelper.Clamp(err / 160f, -1f, 1f) * cruise;
					break;
				default:
					return;
			}

			// Capped bias: nudge velocity toward desired, never set it.
			Vector2 delta = (desired - npc.velocity) * weight * 0.10f;
			float maxDelta = MaxAccelPerTick * (0.35f + weight);
			if (delta.Length() > maxDelta)
				delta = Vector2.Normalize(delta) * maxDelta;
			npc.velocity += delta;

			// Speed cap near own cruise, horizontal only for ground
			// types and never truncating a fall, knockback, or dash:
			// if vanilla already had it moving faster than the cap
			// before our bias, that speed is vanilla's business.
			float cap = cruise * (mode == SteerMode.BiasAway ? 1.25f : 1.10f);
			if (traits.Movement == MovementFamily.Ground)
			{
				if (Math.Abs(npc.velocity.X) > cap &&
					Math.Abs(npc.velocity.X) <= cap + MaxAccelPerTick)
					npc.velocity.X = Math.Sign(npc.velocity.X) * cap;
			}
			else if (npc.velocity.Y >= -cap)
			{
				// Flyers/swimmers: cap total only when not in a
				// knockback/dash spike (pre-bias speed near cruise).
				float newSpeed = npc.velocity.Length();
				if (newSpeed > cap && newSpeed <= cap + MaxAccelPerTick * 2f)
					npc.velocity *= cap / newSpeed;
			}

			// Face travel direction for ground humanoids so fleeing
			// does not moonwalk. Direction only, never ai[].
			if (traits.Movement == MovementFamily.Ground && Math.Abs(npc.velocity.X) > 0.4f)
				npc.direction = npc.velocity.X > 0f ? 1 : -1;
		}
	}
}
