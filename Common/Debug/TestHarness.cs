using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Hysteria.Common.Ambient;
using Hysteria.Common.Ledger;
using Hysteria.Common.Systems;

namespace Hysteria.Common.Debug
{
	// Rig-only behaviour test harness. Not for release builds.
	// Empty dedicated servers hibernate, so this drives the systems and
	// NPC updates manually from a thread after world load.
	public class TestHarness : ModSystem
	{
		private static void Log(string msg) =>
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYSTEST] " + msg);

		public override void OnWorldLoad()
		{
			Log($"world loaded dayTime={Main.dayTime} time={Main.time} directorAttention={DirectorSystem.Attention} nightCount={DirectorSystem.NightCount} ledgerAttention={ThreatLedger.Instance?.Attention} dayCount={ThreatLedger.Instance?.DayCount}");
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

		private static void Snapshot(string label)
		{
			int probes = 0, hostiles = 0, critters = 0, town = 0;
			string sample = "";
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC n = Main.npc[i];
				if (!n.active) continue;
				if (n.type == NPCID.GoblinScout || n.type == NPCID.PirateDeckhand) probes++;
				if (n.townNPC) town++;
				if (n.catchItem != 0) critters++;
				else if (!n.friendly && !n.townNPC) { hostiles++; if (sample.Length < 140) sample += $"{n.type}@{n.position.X / 16:F0},{n.position.Y / 16:F0} "; }
			}
			Log($"{label}: dayTime={Main.dayTime} time={Main.time:F0} night={DirectorSystem.NightCount} probePlanned={DirectorSystem.ProbePlannedTonight} probes={probes} hostiles={hostiles} critters={critters} town={town} directorAtt={DirectorSystem.Attention:F1} ledgerAtt={ThreatLedger.Instance.Attention:F1} sample=[{sample}]");
		}

		private static void Run()
		{
			int sx = Main.spawnTileX, sy = Main.spawnTileY;
			Main.player[0].active = true;
			Main.player[0].name = "hystest-dummy";
			Main.player[0].position = new Vector2(sx * 16, sy * 16);
			Main.player[0].statLife = Main.player[0].statLifeMax = 400;

			foreach (int type in new[] { NPCID.Guide, NPCID.Merchant, NPCID.Nurse })
			{
				int i = NPC.NewNPC(new EntitySource_Misc("hystest"), sx * 16, (sy - 2) * 16, type);
				if (i >= 0 && i < Main.maxNPCs)
				{
					Main.npc[i].homeless = false;
					Main.npc[i].homeTileX = sx;
					Main.npc[i].homeTileY = sy;
				}
			}
			TownAnchor.Refresh();
			Log($"town setup hasTown={TownAnchor.HasTown} housed={TownAnchor.HousedNpcCount} anchor={TownAnchor.AnchorWorld}");

			int bunny = NPC.NewNPC(new EntitySource_Misc("hystest"), sx * 16 + 80, (sy - 2) * 16, NPCID.Bunny);
			Vector2 bunnyStart = bunny >= 0 && bunny < Main.maxNPCs ? Main.npc[bunny].position : Vector2.Zero;
			Log($"bunny index={bunny} pos={bunnyStart}");

			DirectorSystem.AddAttention(30f);
			ThreatLedger.Instance.AddAttention(100f);
			Main.dayTime = true;
			Main.time = 53000; // late afternoon: forecast + raid telegraph window
			Snapshot("setup");

			Step(2500); // through dusk into night: forecast, telegraph, probe plan, raid start
			Snapshot("after-dusk");

			if (bunny >= 0 && bunny < Main.maxNPCs && Main.npc[bunny].active)
				ThreatCache.SetExternalThreat(Main.npc[bunny].position + new Vector2(60, 0), 1f, 900);
			Step(1800);
			Snapshot("mid-night");
			if (bunny >= 0 && bunny < Main.maxNPCs)
				Log($"bunny active={Main.npc[bunny].active} moved={(Main.npc[bunny].active ? Vector2.Distance(Main.npc[bunny].position, bunnyStart) : -1):F0}px");

			Step(3600);
			Snapshot("late-night");
			Log("HARNESS DONE");
		}
	}
}
