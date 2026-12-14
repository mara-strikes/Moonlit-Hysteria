using System;
using Hysteria.Common.Ledger;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Hysteria.Common.Features
{
	// Tribute and truce gifts. No new item, no new tile: the beacon is
	// the town edge itself. Drop coins near your town before dusk and
	// whoever has the biggest grudge against you collects them at
	// nightfall, through ThreatLedger.OfferTribute (log-scaled, so a
	// rich player cannot buy peace in one dump). Coins only, from the
	// ground where you left them, never from storage. That is the
	// whole mechanic, and it is deliberately legible: leave money out,
	// wake up to it gone and the nights a little quieter.
	//
	// Truce gifts run the other way: a faction at truce with everyone
	// present occasionally leaves something faction-flavoured at the
	// town edge at dawn. RaidSystem already drops plain coins when it
	// skips a raid; this adds the dawn gift with flavour, capped so
	// truce is texture, not an income stream.
	public class TributeBeaconSystem : ModSystem
	{
		private int tickTimer;
		private bool collectedTonight;
		private int lastGiftDay = -100;

		// How close to the town anchor dropped coins count as tribute.
		// Generous, because nonsense layouts are towns too.
		private const float BeaconRadiusPixels = 60f * 16f;
		private const int GiftMinGapDays = 3;

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (++tickTimer < 60)
				return;
			tickTimer = 0;

			if (Main.dayTime)
			{
				collectedTonight = false;
				// Dawn gifts, once, early morning.
				if (Main.time < 3600)
					MaybeDawnGift();
				return;
			}

			// Nightfall collection, once per night.
			if (!collectedTonight && Main.time < 3600)
				collectedTonight = CollectTribute();
		}

		// Returns true when tonight is settled (collected, or nothing
		// to collect). False leaves every stack untouched and retries
		// next tick: coins are never removed before a living donor
		// exists to receive the credit.
		private bool CollectTribute()
		{
			Vector2 anchor = RaidSystem.TownAnchor();

			// Resolve the donor first. All players dead: leave the
			// offering exactly where it lies.
			Player donor = NearestPlayer(anchor);
			if (donor == null)
				return false;

			// Gather eligible stacks without mutating anything.
			var stacks = new System.Collections.Generic.List<int>();
			long totalCopper = 0;
			for (int i = 0; i < Main.maxItems; i++)
			{
				Item item = Main.item[i];
				if (item == null || !item.active || item.IsAir)
					continue;
				long value = CoinValue(item);
				if (value <= 0)
					continue;
				if (Vector2.Distance(item.Center, anchor) > BeaconRadiusPixels)
					continue;
				stacks.Add(i);
				totalCopper += value;
			}
			if (totalCopper <= 0 || stacks.Count == 0)
				return true;

			// Donor and offering both confirmed: now mutate, once.
			foreach (int i in stacks)
			{
				Main.item[i].active = false;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
			}

			ThreatLedger ledger = ThreatLedger.Instance;
			string donorKey = donor.GetModPlayer<HysteriaPlayer>().PlayerKey;

			Faction collector = Faction.Wilds;
			float worstGrudge = 0f;
			foreach (Faction faction in Enum.GetValues(typeof(Faction)))
			{
				float grudge = ledger.Of(faction).GrudgeFor(donorKey);
				if (grudge > worstGrudge)
				{
					worstGrudge = grudge;
					collector = faction;
				}
			}

			bool wasTruce = ledger.Of(collector).IsAtTruce(donorKey);
			ledger.OfferTribute(collector, donorKey, totalCopper);
			bool nowTruce = ledger.Of(collector).IsAtTruce(donorKey);

			if (nowTruce && !wasTruce)
				Announce("The tribute is gone by morning. Whatever took it seems satisfied, for now.");
			else
				Announce("The coins left by the town are gone. Someone collected.");
			return true;
		}

		private void MaybeDawnGift()
		{
			ThreatLedger ledger = ThreatLedger.Instance;
			if (ledger.DayCount - lastGiftDay < GiftMinGapDays)
				return;

			foreach (Faction faction in Enum.GetValues(typeof(Faction)))
			{
				FactionMemory mem = ledger.Of(faction);
				bool anyonePresent = false;
				bool everyoneAtTruce = true;
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player player = Main.player[i];
					if (player == null || !player.active || player.dead)
						continue;
					anyonePresent = true;
					if (!mem.IsAtTruce(player.GetModPlayer<HysteriaPlayer>().PlayerKey))
						everyoneAtTruce = false;
				}
				if (!anyonePresent || !everyoneAtTruce)
					continue;
				if (Main.rand.NextFloat() > 0.35f)
					continue;

				lastGiftDay = ledger.DayCount;
				Vector2 pos = RaidSystem.TownAnchor()
					+ new Vector2(Main.rand.Next(-240, 241), -48f);
				(int type, int stack) = GiftFor(faction);
				Item.NewItem(new EntitySource_Misc("HysteriaTruceGift"), pos, type, stack);
				Announce("Something was left at the edge of town. A gift, apparently.");
				return; // one gift per dawn, from one faction
			}
		}

		// Faction-flavoured, modest, era-safe. Weird beats valuable:
		// the point is that they thought of you, not the sell price.
		private static (int type, int stack) GiftFor(Faction faction)
		{
			bool hardmode = Main.hardMode;
			return faction switch {
				Faction.Jungle => (ItemID.JungleSpores, Main.rand.Next(2, 6)),
				Faction.Snow => (ItemID.IceBlock, Main.rand.Next(10, 31)),
				Faction.Desert => (ItemID.FossilOre, Main.rand.Next(2, 6)),
				Faction.Ocean => (ItemID.Coral, Main.rand.Next(2, 6)),
				Faction.Corruption => (ItemID.RottenChunk, Main.rand.Next(1, 4)),
				Faction.Crimson => (ItemID.Vertebrae, Main.rand.Next(1, 4)),
				Faction.Hallow => hardmode ? (ItemID.PixieDust, Main.rand.Next(2, 6)) : (ItemID.GoldCoin, 1),
				Faction.Underworld => hardmode ? (ItemID.Hellstone, Main.rand.Next(2, 6)) : (ItemID.Obsidian, Main.rand.Next(4, 11)),
				Faction.Dungeon => (ItemID.Bone, Main.rand.Next(3, 9)),
				_ => (ItemID.GoldCoin, Main.rand.Next(1, 4))
			};
		}

		private static long CoinValue(Item item)
		{
			return item.type switch {
				ItemID.CopperCoin => item.stack,
				ItemID.SilverCoin => item.stack * 100L,
				ItemID.GoldCoin => item.stack * 10000L,
				ItemID.PlatinumCoin => item.stack * 1000000L,
				_ => 0L
			};
		}

		private static Player NearestPlayer(Vector2 anchor)
		{
			Player best = null;
			float bestDist = float.MaxValue;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player == null || !player.active || player.dead)
					continue;
				float dist = Vector2.Distance(player.Center, anchor);
				if (dist < bestDist)
				{
					bestDist = dist;
					best = player;
				}
			}
			return best;
		}

		internal static void Announce(string line)
		{
			ModContent.GetInstance<global::Hysteria.Hysteria>().Logger.Info("[HYST-ANNOUNCE] " + line);
			if (Main.netMode == NetmodeID.SinglePlayer)
				Main.NewText(line, 255, 220, 160);
			else if (Main.netMode == NetmodeID.Server)
				ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(line), new Color(255, 220, 160));
		}
	}
}
