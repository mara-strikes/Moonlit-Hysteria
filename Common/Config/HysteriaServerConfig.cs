using System.ComponentModel;
using Terraria.ModLoader.Config;
using Hysteria.Common.Features;
using Terraria;
using Terraria.ID;

namespace Hysteria.Common.Config
{
	// World rules. The host sets these; clients inherit them.
	public class HysteriaServerConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		[Header("Director")]
		[DefaultValue(HysteriaLevel.Stirring)]
		public HysteriaLevel Level;

		[DefaultValue(true)]
		public bool ProbesEnabled;

		[DefaultValue(true)]
		public bool CritterWarningsEnabled;

		[DefaultValue(true)]
		public bool ForecastEnabled;

		// Kill switch for friendly/town NPC steering (SPEC: every
		// system has one).
		[DefaultValue(true)]
		public bool FriendlyAIEnabled;

		// UI entry for presets: picking one applies its bundle.
		[DefaultValue(HysteriaPreset.Vanilla)]
		public HysteriaPreset Preset;

		public override void OnChanged()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (Preset != Presets.CurrentPreset)
				Presets.Apply(Preset);
		}
	}

	public enum HysteriaLevel
	{
		Calm,
		Stirring,
		Frenzy,
		Hysteria
	}
}
