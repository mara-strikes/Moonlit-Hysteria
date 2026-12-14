using System;
using System.Collections.Generic;
using Hysteria.Common.Ambient;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Hysteria.Common.Features
{
	// Tower defence layer (SPEC v0.9). Defence is delay and shaping,
	// never immunity and never grief: walls, doors, traps, lava, and
	// wiring slow and channel squads, and detected defence investment
	// is respected by the director instead of punished. Building well
	// is a strategy, not a loophole.
	//
	// What runs on every preset (ambient, builder protection):
	//   - Defence rating scan near the town anchor, throttled and
	//     block-agnostic. Any solid tile counts, any wall counts,
	//     modded blocks we do not recognise are neutral, never a
	//     penalty. Nonsense layouts are towns too.
	//   - BudgetMultiplier / PayoutMultiplier hooks for RaidSystem.
	//     RaidSystem does not read them yet (flagged for integration);
	//     the payout bonus is also self-applied here when a raid ends,
	//     so a defended town sees the reward either way.
	//
	// What only runs on the Hold the Town preset (opt-in active play):
	//   - Alarm/ward beacons: lit campfires and lanterns near town.
	//     No new item, no new tile. During a raid they raise the
	//     town alert, scatter critters early, and slow raiders who
	//     push through their light. Delay, not damage.
	//   - Barricaded doors: open doors near town are closed when a
	//     raid starts and reopened when it ends. Nothing is placed,
	//     nothing is destroyed, and doors the player closes themselves
	//     are left exactly as they left them.
	//   - Mid-raid tribute: drop coins near town during a raid and
	//     the raiders take them and leave. Paid through
	//     ThreatLedger.OfferTribute, so it also buys standing.
	public class DefenceSystem : ModSystem
	{
		private int tickTimer;
		private int scanTimer;
		private bool raidWasActive;
		private bool boughtOff;
		private struct BarricadedDoor
		{
			public Point Origin;
			// Exact original TileFrameX/Y for all six open-door
			// cells, row-major (x-major). Style and swing direction
			// live in these frames; reconstructing them from zero
			// loses both.
			public short[] FrameX;
			public short[] FrameY;
			public short ClosedFrameX;
		}
		private readonly List<BarricadedDoor> barricadedDoors = new List<BarricadedDoor>();
		private readonly List<Point> beacons = new List<Point>();

		// Scan box around the anchor, in tiles. Generous, because
		// sky bases and shoebox towers are towns too.
		private const int ScanRadiusX = 60;
		private const int ScanRadiusY = 40;
		private const int ScanIntervalTicks = 300; // 5 seconds
		private const float BeaconSlowRadiusPixels = 18f * 16f;
		private const float TributeRadiusPixels = 60f * 16f;

		// 0 = open field, 1 = layered fortress. Log-scaled so the
		// first wall matters most and a solid brick cube does not
		// max the rating by volume alone.
		public static float DefenceRating { get; private set; }

		// Hooks for RaidSystem integration. Defence respected:
		// up to 25% smaller budgets, up to 50% better payout.
		// Never zero budget: no layout escapes trouble.
		public static float BudgetMultiplier => 1f - 0.25f * DefenceRating;
		public static float PayoutMultiplier => 1f + 0.5f * DefenceRating;

		public static bool TowerDefenceActive =>
			Presets.Current.TowerDefenceEnabled;

		public override void ClearWorld()
		{
			DefenceRating = 0f;
			raidWasActive = false;
			boughtOff = false;
			barricadedDoors.Clear();
			beacons.Clear();
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (++tickTimer < 30)
				return;
			tickTimer = 0;

			Vector2 anchor = RaidSystem.TownAnchor();

			scanTimer += 30;
			if (scanTimer >= ScanIntervalTicks)
			{
				scanTimer = 0;
				ScanDefence(anchor);
			}

			bool raidActive = AnyRaidNpc();
			if (raidActive && !raidWasActive)
				OnRaidStart(anchor);
			if (!raidActive && raidWasActive)
				OnRaidEnd(anchor);
			raidWasActive = raidActive;

			if (!raidActive || !TowerDefenceActive)
				return;

			BeaconField(anchor);
			if (!boughtOff)
				MaybeMidRaidTribute(anchor);
			else
				KeepRetreating();
		}

		// ---- defence scan -------------------------------------------

		private void ScanDefence(Vector2 anchor)
		{
			int cx = (int)(anchor.X / 16f);
			int cy = (int)(anchor.Y / 16f);
			int solid = 0, walls = 0, doors = 0, traps = 0;
			int wiring = 0, lava = 0, lights = 0;
			beacons.Clear();

			for (int x = cx - ScanRadiusX; x <= cx + ScanRadiusX; x++)
			{
				if (x < 0 || x >= Main.maxTilesX)
					continue;
				for (int y = cy - ScanRadiusY; y <= cy + ScanRadiusY; y++)
				{
					if (y < 0 || y >= Main.maxTilesY)
						continue;
					Tile tile = Main.tile[x, y];
					if (tile == null)
						continue;

					if (tile.HasTile)
					{
						// Block-agnostic: solid is solid, whatever
						// mod it came from.
						if (Main.tileSolid[tile.TileType])
							solid++;
						if (tile.TileType == TileID.ClosedDoor
							|| tile.TileType == TileID.OpenDoor)
							doors++;
						else if (tile.TileType == TileID.Traps
							|| tile.TileType == TileID.PressurePlates)
							traps++;
						else if (tile.TileType == TileID.Campfire
							|| tile.TileType == TileID.HangingLanterns
							|| tile.TileType == TileID.ChineseLanterns)
						{
							lights++;
							// One beacon point per fixture, not per
							// tile of it.
							if (tile.TileFrameX == 0 && tile.TileFrameY == 0)
								beacons.Add(new Point(x, y));
						}
						else if (tile.TileType == TileID.Torches)
							lights++;
					}
					if (tile.WallType != WallID.None)
						walls++;
					if (tile.RedWire || tile.GreenWire
						|| tile.BlueWire || tile.YellowWire)
						wiring++;
					if (tile.LiquidAmount > 0 && tile.LiquidType == LiquidID.Lava)
						lava++;
				}
			}

			// Weighted, then log-scaled. Traps and wiring are real
			// investment, doors are shaping, raw solid volume is
			// capped hard so a brick cube is not a fortress.
			double score =
				Math.Log10(1 + solid) * 10.0
				+ Math.Log10(1 + walls) * 6.0
				+ Math.Min(doors, 12) * 2.0
				+ Math.Min(traps, 40) * 1.5
				+ Math.Log10(1 + wiring) * 8.0
				+ Math.Min(lava, 60) * 0.5
				+ Math.Min(lights, 30) * 0.5;
			DefenceRating = Math.Clamp((float)(score / 90.0), 0f, 1f);
		}

		// ---- raid lifecycle ------------------------------------------

		private static bool AnyRaidNpc()
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active
					&& npc.GetGlobalNPC<RaidNPC>().IsRaid)
					return true;
			}
			return false;
		}

		private void OnRaidStart(Vector2 anchor)
		{
			boughtOff = false;
			if (!TowerDefenceActive)
				return;
			BarricadeDoors(anchor);
			if (beacons.Count > 0)
			{
				// Alarm: the town knows, critters know, early.
				TownLifeSystem.SetAlert(60 * 30);
				ThreatCache.SetExternalThreat(anchor, 1f, 60 * 30);
			}
		}

		private void OnRaidEnd(Vector2 anchor)
		{
			RestoreDoors();
			// Defence bonus, self-applied until RaidSystem reads
			// PayoutMultiplier directly. Only if the town actually
			// invested; an open field earns nothing extra.
			if (DefenceRating >= 0.25f && !boughtOff)
			{
				int gold = Math.Max(1, (int)(DefenceRating * 4f));
				Item.NewItem(new EntitySource_Misc("HysteriaDefenceBonus"),
					anchor, ItemID.GoldCoin, gold);
				Announce("The defences held, and it shows in what the raiders left behind.");
			}
			boughtOff = false;
		}

		// ---- barricades ----------------------------------------------

		private void BarricadeDoors(Vector2 anchor)
		{
			int cx = (int)(anchor.X / 16f);
			int cy = (int)(anchor.Y / 16f);
			var seen = new HashSet<Point>();
			for (int x = cx - ScanRadiusX; x <= cx + ScanRadiusX; x++)
			{
				if (x < 0 || x >= Main.maxTilesX)
					continue;
				for (int y = cy - ScanRadiusY; y <= cy + ScanRadiusY; y++)
				{
					if (y < 0 || y >= Main.maxTilesY)
						continue;
					Tile tile = Main.tile[x, y];
					if (tile == null || !tile.HasTile
						|| tile.TileType != TileID.OpenDoor)
						continue;
					// Open doors are 2x3. Find the top-left of the
					// door from its frame, once per door. Manual
					// transform instead of WorldGen.CloseDoor,
					// which deletes doors whose frames it dislikes.
					int left = x - tile.TileFrameX / 18 % 2;
					int top = y - tile.TileFrameY / 18 % 3;
					var origin = new Point(left, top);
					if (!seen.Add(origin))
						continue;
					short styleFrameX = (short)(tile.TileFrameX / 36 * 36);
					var record = new BarricadedDoor {
						Origin = origin,
						FrameX = new short[6],
						FrameY = new short[6],
						ClosedFrameX = styleFrameX
					};
					int cell = 0;
					for (int xx = left; xx <= left + 1; xx++)
						for (int yy = top; yy <= top + 2; yy++)
						{
							Tile orig = Main.tile[xx, yy];
							record.FrameX[cell] = orig.TileFrameX;
							record.FrameY[cell] = orig.TileFrameY;
							cell++;
						}
					for (int xx = left; xx <= left + 1; xx++)
						for (int yy = top; yy <= top + 2; yy++)
							Main.tile[xx, yy].ClearTile();
					for (int yy = top; yy <= top + 2; yy++)
					{
						Tile dt = Main.tile[left, yy];
						dt.ResetToType(TileID.ClosedDoor);
						dt.TileFrameX = styleFrameX;
						dt.TileFrameY = (short)((yy - top) * 18);
					}
					barricadedDoors.Add(record);
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendTileSquare(-1, left, top, 2, 3);
				}
			}
			if (barricadedDoors.Count > 0)
				Announce("Doors are barricaded. Whatever wants in has to work for it.");
		}

		private void RestoreDoors()
		{
			foreach (BarricadedDoor door in barricadedDoors)
			{
				// Skip restoration entirely if any destination cell
				// changed since barricading: a block placed in the
				// vacated swing column is the player's build now,
				// and overwriting it is grief. Closed column must
				// still be our closed door, swing column must
				// still be empty.
				bool unchanged = true;
				for (int yy = door.Origin.Y; yy <= door.Origin.Y + 2 && unchanged; yy++)
				{
					Tile closed = Main.tile[door.Origin.X, yy];
					Tile swing = Main.tile[door.Origin.X + 1, yy];
					if (closed == null || !closed.HasTile
						|| closed.TileType != TileID.ClosedDoor
						|| closed.TileFrameX != door.ClosedFrameX
						|| closed.TileFrameY != (short)((yy - door.Origin.Y) * 18)
						|| swing == null || swing.HasTile)
						unchanged = false;
				}
				if (!unchanged)
					continue;
				for (int yy = door.Origin.Y; yy <= door.Origin.Y + 2; yy++)
					Main.tile[door.Origin.X, yy].ClearTile();
				int cell = 0;
				for (int xx = door.Origin.X; xx <= door.Origin.X + 1; xx++)
					for (int yy = door.Origin.Y; yy <= door.Origin.Y + 2; yy++)
					{
						Tile dt = Main.tile[xx, yy];
						dt.ResetToType(TileID.OpenDoor);
						dt.TileFrameX = door.FrameX[cell];
						dt.TileFrameY = door.FrameY[cell];
						cell++;
					}
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendTileSquare(-1, door.Origin.X, door.Origin.Y, 2, 3);
			}
			barricadedDoors.Clear();
		}

		// ---- beacons --------------------------------------------------

		private void BeaconField(Vector2 anchor)
		{
			if (beacons.Count == 0)
				return;
			TownLifeSystem.SetAlert(90);
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc == null || !npc.active || npc.boss
					|| !npc.GetGlobalNPC<RaidNPC>().IsRaid
					|| npc.GetGlobalNPC<RaidNPC>().Retreating)
					continue;
				foreach (Point beacon in beacons)
				{
					Vector2 pos = new Vector2(beacon.X * 16f, beacon.Y * 16f);
					if (Vector2.Distance(npc.Center, pos) <= BeaconSlowRadiusPixels)
					{
						// Ward light: delay, not damage. Raiders
						// push through it slower, full stop.
						npc.velocity *= 0.92f;
						break;
					}
				}
			}
		}

		// ---- mid-raid tribute -----------------------------------------

		private void MaybeMidRaidTribute(Vector2 anchor)
		{
			long coins = 0;
			for (int i = 0; i < Main.maxItems; i++)
			{
				Item item = Main.item[i];
				if (item == null || !item.active || item.stack <= 0)
					continue;
				long value = item.type switch {
					ItemID.CopperCoin => item.stack,
					ItemID.SilverCoin => item.stack * 100L,
					ItemID.GoldCoin => item.stack * 10000L,
					ItemID.PlatinumCoin => item.stack * 1000000L,
					_ => 0L
				};
				if (value == 0
					|| Vector2.Distance(item.Center, anchor) > TributeRadiusPixels)
					continue;
				coins += value;
				item.active = false;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
			}
			// A token coin is not a buy-off. One gold minimum.
			if (coins < 10000)
				return;

			ThreatLedger ledger = ThreatLedger.Instance;
			Faction faction = Faction.Wilds;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active
					&& npc.GetGlobalNPC<RaidNPC>().IsRaid)
				{
					faction = npc.GetGlobalNPC<RaidNPC>().Faction;
					break;
				}
			}
			string donor = NearestPlayerKey(anchor);
			ledger.OfferTribute(faction, donor, coins);
			boughtOff = true;
			KeepRetreating();
			Announce("They took the coin and left. Cheaper than a funeral, probably.");
		}

		private void KeepRetreating()
		{
			// Fresh waves must not undo the buy-off.
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active
					&& npc.GetGlobalNPC<RaidNPC>().IsRaid)
					npc.GetGlobalNPC<RaidNPC>().Retreating = true;
			}
		}

		private static string NearestPlayerKey(Vector2 anchor)
		{
			string best = "unknown";
			float bestDist = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player == null || !player.active)
					continue;
				float dist = Vector2.Distance(player.Center, anchor);
				if (dist < bestDist)
				{
					bestDist = dist;
					best = player.name;
				}
			}
			return best;
		}

		internal static void Announce(string line)
		{
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYST-ANNOUNCE] " + line);
			if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(line, 255, 200, 120);
			else if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(
					NetworkText.FromLiteral(line), new Color(255, 200, 120));
		}
	}
}
