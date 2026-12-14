using System;
using System.Collections.Generic;
using Hysteria.Common.Ambient;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Hysteria.Common.Systems;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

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
		private int seenRaidId;
		private bool boughtOff;
		private float ratingAtRaidStart;
		// Copper actually paid by the defence bonus for the last
		// raid, so Fun's top-up subtracts reality, not a re-read
		// of a rating that may have moved since.
		public static int LastBonusPaidCopper { get; private set; }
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
			public short ClosedFrameYBase;
			public int ClosedColumn;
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
			seenRaidId = 0;
			boughtOff = false;
			barricadedDoors.Clear();
			beacons.Clear();
		}

		// Barricade records persist: exiting mid-raid saves closed
		// doors in the world file, so the record must survive too
		// or they never reopen. On load, no raid is running, so
		// restore immediately.
		public override void SaveWorldData(TagCompound tag)
		{
			var list = new System.Collections.Generic.List<TagCompound>();
			foreach (BarricadedDoor d in barricadedDoors)
			{
				list.Add(new TagCompound {
					["x"] = d.Origin.X, ["y"] = d.Origin.Y,
					["fx"] = d.FrameX, ["fy"] = d.FrameY,
					["cfx"] = d.ClosedFrameX, ["cfy"] = d.ClosedFrameYBase,
					["col"] = d.ClosedColumn
				});
			}
			tag["barricadedDoors"] = list;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			barricadedDoors.Clear();
			if (!tag.ContainsKey("barricadedDoors"))
				return;
			foreach (TagCompound d in tag.GetList<TagCompound>("barricadedDoors"))
			{
				barricadedDoors.Add(new BarricadedDoor {
					Origin = new Point(d.GetInt("x"), d.GetInt("y")),
					FrameX = d.Get<short[]>("fx"), FrameY = d.Get<short[]>("fy"),
					ClosedFrameX = d.GetShort("cfx"),
					ClosedFrameYBase = d.GetShort("cfy"),
					ClosedColumn = d.GetInt("col")
				});
			}
		}

		public override void OnWorldLoad()
		{
			if (barricadedDoors.Count > 0 && !RaidSystem.IsRaidActive)
				RestoreDoors();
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

			// Authoritative lifecycle: wave gaps and buy-off
			// despawn create zero-NPC windows that are not raid end.
			bool raidActive = RaidSystem.IsRaidActive;
			if (raidActive && RaidSystem.RaidId != seenRaidId)
			{
				seenRaidId = RaidSystem.RaidId;
				OnRaidStart(anchor);
			}
			else if (!raidActive && seenRaidId != 0
				&& seenRaidId == RaidSystem.RaidId)
			{
				seenRaidId = 0;
				OnRaidEnd(anchor);
			}

			if (raidActive)
			{
				// Town alert + critter threat refresh all raid long,
				// on every preset, not just Hold the Town beacons.
				TownLifeSystem.SetAlert(180);
				ThreatCache.SetExternalThreat(anchor, 1f, 180);
			}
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
							// One beacon per fixture, style-aware:
							// campfire is 3x2 (style stride 54px),
							// lanterns 1x2 (style stride 18px). Origin
							// frame is not 0,0 for styled fixtures.
							int w = tile.TileType == TileID.Campfire ? 3 : 1;
							int col = tile.TileFrameX / 18 % w;
							int row = tile.TileFrameY / 18 % 2;
							var origin = new Point(x - col, y - row);
							if (!beacons.Contains(origin) && beacons.Count < 64)
								beacons.Add(origin);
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

			// Cap beacons to nearest 32: unbounded fixtures made
			// BeaconField O(raiders x beacons) with sqrt each.
			if (beacons.Count > 32)
			{
				beacons.Sort((a, b) =>
					Vector2.DistanceSquared(new Vector2(a.X * 16f, a.Y * 16f), anchor)
					.CompareTo(Vector2.DistanceSquared(
						new Vector2(b.X * 16f, b.Y * 16f), anchor)));
				beacons.RemoveRange(32, beacons.Count - 32);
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


		private void OnRaidStart(Vector2 anchor)
		{
			boughtOff = false;
			ratingAtRaidStart = DefenceRating;
			LastBonusPaidCopper = 0;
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
			bool townHeld = RaidSystem.LastKilled
				>= Math.Max(2, RaidSystem.LastSpawned / 2);
			if (ratingAtRaidStart >= 0.25f && !boughtOff
				&& !RaidSystem.LastBoughtOff && townHeld)
			{
				int gold = Math.Max(1, (int)(ratingAtRaidStart * 4f));
				LastBonusPaidCopper = gold * 10000;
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
					// Style lives in TileFrameY (54px per style);
					// swing direction in TileFrameX: >=36 opened to
					// the left, so the doorway is the right column.
					short styleFrameY = (short)(tile.TileFrameY / 54 * 54);
					int closedColumn = tile.TileFrameX >= 36 ? left + 1 : left;
					var record = new BarricadedDoor {
						Origin = origin,
						FrameX = new short[6],
						FrameY = new short[6],
						ClosedFrameX = 0,
						ClosedFrameYBase = styleFrameY,
						ClosedColumn = closedColumn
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
						Tile dt = Main.tile[closedColumn, yy];
						dt.ResetToType(TileID.ClosedDoor);
						dt.TileFrameX = 0;
						dt.TileFrameY = (short)(styleFrameY + (yy - top) * 18);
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
				int swingColumn = door.ClosedColumn == door.Origin.X
					? door.Origin.X + 1 : door.Origin.X;
				for (int yy = door.Origin.Y; yy <= door.Origin.Y + 2 && unchanged; yy++)
				{
					Tile closed = Main.tile[door.ClosedColumn, yy];
					Tile swing = Main.tile[swingColumn, yy];
					if (closed == null || !closed.HasTile
						|| closed.TileType != TileID.ClosedDoor
						|| closed.TileFrameX != door.ClosedFrameX
						|| closed.TileFrameY != (short)(door.ClosedFrameYBase + (yy - door.Origin.Y) * 18)
						|| swing == null || swing.HasTile)
						unchanged = false;
				}
				if (!unchanged)
					continue;
				for (int yy = door.Origin.Y; yy <= door.Origin.Y + 2; yy++)
					Main.tile[door.ClosedColumn, yy].ClearTile();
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
					Vector2 pos = new Vector2(beacon.X * 16f + 8f, beacon.Y * 16f + 8f);
					if (Vector2.DistanceSquared(npc.Center, pos) <=
						BeaconSlowRadiusPixels * BeaconSlowRadiusPixels)
					{
						// Ward light: delay, not damage. 0.75 per
						// 30-tick poll is a real push-through cost;
						// 0.92 was negligible.
						npc.velocity *= 0.75f;
						break;
					}
				}
			}
		}

		// ---- mid-raid tribute -----------------------------------------

		private void MaybeMidRaidTribute(Vector2 anchor)
		{
			if (!Presets.Current.TributeEnabled)
				return;
			// Gather first, mutate never until threshold and a living
			// nearby donor are both confirmed. Below 1 gold, every
			// coin stays exactly where it fell.
			var stacks = new List<(int index, long value, long perCoin)>();
			long coins = 0;
			for (int i = 0; i < Main.maxItems; i++)
			{
				Item item = Main.item[i];
				if (item == null || !item.active || item.stack <= 0)
					continue;
				long perCoin = item.type switch {
					ItemID.CopperCoin => 1L,
					ItemID.SilverCoin => 100L,
					ItemID.GoldCoin => 10000L,
					ItemID.PlatinumCoin => 1000000L,
					_ => 0L
				};
				if (perCoin == 0
					|| Vector2.Distance(item.Center, anchor) > TributeRadiusPixels)
					continue;
				stacks.Add((i, perCoin * item.stack, perCoin));
				coins += perCoin * item.stack;
			}
			if (coins < 10000)
				return;
			string donor = NearestPlayerKey(anchor);
			if (donor == null)
				return;

			// Consume only enough to reach the buy-off, smallest
			// denominations first, partial stacks split. Death drops
			// and other players' excess coins are not ours to eat.
			stacks.Sort((a, b) => a.perCoin.CompareTo(b.perCoin));
			long taken = 0;
			foreach (var (index, value, perCoin) in stacks)
			{
				if (taken >= 10000)
					break;
				Item item = Main.item[index];
				long need = 10000 - taken;
				int takeCoins = (int)Math.Min(item.stack,
					(need + perCoin - 1) / perCoin);
				item.stack -= takeCoins;
				taken += takeCoins * perCoin;
				if (item.stack <= 0)
					item.active = false;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.SyncItem, -1, -1, null, index);
			}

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
			ledger.OfferTribute(faction, donor, taken);
			boughtOff = true;
			ModContent.GetInstance<RaidSystem>()?.NoteBuyOff();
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
			string best = null;
			float bestDist = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player == null || !player.active || player.dead)
					continue;
				float dist = Vector2.Distance(player.Center, anchor);
				if (dist > TributeRadiusPixels * 2f)
					continue;
				if (dist < bestDist)
				{
					bestDist = dist;
					best = player.GetModPlayer<HysteriaPlayer>().PlayerKey;
				}
			}
			return best;
		}

		internal static void Announce(string line) =>
			Announcer.Announce(line, new Color(255, 200, 120));
	}
}
