using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Hysteria.Common.Config;

namespace Hysteria.Common.Systems
{
	// One plain line at dusk, only when it changes a decision. Vanilla
	// register, full sentences, no trailer voice. Silent chattiness and
	// the forecast kill switch both produce exactly zero text.
	public class ForecastSystem : ModSystem
	{
		private bool wasDaytime = true;

		public override void OnWorldLoad() => wasDaytime = Main.dayTime;

		public override void PostUpdateWorld()
		{
			bool dusk = wasDaytime && !Main.dayTime;
			wasDaytime = Main.dayTime;
			if (!dusk)
				return;

			if (!DirectorSystem.ServerConfig.ForecastEnabled)
				return;
			if (DirectorSystem.ServerConfig.Level == HysteriaLevel.Calm)
				return;

			string line = BuildLine();
			if (line == null)
				return;
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYST-ANNOUNCE] " + line);

			if (Main.netMode == NetmodeID.Server)
			{
				ChatHelper.BroadcastChatMessage(
					NetworkText.FromLiteral(line), new Color(180, 190, 220));
			}
			else if (Main.netMode == NetmodeID.SinglePlayer)
			{
				var client = ModContent.GetInstance<HysteriaClientConfig>();
				if (client.ChattinessLevel != Chattiness.Silent)
					Main.NewText(line, new Color(180, 190, 220));
			}
		}

		private static string BuildLine()
		{
			if (Main.bloodMoon)
				return null; // vanilla already announces this, loudly

			bool fullMoon = Main.moonPhase == 0;
			bool probeComing = DirectorSystem.ProbePlannedTonight || DirectorSystem.ProbeTonight;
			bool highAttention = DirectorSystem.Attention > DirectorSystem.AttentionCap() * 0.5f;

			if (probeComing)
				return "A scout was seen near town today, so keep an eye out tonight.";
			if (fullMoon && highAttention)
				return "The moon is full tonight and the town has drawn a lot of attention, so expect company.";
			if (fullMoon)
				return "The moon is full tonight, but nothing unusual is expected.";
			if (Main.raining && highAttention)
				return "Rain is coming tonight, and enemies are harder to hear in the rain.";
			if (highAttention)
				return "The Guide thinks the wilds are paying attention to this place, and he may be right.";

			return null; // quiet night, say nothing
		}
	}
}
