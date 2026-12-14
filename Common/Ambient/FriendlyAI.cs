using System;
using Hysteria.Common.Config;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Hysteria.Common.Ambient
{
	// Friendly AI lite: town NPCs who would rather not die.
	//
	// Steer, don't drive. Vanilla town NPC AI (housing, doors, weapons,
	// happiness) runs untouched; in PostAI we add a small capped velocity
	// bias so that during an alert NPCs drift toward shelter and cluster
	// indoors instead of wandering into the fight, keep a little spacing
	// so they do not stack on one tile, and badly hurt NPCs head home
	// harder. Town pets get the same shelter bias and nothing else.
	//
	// Deliberately not here: dialogue (restraint is the default voice;
	// behaviour carries it), door manipulation (vanilla owns doors and
	// other mods hook them), weapon/aim changes (vanilla town NPCs
	// already defend themselves), npc.ai[] writes, pathfinding.
	// If an NPC cannot reach shelter by walking, it stays and fights,
	// which is vanilla behaviour and fine.
	public class FriendlyAI : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		// Shelter bias caps, pixels/tick. Below vanilla walk speed so the
		// nudge reads as intent, not possession.
		private const float ShelterCap = 1.6f;
		private const float HurtShelterCap = 2.4f;
		private const float ShelterDeadzone = 3f * 16f; // close enough: stop pushing
		private const float SpacingRadius = 28f;

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!npc.townNPC || !npc.friendly)
				return;
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config != null && !config.FriendlyAIEnabled)
				return; // kill switch
			bool calm = config != null && config.Level == HysteriaLevel.Calm;

			// Stagger: town NPCs are few, but there is no reason to steer
			// every one of them every tick.
			if ((Main.GameUpdateCount + (uint)npc.whoAmI) % 10 != 0)
				return;

			bool hurt = npc.life < npc.lifeMax * 0.35f;
			// Calm: no ambient steering; only hurt NPCs head home.
			if (hurt || (!calm && TownLifeSystem.IsAlert))
				SteerToShelter(npc, hurt);

			if (!calm && TownLifeSystem.IsAlert)
				ApplySpacing(npc);
		}

		private static void SteerToShelter(NPC npc, bool hurt)
		{
			// Already indoors and not badly hurt: cluster, don't pace.
			// Damp horizontal drift so NPCs settle instead of milling
			// around the doorway.
			if (!hurt && TownLifeSystem.IsIndoors(npc)
				&& Vector2.Distance(npc.Center, TownLifeSystem.ShelterFor(npc)) < ShelterDeadzone * 2f)
			{
				npc.velocity.X *= 0.7f;
				return;
			}

			Vector2 shelter = TownLifeSystem.ShelterFor(npc);
			// Never steer unlimited distance or across floors/hazards:
			// far or vertically separated shelter is vanilla's problem.
			if (Vector2.Distance(shelter, npc.Center) > 80f * 16f)
				return;
			if (Math.Abs(shelter.Y - npc.Center.Y) > 20f * 16f)
				return;
			float dx = shelter.X - npc.Center.X;
			// Hazard ahead (lava / solid wall at body height): stop.
			int aheadX = (int)((npc.Center.X + Math.Sign(dx) * 20f) / 16f);
			int feetY = (int)((npc.Center.Y + npc.height / 2f - 4f) / 16f);
			if (aheadX >= 0 && aheadX < Main.maxTilesX &&
				feetY >= 0 && feetY < Main.maxTilesY)
			{
				Tile ahead = Main.tile[aheadX, feetY];
				if (ahead != null && ahead.LiquidAmount > 0 &&
					ahead.LiquidType == LiquidID.Lava)
					return;
			}
			if (Math.Abs(dx) < ShelterDeadzone && TownLifeSystem.IsIndoors(npc))
				return;

			float cap = hurt ? HurtShelterCap : ShelterCap;
			float targetX = MathHelper.Clamp(dx * 0.05f, -cap, cap);
			npc.velocity.X = MathHelper.Lerp(npc.velocity.X, targetX, 0.3f);
			if (Math.Abs(targetX) > 0.2f)
			{
				npc.direction = targetX > 0f ? 1 : -1;
				npc.spriteDirection = npc.direction;
			}
			// Y is vanilla's business: gravity, platforms, and stairs
			// already work. We never add vertical velocity to town NPCs.
		}

		private static void ApplySpacing(NPC npc)
		{
			// Pets and airborne NPCs are never spacing-pushed, and
			// nobody gets pushed off a platform/skybase edge.
			if (npc.type == NPCID.TownCat || npc.type == NPCID.TownDog ||
				npc.type == NPCID.TownBunny || !npc.collideY)
				return;
			// Gentle separation from the nearest other town NPC so a
			// sheltering crowd spreads across the room instead of
			// stacking into one sprite. Nearest only, capped, cheap.
			float bestDistSq = SpacingRadius * SpacingRadius;
			float pushX = 0f;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC other = Main.npc[i];
				if (other.whoAmI == npc.whoAmI || !other.active || !other.townNPC)
					continue;
				float dx = npc.Center.X - other.Center.X;
				float dy = npc.Center.Y - other.Center.Y;
				float distSq = dx * dx + dy * dy;
				if (distSq < bestDistSq && distSq > 0.01f)
				{
					bestDistSq = distSq;
					pushX = dx > 0f ? 0.35f : -0.35f;
				}
			}

			if (pushX != 0f)
			{
				int aheadX = (int)((npc.Center.X + Math.Sign(pushX) * 24f) / 16f);
				int belowY = (int)((npc.Center.Y + npc.height / 2f + 8f) / 16f);
				if (aheadX < 0 || aheadX >= Main.maxTilesX ||
					belowY < 0 || belowY >= Main.maxTilesY)
					return;
				Tile below = Main.tile[aheadX, belowY];
				if (below == null || !below.HasTile ||
					(!Main.tileSolid[below.TileType] &&
					 !Main.tileSolidTop[below.TileType]))
					return; // edge: no push
				npc.velocity.X = MathHelper.Clamp(npc.velocity.X + pushX, -2.6f, 2.6f);
			}
		}
	}
}
