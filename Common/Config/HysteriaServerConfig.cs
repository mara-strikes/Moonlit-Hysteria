using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Hysteria.Common.Config
{
	// World rules. The host sets these; clients inherit them.
	public class HysteriaServerConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		[Header("Director")]
		[Label("Hysteria level")]
		[Tooltip("How hard the world pushes back. Behaviour, not stat padding.")]
		[DefaultValue(HysteriaLevel.Stirring)]
		public HysteriaLevel Level;

		[Label("Probes")]
		[Tooltip("Scouts watch the town before raids. Turn this off and nights stay quiet.")]
		[DefaultValue(true)]
		public bool ProbesEnabled;

		[Label("Critter warnings")]
		[Tooltip("Birds scatter and fireflies drop before trouble arrives.")]
		[DefaultValue(true)]
		public bool CritterWarningsEnabled;

		[Label("Dusk forecast")]
		[Tooltip("One plain line at dusk about the night ahead.")]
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
