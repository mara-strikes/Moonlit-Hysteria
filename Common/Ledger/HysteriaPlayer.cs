using System;
using System.IO;
using Hysteria.Common.Config;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Hysteria.Common.Ledger
{
	// Per-player pressure: one director, per-player weights. The world
	// campaign is shared; how much the horde cares about *you* is not.
	// A weaker player can sit at low pressure next to a friend who has
	// opted into being hunted, and nobody else sees the slider.
	public class HysteriaPlayer : ModPlayer
	{
		// 0..200, mirrors the client config. 100 is normal.
		public int PersonalPressure { get; private set; } = 100;
		public Chattiness ChattinessLevel { get; private set; } = Chattiness.Vanilla;

		// Opt-in challenge mark: scouts track you, leaders focus you,
		// raid rewards improve. Two separate sources, never conflated:
		// a manual opt-in toggled by other systems (persisted per
		// character) and a slider-derived mark that exists only while
		// PersonalPressure sits at the top end. Lowering the slider
		// removes the derived mark immediately; it never sticks.
		public bool ManualChallengeMark { get; private set; }
		public bool ChallengeMark => ManualChallengeMark || PersonalPressure >= 170;

		// Grace after death: squads deprioritise you while you get
		// back on your feet. Ticks remaining.
		public int GraceTicks { get; private set; }

		// Cached capability multiplier, refreshed on a timer so the
		// director never scans inventories per frame.
		public float Capability { get; private set; } = 1f;
		private int capabilityTimer;
		private int miningTimer;

		// Stationary/idle detection for farm-friendly defaults. A player
		// who has not moved or swung in a while gets vanilla ambient
		// behaviour; their farm is not a raid target.
		public int IdleTicks { get; private set; }
		private Vector2 lastPosition;

		public string PlayerKey => Player.name;

		// The weight the director uses for targeting and budget share.
		// Handicap bends targeting, not a separate brain.
		public float TargetWeight
		{
			get
			{
				if (!Player.active || Player.dead)
					return 0f;
				float weight = PersonalPressure / 100f;
				if (ChallengeMark)
					weight *= 1.6f;
				if (GraceTicks > 0)
					weight *= 0.25f;
				if (IsIdleFarming)
					weight *= 0.1f;
				return MathHelper.Clamp(weight, 0f, 3.2f);
			}
		}

		public bool IsIdleFarming => IdleTicks > 60 * 20; // 20 seconds still

		// How much this player's loud actions feed shared Attention.
		public float AttentionWeight =>
			MathHelper.Clamp(PersonalPressure / 100f, 0.2f, 2f);

		public override void OnEnterWorld()
		{
			if (Main.myPlayer == Player.whoAmI)
				ReadClientConfig();
			lastPosition = Player.position;
		}

		private void ReadClientConfig()
		{
			var config = ModContent.GetInstance<HysteriaClientConfig>();
			if (config != null)
			{
				PersonalPressure = Math.Clamp(config.PersonalPressure, 0, 200);
				ChattinessLevel = config.ChattinessLevel;
			}
		}

		// Called when the client config slider moves mid-session
		// (HysteriaClientConfig.OnChanged), so pressure changes apply
		// immediately instead of waiting for re-entry. The derived
		// challenge mark follows the slider both ways. Sync rides
		// SendClientChanges, which compares against the client clone.
		public void ApplyPersonalPressure(int pressure)
		{
			PersonalPressure = Math.Clamp(pressure, 0, 200);
			var config = ModContent.GetInstance<HysteriaClientConfig>();
			if (config != null)
				ChattinessLevel = config.ChattinessLevel;
		}

		public void SetChallengeMark(bool marked)
		{
			ManualChallengeMark = marked;
			if (Main.netMode == NetmodeID.MultiplayerClient && Main.myPlayer == Player.whoAmI)
				SendSync(toWho: -1, fromWho: Player.whoAmI);
		}

		public override void PostUpdate()
		{
			if (GraceTicks > 0)
				GraceTicks--;

			if (Vector2.DistanceSquared(Player.position, lastPosition) > 4f
				|| Player.controlUseItem || Player.controlJump)
			{
				IdleTicks = 0;
				lastPosition = Player.position;
			}
			else
			{
				IdleTicks++;
			}

			// Mining is loud. Throttled, server-side only, small:
			// attention is a slow signal, not a per-swing meter.
			if (Main.netMode != NetmodeID.MultiplayerClient
				&& Player.controlUseItem && Player.HeldItem != null
				&& Player.HeldItem.pick > 0 && ++miningTimer >= 300)
			{
				miningTimer = 0;
				ThreatLedger.Instance?.AddAttention(0.1f, AttentionWeight);
			}

			if (++capabilityTimer >= 300)
			{
				capabilityTimer = 0;
				Capability = ThreatLedger.CapabilityMultiplier(Player);
			}
		}

		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			// Death buys breathing room, scaled by how much pressure the
			// player asked for. High pressure, short grace. That was the deal.
			float scale = PersonalPressure >= 150 ? 0.5f : PersonalPressure <= 50 ? 1.5f : 1f;
			GraceTicks = (int)(60 * 45 * scale);
		}

		// ---- persistence ------------------------------------------------

		public override void SaveData(TagCompound tag)
		{
			tag["manualChallengeMark"] = ManualChallengeMark;
		}

		public override void LoadData(TagCompound tag)
		{
			// Migrate the old single flag as a manual opt-in; the
			// slider-derived part is recomputed from pressure anyway.
			ManualChallengeMark = tag.ContainsKey("manualChallengeMark")
				? tag.GetBool("manualChallengeMark")
				: tag.GetBool("challengeMark");
		}

		// ---- sync --------------------------------------------------------
		// Client config is not synced by tModLoader, so pressure and the
		// challenge mark travel in a small packet. Integration note:
		// Hysteria.HandlePacket must route packet id 0xD0 to
		// HysteriaPlayer.HandleSyncPacket. That file is another chunk.

		public const byte SyncPacketId = 0xD0;

		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
		{
			SendSync(toWho, fromWho);
		}

		public override void CopyClientState(ModPlayer targetCopy)
		{
			var clone = (HysteriaPlayer)targetCopy;
			clone.PersonalPressure = PersonalPressure;
			clone.ManualChallengeMark = ManualChallengeMark;
			clone.ChattinessLevel = ChattinessLevel;
		}

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			var clone = (HysteriaPlayer)clientPlayer;
			if (clone.PersonalPressure != PersonalPressure
				|| clone.ManualChallengeMark != ManualChallengeMark
				|| clone.ChattinessLevel != ChattinessLevel)
			{
				SendSync(toWho: -1, fromWho: Player.whoAmI);
			}
		}

		private void SendSync(int toWho, int fromWho)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				return;
			ModPacket packet = Mod.GetPacket();
			packet.Write(SyncPacketId);
			packet.Write((byte)Player.whoAmI);
			packet.Write((short)PersonalPressure);
			packet.Write(ManualChallengeMark);
			packet.Write((byte)ChattinessLevel);
			packet.Send(toWho, fromWho);
		}

		public static void HandleSyncPacket(BinaryReader reader, int whoAmI)
		{
			int playerIndex = reader.ReadByte();
			int pressure = reader.ReadInt16();
			bool mark = reader.ReadBoolean();
			// Chattiness byte appended; tolerate older packets.
			Chattiness chattiness = Chattiness.Vanilla;
			try { chattiness = (Chattiness)reader.ReadByte(); } catch { }
			// Server only accepts a client speaking for itself. A
			// modified client must not set another player's pressure
			// or mark; server-originated relays arrive on clients,
			// where this check does not apply.
			if (Main.netMode == NetmodeID.Server && playerIndex != whoAmI)
				return;
			if (playerIndex < 0 || playerIndex >= Main.maxPlayers)
				return;
			Player player = Main.player[playerIndex];
			if (player == null || !player.active)
				return;
			var hp = player.GetModPlayer<HysteriaPlayer>();
			hp.PersonalPressure = Math.Clamp(pressure, 0, 200);
			hp.ManualChallengeMark = mark;
			hp.ChattinessLevel = chattiness;

			// Server relays so every client agrees on targeting weights.
			if (Main.netMode == NetmodeID.Server)
				hp.SendSync(toWho: -1, fromWho: whoAmI);
		}
	}
}
