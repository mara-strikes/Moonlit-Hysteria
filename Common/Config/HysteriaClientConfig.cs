using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Hysteria.Common.Config
{
	// Personal settings. These only affect you.
	public class HysteriaClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		[Header("Personal pressure")]
		[Label("How much the horde cares about you")]
		[Tooltip("Lower it if raids are ruining your night. Raise it if you want to be hunted. Nobody else sees this.")]
		[Range(0, 200)]
		[Increment(10)]
		[Slider]
		[DefaultValue(100)]
		public int PersonalPressure;

		[Label("Chattiness")]
		[Tooltip("How much the town talks about what is coming.")]
		[DefaultValue(Chattiness.Vanilla)]
		public Chattiness ChattinessLevel;
	}

	public enum Chattiness
	{
		Silent,
		Vanilla,
		Chatty
	}
}
