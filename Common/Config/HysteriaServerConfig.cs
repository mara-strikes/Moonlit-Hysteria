using System.ComponentModel;
using Terraria.ModLoader.Config;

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
	}

	public enum HysteriaLevel
	{
		Calm,
		Stirring,
		Frenzy,
		Hysteria
	}
}
