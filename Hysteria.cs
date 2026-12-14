using System.IO;
using Hysteria.Common.Features;
using Hysteria.Common.Ledger;
using Terraria.ModLoader;

namespace Hysteria
{
	public class Hysteria : Mod
	{
		public override object Call(params object[] args) => ModCallApi.HandleCall(args);

		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			byte packetId = reader.ReadByte();
			switch (packetId)
			{
				case HysteriaPlayer.SyncPacketId:
					HysteriaPlayer.HandleSyncPacket(reader, whoAmI);
					break;
			}
		}
	}
}
