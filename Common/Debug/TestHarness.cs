using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Hysteria.Common.Ambient;
using Hysteria.Common.Config;
using Hysteria.Common.Ledger;
using Hysteria.Common.Systems;

namespace Hysteria.Common.Debug
{
	// Rig-only behaviour test harness. Not for release builds.
	// Empty dedicated servers hibernate, so this drives the systems and
	// NPC updates manually from a thread after world load.
	// HYSTEST_LAYOUT = shoebox | sky | underground | platform
	public class TestHarness : ModSystem
	{
		private static string Layout =>
			Environment.GetEnvironmentVariable("HYSTEST_LAYOUT") ?? "shoebox";

		private static void Log(string msg) =>
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYSTEST] " + msg);

		public override void OnWorldLoad()
		{
			Log($"world loaded layout={Layout} dayTime={Main.dayTime} time={Main.time} spawn={Main.spawnTileX},{Main.spawnTileY} world={Main.maxTilesX}x{Main.maxTilesY}");
			System.Threading.Tasks.Task.Run(async () =>
			{
				await System.Threading.Tasks.Task.Delay(3000);
				try { Run(); }
				catch (Exception e) { Log("HARNESS EXCEPTION: " + e); }
			});
		}

		private static void Step(int ticks)
		{
			var director = ModContent.GetInstance<DirectorSystem>();
			var raid = ModContent.GetInstance<RaidSystem>();
			var forecast = ModContent.GetInstance<ForecastSystem>();
			var threat = ModContent.GetInstance<ThreatCache>();
			for (int t = 0; t < ticks; t++)
			{
				Main.time += 1;
				if (Main.dayTime && Main.time >= 54000) { Main.dayTime = false; Main.time = 0; }
				else if (!Main.dayTime && Main.time >= 32400) { Main.dayTime = true; Main.time = 0; }
				director.PostUpdateWorld();
				forecast.PostUpdateWorld();
				raid.PostUpdateWorld();
				threat.PostUpdateNPCs();
				for (int i = 0; i < Main.maxNPCs; i++)
				{
					NPC n = Main.npc[i];
					if (n.active)
					{
						try { n.UpdateNPC(i); } catch (Exception e) { Log($"npc update exception type={n.type}: {e.Message}"); n.active = false; }
					}
				}
			}
		}

