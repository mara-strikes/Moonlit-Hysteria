using System;
using Hysteria.Common.Ambient;
using Hysteria.Common.Config;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Hysteria.Common.Features
{
	// Hollow Hours: the rare night the world feels wrong. Temporal-storm
	// energy, anti-masochism rules: forecast a minute ahead by flicker
	// and one plain line, spawn pool remixes to out-of-place existing
	// enemies (no new enemies, ever), ends at dawn or when the player
	// is inside a proper house. Atmosphere and a choice, not a meter
	// punishing you for existing. One night, one owner: never stacks
	// on blood moon / eclipse / invasion / boss nights.
	public class HollowHoursSystem : ModSystem
	{
		public static bool Active { get; private set; }
		public static bool ForecastTonight { get; private set; }

		private int lastHollowDay = -100;
		private bool decidedToday;
		private bool announcedForecast;

		// Rare. Roughly one night in twelve at Stirring, a bit more
		// when the world is already loud, never two close together.
		private const int MinGapDays = 5;

		public override void OnWorldLoad()
		{
			Active = false;
			ForecastTonight = false;
			decidedToday = false;
			announcedForecast = false;
		}

		public override void OnWorldUnload()
		{
			Active = false;
			ForecastTonight = false;
		}

		public override void PostUpdateWorld()
		{
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			bool enabled = config != null && config.Level != HysteriaLevel.Calm;

			// Dawn ends it, whatever else is happening.
			if (Main.dayTime)
			{
				if (Active)
					EndHollowHour();
				// Decide during the day so dusk can forecast it.
				if (!decidedToday && Main.time < 1000)
				{
					decidedToday = true;
					announcedForecast = false;
					ForecastTonight = enabled && DecideTonight(config);
				}
				// Forecast flicker in the last stretch before dusk:
				// lights stutter, critters get skittish, one plain line.
				if (ForecastTonight && Main.time > 46000)
					ForecastFlicker();
				return;
			}

			decidedToday = false;

			if (!ForecastTonight || Active)
				return;
			if (!enabled || NightOwnedBySomeoneElse())
			{
				ForecastTonight = false;
				return;
			}

			// Nightfall: it starts.
			Active = true;
			ForecastTonight = false;
			lastHollowDay = ThreatLedger.Instance.DayCount;
			Announce("The air feels wrong tonight. Staying inside would not be a bad idea.");
			TownLifeSystem.SetAlert(60 * 30);
			ThreatCache.SetExternalThreat(RaidSystem.TownAnchor(), 1f, 60 * 30);
		}

		private bool DecideTonight(HysteriaServerConfig config)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return false;
			if (ThreatLedger.Instance.DayCount - lastHollowDay < MinGapDays)
				return false;
			// Pre-boss worlds stay gentle. This is a hardmode-leaning
			// mood, with a small chance once probing starts.
			Era era = ThreatLedger.CurrentEra();
			if (era == Era.PreBoss)
				return false;

			float chance = config.Level switch {
				HysteriaLevel.Frenzy => 0.10f,
				HysteriaLevel.Hysteria => 0.14f,
				_ => 0.07f
			};
			// A loud world gets stranger nights. Capped, still rare.
			chance += Math.Min(0.05f, ThreatLedger.Instance.Attention / 2000f);
			return Main.rand.NextFloat() < chance;
		}

		private static bool NightOwnedBySomeoneElse()
		{
			if (Main.bloodMoon || Main.eclipse || Main.invasionType > 0)
				return true;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active && npc.boss)
					return true;
			}
			return false;
		}

		private void ForecastFlicker()
		{
			// Server decides, clients render. The flicker itself is
			// client-side light work in HollowHoursClient below; here
			// we only send the one plain warning line, once.
			if (announcedForecast || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			announcedForecast = true;
			Announce("The lamps keep flickering. Something is off about tonight.");
		}

		private void EndHollowHour()
		{
			Active = false;
			// Surviving it settles the world a little. No loot pinata,
			// no punishment either. Quiet is the reward.
			if (Main.netMode != NetmodeID.MultiplayerClient)
				ThreatLedger.Instance.AddAttention(-10f);
		}

		internal static void Announce(string line)
		{
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYST-ANNOUNCE] " + line);
			if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(line, 200, 190, 230);
			else if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(line), new Color(200, 190, 230));
		}

		public override void SaveWorldData(TagCompound tag)
		{
			tag["lastHollowDay"] = lastHollowDay;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			lastHollowDay = tag.ContainsKey("lastHollowDay") ? tag.GetInt("lastHollowDay") : -100;
		}

		public override void NetSend(System.IO.BinaryWriter writer)
		{
			writer.Write(Active);
			writer.Write(ForecastTonight);
		}

		public override void NetReceive(System.IO.BinaryReader reader)
		{
			Active = reader.ReadBoolean();
			ForecastTonight = reader.ReadBoolean();
		}
	}

	// Spawn remix: while a hollow hour runs, the ambient pool leans
	// out-of-place. Existing vanilla enemies only, era-gated, and the
	// total spawn pressure barely moves. Wrong, not harder.
	public class HollowHoursSpawns : GlobalNPC
	{
		public override void EditSpawnPool(System.Collections.Generic.IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
		{
			if (!HollowHoursSystem.Active)
				return;
			// Inside a proper house the night leaves you alone.
			if (spawnInfo.Player != null && spawnInfo.Player.ZonePeaceCandle)
				return;

			bool hardmode = Main.hardMode;
			// Things that should not be here. Weights are modest so
			// the biome still reads as itself, just wrong around
			// the edges.
			pool[NPCID.DemonEye] = pool.TryGetValue(NPCID.DemonEye, out float eye) ? eye + 0.3f : 0.3f;
			pool[NPCID.CaveBat] = pool.TryGetValue(NPCID.CaveBat, out float bat) ? bat + 0.2f : 0.2f;
			if (hardmode)
			{
				pool[NPCID.Wraith] = pool.TryGetValue(NPCID.Wraith, out float wraith) ? wraith + 0.25f : 0.25f;
				pool[NPCID.PossessedArmor] = pool.TryGetValue(NPCID.PossessedArmor, out float armor) ? armor + 0.15f : 0.15f;
			}
			else
			{
				pool[NPCID.Zombie] = pool.TryGetValue(NPCID.Zombie, out float zombie) ? zombie + 0.2f : 0.2f;
			}
		}

		public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
		{
			if (!HollowHoursSystem.Active)
				return;
			// Barely busier. Dread is the point, not a spawn flood.
			spawnRate = Math.Max(60, (int)(spawnRate * 0.9f));
			maxSpawns += 1;
		}
	}

	// Client feel: light flicker on forecast, music ducked while it
	// runs. Ducking is done by scaling the current track's fade
	// target down; if another mod owns the music, worst case this
	// does nothing audible. Never touches the player's volume setting.
	public class HollowHoursClient : ModSystem
	{
		private int flickerTimer;

		public override void PostUpdatePlayers()
		{
			if (Main.netMode == NetmodeID.Server || Main.gameMenu)
				return;
			Player player = Main.LocalPlayer;
			if (player == null || !player.active)
				return;

			if (HollowHoursSystem.ForecastTonight && Main.dayTime && Main.time > 46000)
			{
				// Lamps stutter. A soft light around the player
				// breathing in and out sells it without a UI element.
				flickerTimer++;
				float pulse = 0.5f + 0.5f * (float)Math.Sin(flickerTimer * 0.35f);
				if (Main.rand.NextFloat() < 0.08f)
					pulse *= 0.3f; // the stutter
				Lighting.AddLight(player.Center, 0.25f * pulse, 0.22f * pulse, 0.35f * pulse);
			}

			if (HollowHoursSystem.Active && !Main.dayTime)
			{
				// Duck the music, keep the world audible. Restores
				// itself when the hollow hour ends because vanilla
				// re-raises fade targets every tick.
				int track = Main.curMusic;
				if (track >= 0 && track < Main.musicFade.Length)
					Main.musicFade[track] = Math.Min(Main.musicFade[track], 0.45f);
				Lighting.AddLight(player.Center, 0.10f, 0.09f, 0.16f);
			}
		}
	}
}
