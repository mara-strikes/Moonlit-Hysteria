using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Hysteria.Common.Config
{
	// Personal settings. These only affect you.
	public class HysteriaClientConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ClientSide;

		[Header("PersonalPressure")]
		[Range(0, 200)]
		[Increment(10)]
		[Slider]
		[DefaultValue(100)]
		public int PersonalPressure;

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
