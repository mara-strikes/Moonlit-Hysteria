using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Hysteria.Common.Config;

namespace Hysteria.Common.Systems
{
	// The director paces pressure over nights. It does not spawn anything
	// itself; it decides whether tonight is a probe night, a rest night,
	// or a night somebody else already owns (blood moon, invasion, boss).
	// Server-authoritative: clients only receive state for display.
	public class DirectorSystem : ModSystem
	{
		private const int SchemaVersion = 1;
		private const int TickInterval = 60; // once a second, not per frame

		public static float Attention { get; private set; }
		public static int NightCount { get; private set; }
		public static int LastProbeNight { get; private set; } = -10;
		public static EntryArc LastProbeArc { get; private set; } = EntryArc.West;
		public static bool ProbeEscapedLastTime { get; private set; }
		public static bool ProbePlannedTonight { get; private set; }
		public static bool ProbeTonight { get; private set; }

		private int tickTimer;
		private bool wasDaytime = true;

		public static HysteriaServerConfig ServerConfig =>
			ModContent.GetInstance<HysteriaServerConfig>();

		// Reset in ClearWorld, not OnWorldLoad: LoadWorldData runs
		// before OnWorldLoad, so zeroing there wipes saved state.
		public override void ClearWorld()
		{
			Attention = 0f;
			NightCount = 0;
			LastProbeNight = -10;
			LastProbeArc = EntryArc.West;
			ProbeEscapedLastTime = false;
			ProbePlannedTonight = false;
			ProbeTonight = false;
		}

		public override void OnWorldLoad()
		{
			ProbePlannedTonight = false;
			wasDaytime = Main.dayTime;
			TownAnchor.Refresh();
		}

		public override void PostUpdateWorld()
		{
			// Dusk transition: a new night begins, decide what kind it is.
			if (wasDaytime && !Main.dayTime)
			{
				NightCount++;
				PlanNight();
			}
			wasDaytime = Main.dayTime;

			if (++tickTimer < TickInterval)
				return;
			tickTimer = 0;

			TownAnchor.Refresh();

			// Attention decays. Faster during the day, faster still when
			// the town is small and nothing loud is happening. Peaceful
			// building is supposed to calm the world down, not feed it.
			float decay = Main.dayTime ? 0.03f : 0.01f; // per second; soft enough that town/loud inputs can reach threshold
			Attention = Utils.Clamp(Attention - decay, 0f, AttentionCap());

			// A lived-in town is mildly interesting to the wilds.
			if (!Main.dayTime && TownAnchor.HasTown)
				Attention = Utils.Clamp(Attention + TownAnchor.HousedNpcCount * 0.01f, 0f, AttentionCap());

			if (ProbePlannedTonight && Main.netMode != NetmodeID.MultiplayerClient)
			{
				ProbePlannedTonight = false;
				ProbeTonight = true;
				ProbeSystem.SpawnProbe(ChooseArc());
			}
		}

		private void PlanNight()
		{
			ProbePlannedTonight = false;
			ProbeTonight = false;

			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!ServerConfig.ProbesEnabled || ServerConfig.Level == HysteriaLevel.Calm)
				return;

			// One night, one owner. Blood moons, eclipses, and invasions
			// already have the stage; we do not pile on.
			if (Main.bloodMoon || Main.eclipse || Main.invasionType != InvasionID.None)
				return;

			// Rest nights are guaranteed: never probe two nights running,
			// and higher levels only shorten the gap, never remove it.
			int minGap = ServerConfig.Level == HysteriaLevel.Hysteria ? 2 : 3;
			if (NightCount - LastProbeNight < minGap)
				return;

			// Nobody home, nobody to scout. Early game stays quiet until
			// the player actually has a town worth watching.
			if (!TownAnchor.HasTown)
				return;

			float threshold = ServerConfig.Level switch
			{
				HysteriaLevel.Frenzy => 8f,
				HysteriaLevel.Hysteria => 5f,
				_ => 14f // Stirring
			};

			if (Attention >= threshold)
			{
				ProbePlannedTonight = true;
				ProbeTonight = true;
			}
		}

		// Rotate arcs, and lean away from the arc the player just defended.
		// Killing the scout is counterplay: the next probe comes from
		// somewhere else, not with more health.
		private EntryArc ChooseArc()
		{
			EntryArc[] arcs = { EntryArc.West, EntryArc.East, EntryArc.Above, EntryArc.Below };
			EntryArc pick = arcs[Main.rand.Next(arcs.Length)];
			if (pick == LastProbeArc)
				pick = arcs[(System.Array.IndexOf(arcs, pick) + 1) % arcs.Length];
			return pick;
		}

		// Era caps the band. A rich new player is rich, not capable, and
		// must not read as endgame to the director.
		public static float AttentionCap() => Main.hardMode ? 100f : 40f;

		// Other systems report loud actions here (boss kills, farming,
		// mining). Amounts are small; attention is a slow signal.
		public static void AddAttention(float amount)
		{
			Attention = Utils.Clamp(Attention + amount, 0f, AttentionCap());
		}

		public static void RecordProbeOutcome(EntryArc arc, bool escaped)
		{
			LastProbeNight = NightCount;
			LastProbeArc = arc;
			ProbeEscapedLastTime = escaped;
			// An escaped scout means they know the layout now. A dead one
			// means the town is alert. Either way attention settles a bit.
			Attention = Utils.Clamp(Attention * (escaped ? 0.7f : 0.5f), 0f, AttentionCap());
		}

		public override void SaveWorldData(TagCompound tag)
		{
			tag["schema"] = SchemaVersion;
			tag["attention"] = Attention;
			tag["nightCount"] = NightCount;
			tag["lastProbeNight"] = LastProbeNight;
			tag["lastProbeArc"] = (int)LastProbeArc;
			tag["probeEscaped"] = ProbeEscapedLastTime;
		}

		public override void LoadWorldData(TagCompound tag)
		{
			Attention = tag.GetFloat("attention");
			NightCount = tag.GetInt("nightCount");
			LastProbeNight = tag.ContainsKey("lastProbeNight") ? tag.GetInt("lastProbeNight") : -10;
			LastProbeArc = (EntryArc)tag.GetInt("lastProbeArc");
			ProbeEscapedLastTime = tag.GetBool("probeEscaped");
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(Attention);
			writer.Write(NightCount);
			writer.Write(LastProbeNight);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Attention = reader.ReadSingle();
			NightCount = reader.ReadInt32();
			LastProbeNight = reader.ReadInt32();
		}
	}
}
