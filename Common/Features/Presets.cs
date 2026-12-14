using System.IO;
using Hysteria.Common.Config;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Hysteria.Common.Features
{
	// Presets: five named bundles over the server config, plus the
	// extra knobs (raid budget, adaptation speed, pacing) other
	// systems can read from Current. Applying a preset writes the
	// real ModConfig fields, so the config menu always shows the
	// truth afterwards; nothing is hidden state. Players can then
	// tweak individual sliders and the preset name just stops
	// matching, which is fine. Presets are a starting point, not
	// a mode you are locked into.
	public enum HysteriaPreset
	{
		Custom,
		CozyBuilder,
		Vanilla,
		HyperModded,
		Spice,
		Hardcore,
		HoldTheTown
	}

	// The knobs that do not have config fields yet. Defaults are the
	// Vanilla preset, so systems reading Current before any preset is
	// applied get sane values.
	public struct PresetKnobs
	{
		public float RaidBudgetMultiplier;
		public float AdaptationSpeed;
		public float AttentionGainMultiplier;
		public float FleeChanceMultiplier;
		public bool HollowHoursEnabled;
		public bool TributeEnabled;
		// Active tower defence: beacons, barricades, mid-raid
		// tribute. Opt-in only; every other preset stays ambient.
		public bool TowerDefenceEnabled;
	}

	public static class Presets
	{
		public static HysteriaPreset CurrentPreset { get; private set; } = HysteriaPreset.Vanilla;
		public static PresetKnobs Current { get; private set; } = KnobsFor(HysteriaPreset.Vanilla);

		public static string DisplayName(HysteriaPreset preset) => preset switch {
			HysteriaPreset.CozyBuilder => "Cozy builder",
			HysteriaPreset.Vanilla => "Vanilla",
			HysteriaPreset.HyperModded => "Hyper-modded",
			HysteriaPreset.Spice => "Spice my run",
			HysteriaPreset.Hardcore => "Hardcore",
			HysteriaPreset.HoldTheTown => "Hold the town",
			_ => "Custom"
		};

		// Plain descriptions, house voice, no sales pitch.
		public static string Description(HysteriaPreset preset) => preset switch {
			HysteriaPreset.CozyBuilder =>
				"Ambient life and critter warnings, no raids. Build in peace.",
			HysteriaPreset.Vanilla =>
				"The intended experience. Probes, raids, adaptation, rest nights.",
			HysteriaPreset.HyperModded =>
				"For stacks that made you OP by Tuesday. Bigger budgets, faster learning.",
			HysteriaPreset.Spice =>
				"Your playthrough got boring. This fixes that, a bit rudely.",
			HysteriaPreset.Hardcore =>
				"Everything on, minimal mercy. You knew what you clicked.",
			HysteriaPreset.HoldTheTown =>
				"Active defence. Beacons, barricades, buy-offs. Your walls are a strategy now.",
			_ => "Your own mix."
		};

		public static PresetKnobs KnobsFor(HysteriaPreset preset) => preset switch {
			HysteriaPreset.CozyBuilder => new PresetKnobs {
				RaidBudgetMultiplier = 0f,
				AdaptationSpeed = 0.5f,
				AttentionGainMultiplier = 0.5f,
				FleeChanceMultiplier = 0.5f,
				HollowHoursEnabled = true, // mood, not danger
				TributeEnabled = true
			},
			HysteriaPreset.HyperModded => HyperModdedKnobs(),
			HysteriaPreset.Spice => new PresetKnobs {
				RaidBudgetMultiplier = 1.35f,
				AdaptationSpeed = 1.5f,
				AttentionGainMultiplier = 1.4f,
				FleeChanceMultiplier = 1.0f,
				HollowHoursEnabled = true,
				TributeEnabled = true
			},
			HysteriaPreset.Hardcore => new PresetKnobs {
				RaidBudgetMultiplier = 1.6f,
				AdaptationSpeed = 2.0f,
				AttentionGainMultiplier = 1.6f,
				FleeChanceMultiplier = 1.4f,
				HollowHoursEnabled = true,
				TributeEnabled = true
			},
			HysteriaPreset.HoldTheTown => new PresetKnobs {
				RaidBudgetMultiplier = 1.15f,
				AdaptationSpeed = 1.25f,
				AttentionGainMultiplier = 1.1f,
				FleeChanceMultiplier = 1.0f,
				HollowHoursEnabled = true,
				TributeEnabled = true,
				TowerDefenceEnabled = true
			},
			_ => new PresetKnobs { // Vanilla and Custom
				RaidBudgetMultiplier = 1f,
				AdaptationSpeed = 1f,
				AttentionGainMultiplier = 1f,
				FleeChanceMultiplier = 1f,
				HollowHoursEnabled = true,
				TributeEnabled = true
			}
		};

		private static PresetKnobs HyperModdedKnobs() => new PresetKnobs {
			RaidBudgetMultiplier = 1.5f,
			AdaptationSpeed = 1.75f,
			AttentionGainMultiplier = 1.25f,
			FleeChanceMultiplier = 1.0f,
			HollowHoursEnabled = true,
			TributeEnabled = true
		};

		// Writes the preset into the live server config. Server-side
		// only in multiplayer: the host's config is the world's rules,
		// clients inherit it. Returns false if there is no config to
		// write (should not happen after load).
		public static bool Apply(HysteriaPreset preset)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return false; // host rules only
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config == null)
				return false;

			switch (preset)
			{
				case HysteriaPreset.CozyBuilder:
					config.Level = HysteriaLevel.Calm;
					config.ProbesEnabled = false;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				case HysteriaPreset.Vanilla:
					config.Level = HysteriaLevel.Stirring;
					config.ProbesEnabled = true;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				case HysteriaPreset.HyperModded:
					// Behaviour pressure to match gear the era table
					// never expected. Still no stat padding.
					config.Level = HysteriaLevel.Frenzy;
					config.ProbesEnabled = true;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				case HysteriaPreset.Spice:
					config.Level = HysteriaLevel.Frenzy;
					config.ProbesEnabled = true;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				case HysteriaPreset.Hardcore:
					config.Level = HysteriaLevel.Hysteria;
					config.ProbesEnabled = true;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				case HysteriaPreset.HoldTheTown:
					config.Level = HysteriaLevel.Frenzy;
					config.ProbesEnabled = true;
					config.CritterWarningsEnabled = true;
					config.ForecastEnabled = true;
					break;
				default:
					// Custom: leave the config exactly as the
					// player set it.
					break;
			}

			CurrentPreset = preset;
			Current = KnobsFor(preset);
			config.Preset = preset;
			if (Main.netMode == NetmodeID.Server)
				PresetSystem.Broadcast();
			return true;
		}

		internal static void SetCurrent(HysteriaPreset preset)
		{
			CurrentPreset = preset;
			Current = KnobsFor(preset);
		}

		// Which preset the live config currently matches, or Custom.
		// Lets a config UI show the truth after manual tweaks.
		public static HysteriaPreset Detect()
		{
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config == null)
				return HysteriaPreset.Custom;
			if (config.Level == HysteriaLevel.Calm && !config.ProbesEnabled)
				return HysteriaPreset.CozyBuilder;
			if (config.Level == HysteriaLevel.Stirring && config.ProbesEnabled)
				return HysteriaPreset.Vanilla;
			if (config.Level == HysteriaLevel.Hysteria && config.ProbesEnabled)
				return HysteriaPreset.Hardcore;
			// Frenzy covers both HyperModded and Spice; they differ
			// in knobs, not config fields, so report the applied one
			// if it is either, else Custom.
			if (config.Level == HysteriaLevel.Frenzy && config.ProbesEnabled
				&& (CurrentPreset == HysteriaPreset.HyperModded
					|| CurrentPreset == HysteriaPreset.Spice
					|| CurrentPreset == HysteriaPreset.HoldTheTown))
				return CurrentPreset;
			return HysteriaPreset.Custom;
		}
	}

	// Per-world preset persistence + join/transition sync. Without
	// this, HoldTheTown in world A leaked into world B.
	public class PresetSystem : ModSystem
	{
		public const byte SyncPacketId = 0xD3; // D0 player, D1 director, D2 hollow hours

		public override void ClearWorld() =>
			Presets.SetCurrent(HysteriaPreset.Vanilla);

		public override void SaveWorldData(TagCompound tag) =>
			tag["preset"] = (int)Presets.CurrentPreset;

		public override void LoadWorldData(TagCompound tag)
		{
			int value = tag.ContainsKey("preset") ? tag.GetInt("preset")
				: (int)HysteriaPreset.Vanilla;
			var preset = System.Enum.IsDefined(typeof(HysteriaPreset), value)
				? (HysteriaPreset)value : HysteriaPreset.Vanilla;
			Presets.SetCurrent(preset);
			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config != null)
				config.Preset = preset;
		}

		public override void NetSend(BinaryWriter writer) =>
			writer.Write((byte)Presets.CurrentPreset);

		public override void NetReceive(BinaryReader reader) =>
			Presets.SetCurrent((HysteriaPreset)reader.ReadByte());

		internal static void Broadcast()
		{
			ModPacket packet = ModContent.GetInstance<global::Hysteria.Hysteria>().GetPacket();
			packet.Write(SyncPacketId);
			packet.Write((byte)Presets.CurrentPreset);
			packet.Send();
		}

		internal static void HandleSyncPacket(BinaryReader reader, int whoAmI)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return;
			Presets.SetCurrent((HysteriaPreset)reader.ReadByte());
		}
	}
}
