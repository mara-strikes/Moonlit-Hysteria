using System.Diagnostics;
using Terraria;
using Terraria.ModLoader;

namespace Hysteria.Common.Systems
{
	// Frame-budget guard. Base game + 100 mods already lag; this mod
	// must be the first thing to get out of the way, not the last.
	// Ambient scans (town life, critter threat refresh) are shed when
	// recent frames run long; gameplay systems (steer, morale, raids)
	// are never shed, they are cheap and load-bearing.
	public class PerfSystem : ModSystem
	{
		private static readonly Stopwatch Watch = Stopwatch.StartNew();
		private static long lastMs;
		private static float frameMsEma = 16.7f;

		/// True when frames are running long: skip ambient scans.
		public static bool Degraded => frameMsEma > 22f;

		public static float FrameMsEma => frameMsEma;

		public override void PostUpdateEverything()
		{
			long now = Watch.ElapsedMilliseconds;
			long delta = now - lastMs;
			lastMs = now;
			if (delta > 0 && delta < 1000)
				frameMsEma = frameMsEma * 0.95f + delta * 0.05f;
		}

		/// Ambient work gate: run at most every interval ticks, and
		/// half as often again while degraded.
		public static bool AmbientDue(int interval)
		{
			int effective = Degraded ? interval * 2 : interval;
			return Main.GameUpdateCount % (ulong)effective == 0;
		}
	}
}
