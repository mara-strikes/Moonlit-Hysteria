using Microsoft.Xna.Framework;
using Terraria;

namespace Hysteria.Common.Systems
{
	public enum EntryArc
	{
		West,
		East,
		Above,
		Below
	}

	// Where the town is, as far as the director cares. We never judge
	// architecture: if town NPCs live somewhere, that somewhere is a town,
	// shoebox prisons and sky bases included. Block types are irrelevant.
	public static class TownAnchor
	{
		public static Vector2 AnchorWorld { get; private set; }
		public static bool HasTown { get; private set; }
		public static int HousedNpcCount { get; private set; }

		// Recompute from housed town NPCs. Cheap enough to call on a timer,
		// never per tick. Falls back to world spawn when nobody has moved in.
		public static void Refresh()
		{
			Vector2 sum = Vector2.Zero;
			int count = 0;

			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (!npc.active || !npc.townNPC || npc.homeless)
					continue;

				sum += new Vector2(npc.homeTileX * 16f, npc.homeTileY * 16f);
				count++;
			}

			HousedNpcCount = count;
			HasTown = count > 0;
			AnchorWorld = HasTown
				? sum / count
				: new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);
		}

		// Spawn point for a probe arriving from the given arc, relative to
		// the anchor rather than the building shape. Roughly 70 tiles out:
		// off-screen for most players, close enough to arrive promptly.
		public static Vector2 ArcSpawnPoint(EntryArc arc)
		{
			const float distance = 70f * 16f;
			switch (arc)
			{
				case EntryArc.East:
					return AnchorWorld + new Vector2(distance, -32f);
				case EntryArc.Above:
					return AnchorWorld + new Vector2(0f, -distance * 0.6f);
				case EntryArc.Below:
					return AnchorWorld + new Vector2(distance * 0.5f, distance * 0.4f);
				default:
					return AnchorWorld + new Vector2(-distance, -32f);
			}
		}
	}
}