		private static int RaidCount(out int leaders, out string sample, Vector2 anchor)
		{
			leaders = 0; sample = "";
			int count = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active) continue;
				var r = n.GetGlobalNPC<RaidNPC>();
				if (!r.IsRaid) continue;
				count++;
				if (r.IsLeader) leaders++;
				if (sample.Length < 220)
					sample += $"{n.type}{(r.IsLeader ? "*" : "")}@{(int)(n.Center.X / 16)},{(int)(n.Center.Y / 16)} d={(int)(Vector2.Distance(n.Center, anchor) / 16)}t solid={SolidAt(n.Center)} retr={r.Retreating} ";
			}
			return count;
		}

		private static bool SolidAt(Vector2 worldPos)
		{
			int x = (int)(worldPos.X / 16f), y = (int)(worldPos.Y / 16f);
			if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) return false;
			Tile t = Main.tile[x, y];
			return t != null && t.HasTile && Main.tileSolid[t.TileType];
		}

		private static void Snapshot(string label, Vector2 anchor)
		{
			int probes = 0, hostiles = 0, town = 0, coins = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active) continue;
				if (n.type == NPCID.GoblinScout || n.type == NPCID.PirateDeckhand) probes++;
				if (n.townNPC) town++;
				else if (!n.friendly && n.catchItem == 0) hostiles++;
			}
			for (int i = 0; i < Main.maxItems; i++)
				if (Main.item[i].active && Main.item[i].type == ItemID.GoldCoin) coins += Main.item[i].stack;
			int raid = RaidCount(out int leaders, out string sample, anchor);
			Log($"{label}: day={Main.dayTime} time={Main.time:F0} night={DirectorSystem.NightCount} probePlanned={DirectorSystem.ProbePlannedTonight} probes={probes} raid={raid} leaders={leaders} hostiles={hostiles} town={town} goldCoins={coins} dirAtt={DirectorSystem.Attention:F1} ledgerAtt={ThreatLedger.Instance.Attention:F1} raidSample=[{sample}]");
		}

		private static void Place(int x, int y, int type)
		{
			if (x < 1 || y < 1 || x >= Main.maxTilesX - 1 || y >= Main.maxTilesY - 1) return;
			WorldGen.PlaceTile(x, y, type, mute: true, forced: true);
		}

		private static void Clear(int x, int y)
		{
			if (x < 1 || y < 1 || x >= Main.maxTilesX - 1 || y >= Main.maxTilesY - 1) return;
			WorldGen.KillTile(x, y, noItem: true);
		}

		// Returns anchor tile for the layout and builds the minimum
		// nonsense structure. Architecture judgement is not the point;
		// housed NPCs are.
		private static (int x, int y) BuildLayout()
		{
			int sx = Main.spawnTileX, sy = Main.spawnTileY;
			switch (Layout)
			{
				case "sky":
				{
					int y = 90;
					for (int x = sx - 15; x <= sx + 15; x++) Place(x, y + 2, TileID.Platforms);
					return (sx, y);
				}
				case "underground":
				{
					int y = Math.Min(sy + 160, Main.maxTilesY - 80);
					for (int x = sx - 12; x <= sx + 12; x++)
						for (int yy = y - 6; yy <= y + 1; yy++) Clear(x, yy);
					for (int x = sx - 12; x <= sx + 12; x++) Place(x, y + 2, TileID.Platforms);
					return (sx, y);
				}
				case "platform":
				{
					for (int x = sx - 20; x <= sx + 20; x++) Place(x, sy + 2, TileID.Platforms);
					return (sx, sy);
				}
				default: // shoebox tower
				{
					for (int yy = sy - 14; yy <= sy + 2; yy++)
					{
						Place(sx - 4, yy, TileID.WoodBlock);
						Place(sx + 4, yy, TileID.WoodBlock);
					}
					for (int x = sx - 4; x <= sx + 4; x++)
					{
						Place(x, sy - 14, TileID.WoodBlock);
						Place(x, sy + 2, TileID.WoodBlock);
						Place(x, sy - 6, TileID.Platforms);
					}
					return (sx, sy - 4);
				}
			}
		}

		private static void Run()
		{
			// Fresh world should only have the Guide; clear any town NPCs
			// so layouts do not accumulate across runs.
			for (int i = 0; i < Main.maxNPCs; i++)
				if (Main.npc[i].active && Main.npc[i].townNPC) Main.npc[i].active = false;

			var (ax, ay) = BuildLayout();
			Vector2 anchor = new Vector2(ax * 16f, ay * 16f);
			Log($"layout={Layout} anchorTile={ax},{ay} solidAtAnchor={SolidAt(anchor)}");

			Main.hardMode = true; // bigger era budget so waves are real
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			config.Level = HysteriaLevel.Hysteria;
			config.ProbesEnabled = true;
			config.ForecastEnabled = true;

			Main.player[0].active = true;
			Main.player[0].name = "hystest-dummy";
			Main.player[0].position = anchor;
			Main.player[0].statLife = Main.player[0].statLifeMax = 1000;
			Main.player[0].immune = true;
			Main.player[0].immuneTime = 100000;

			int[] types = { NPCID.Guide, NPCID.Merchant, NPCID.Nurse };
			for (int k = 0; k < types.Length; k++)
			{
				int i = NPC.NewNPC(new EntitySource_Misc("hystest"), ax * 16 + (k - 1) * 32, ay * 16, types[k]);
				if (i >= 0 && i < Main.maxNPCs)
				{
					Main.npc[i].homeless = false;
					Main.npc[i].homeTileX = ax + (k - 1) * 2;
					Main.npc[i].homeTileY = ay;
					Main.npc[i].position = new Vector2((ax + (k - 1) * 2) * 16f, ay * 16f);
				}
			}
			TownAnchor.Refresh();
			Log($"town hasTown={TownAnchor.HasTown} housed={TownAnchor.HousedNpcCount} anchorWorld={TownAnchor.AnchorWorld} raidAnchor={RaidSystem.TownAnchor()}");

			DirectorSystem.AddAttention(40f);
			ThreatLedger.Instance.AddAttention(200f);
			Main.moonPhase = 0; // full moon: forecast line guaranteed if attention high
			Main.dayTime = true;
			Main.time = 46500; // before telegraph window (>47000) and dusk
			Snapshot("setup", anchor);

			Step(1200); // telegraph at >47000, still daytime
			Snapshot("telegraph-window", anchor);

			Step(8000); // through dusk (54000) into night: forecast, probe, raid wave 1+2
			Snapshot("raid-start", anchor);

			Step(3600); // persistence over time/distance
			Snapshot("raid-persist", anchor);

			// Kill leader + half the squad: morale break, retreat, payout.
			int killed = 0, seen = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active) continue;
				var r = n.GetGlobalNPC<RaidNPC>();
				if (!r.IsRaid) continue;
				if (r.IsLeader || seen++ % 2 == 0)
				{
					Log($"killing raid npc type={n.type} leader={r.IsLeader} name={n.GivenName} life={n.life}/{n.lifeMax}");
					n.life = 1;
					n.StrikeNPC(new NPC.HitInfo { Damage = 99999, Knockback = 0f, HitDirection = 1 });
					killed++;
				}
			}
			Log($"killed={killed}");
			Snapshot("after-kills", anchor);

			Step(7200); // retreat + despawn + EndRaid payout
			Snapshot("retreat", anchor);

			Step(7200);
			Snapshot("late-night", anchor);
			Log("HARNESS DONE");
		}
	}
}
