using Hysteria.Common.Config;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Hysteria.Common.Systems
{
	// One announce path for every system. Silent means silent in
	// singleplayer AND multiplayer: chattiness syncs per player
	// (HysteriaPlayer), and the server sends chat only to players
	// who did not opt out, instead of broadcasting to everyone.
	public static class Announcer
	{
		public static void Announce(string line, Color color)
		{
			ModContent.GetInstance<global::Hysteria.Hysteria>()
				.Logger.Info("[HYST-ANNOUNCE] " + line);
			if (Main.netMode == NetmodeID.SinglePlayer)
			{
				var client = ModContent.GetInstance<HysteriaClientConfig>();
				if (client == null ||
					client.ChattinessLevel != Chattiness.Silent)
					Main.NewText(line, color);
			}
			else if (Main.netMode == NetmodeID.Server)
			{
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player player = Main.player[i];
					if (player == null || !player.active)
						continue;
					if (player.GetModPlayer<HysteriaPlayer>().ChattinessLevel
						== Chattiness.Silent)
						continue;
					ChatHelper.SendChatMessageToClient(
						NetworkText.FromLiteral(line), color, i);
				}
			}
		}
	}
}
