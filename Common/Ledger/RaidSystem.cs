using System;
using System.Collections.Generic;
using Hysteria.Common.Config;
using Microsoft.Xna.Framework;
using Hysteria.Common.Systems;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Hysteria.Common.Ledger
{
	// Raids: one director, server-side. Composition, entry arc, and
	// timing adapt from the ThreatLedger, capped and telegraphed the
	// night before they bite. No griefing, ever: this system never
	// touches a tile. Raids threaten players and town NPCs, not
	// storage, wiring, or builds.
	public class RaidSystem : ModSystem
	{
		private int tickTimer;
		private int lastRaidDay = -100;
		private int telegraphedDay = -100;
		private Faction? scheduledFaction;
		private EntryArc scheduledArc;

		// References, not indices: NPC slots get reused after death,
		// and an index-based leader check reads a fresh spawn as the
		// leader still being alive.
		private readonly List<NPC> squad = new List<NPC>();
		private NPC leaderNpc;
		private Faction activeFaction;
		private Vector2 anchor;
		private int squadSpawned;
		private int squadKilled;
		private int wavesLeft;
		private int waveTimer;
		private bool raidActive;
		private bool retreating;
		private bool leaderEscapedPending;
		private bool wasDayTime = true;
		private bool boughtOff;

		// Authoritative raid lifecycle for observer systems. Polling
		// for zero raid NPCs false-fires in wave gaps and buy-off
		// despawn windows; raid id + active flag do not.
		public static bool IsRaidActive { get; private set; }
		public static int RaidId { get; private set; }
		public static int LastSpawned { get; private set; }
		public static int LastKilled { get; private set; }
		public static bool LastBoughtOff { get; private set; }

		private static readonly string[] LeaderNames = {
			"Ghorza", "Marn", "Skell", "Vess", "Torga", "Hask",
			"Rill", "Odma", "Fenwick", "Sarka", "Bramm", "Ysolde"
		};

		// Vanilla seed pools by faction and role. The classifier chunk
		// generalises this to modded enemies; until then raids use
		// enemies we understand, ambient modded enemies are left alone.
		private static readonly Dictionary<Faction, (short[] melee, short[] ranged, short[] flyer)> Pools =
			new Dictionary<Faction, (short[], short[], short[])>
		{
			[Faction.Wilds] = (
				new[] { NPCID.Zombie, NPCID.Skeleton, NPCID.GoblinPeon, NPCID.GoblinWarrior },
				new[] { NPCID.SkeletonArcher, NPCID.GoblinArcher },
				new[] { NPCID.DemonEye, NPCID.CaveBat }),
			[Faction.Corruption] = (
				new[] { NPCID.CorruptSlime, NPCID.Slimer },
				new[] { NPCID.Corruptor },
				new[] { NPCID.EaterofSouls }),
			[Faction.Crimson] = (
				new[] { NPCID.FaceMonster, NPCID.BloodCrawler, NPCID.Crimslime },
				new[] { NPCID.BloodJelly },
				new[] { NPCID.Crimera }),
			[Faction.Jungle] = (
				new[] { NPCID.ManEater, NPCID.Derpling },
				new[] { NPCID.Hornet },
				new[] { NPCID.JungleBat, NPCID.Hornet }),
			[Faction.Snow] = (
				new[] { NPCID.IceSlime, NPCID.SnowFlinx, NPCID.UndeadViking },
				new[] { NPCID.SpikedIceSlime },
				new[] { NPCID.IceBat }),
			[Faction.Desert] = (
				new[] { NPCID.SandSlime, NPCID.Antlion },
				new[] { NPCID.Antlion },
				new[] { NPCID.Vulture }),
			[Faction.Ocean] = (
				new[] { NPCID.Crab },
				new[] { NPCID.Squid },
				new[] { NPCID.Shark }),
			[Faction.Underworld] = (
				new[] { NPCID.LavaSlime },
				new[] { NPCID.FireImp },
				new[] { NPCID.Hellbat, NPCID.Demon }),
			[Faction.Hallow] = (
				new[] { NPCID.Unicorn, NPCID.IlluminantSlime },
				new[] { NPCID.Gastropod },
				new[] { NPCID.Pixie, NPCID.IlluminantBat }),
			[Faction.Dungeon] = (
				new[] { NPCID.AngryBones, NPCID.DungeonSlime },
				new[] { NPCID.DarkCaster },
				new[] { NPCID.CursedSkull })
		};

		// Transient raid state must not leak between worlds: a raid
		// or forecast from world A is meaningless in world B, and a
		// stale lastRaidDay against B's younger DayCount would
		// suppress raids there for days.
		public override void ClearWorld()
		{
			ResetTransient();
			lastRaidDay = -100;
		}

		public override void OnWorldUnload()
		{
			ResetTransient();
			lastRaidDay = -100;
		}

		private void ResetTransient()
		{
			tickTimer = 0;
			telegraphedDay = -100;
			scheduledFaction = null;
			squad.Clear();
			leaderNpc = null;
			anchor = Vector2.Zero;
			squadSpawned = 0;
			squadKilled = 0;
			wavesLeft = 0;
			waveTimer = 0;
			raidActive = false;
			retreating = false;
			leaderEscapedPending = false;
			boughtOff = false;
			IsRaidActive = false;
		}

		// LoadWorldData has already restored the ledger by now, so
		// the global cooldown resumes from this world's own history:
		// the most recent faction raid day. Reloading a world during
		// cooldown keeps the cooldown; a fresh world starts clear.
		public override void OnWorldLoad()
		{
			ResetTransient();
			lastRaidDay = -100;
			ThreatLedger ledger = ThreatLedger.Instance;
			if (ledger?.Factions != null)
			{
				foreach (FactionMemory mem in ledger.Factions.Values)
					lastRaidDay = Math.Max(lastRaidDay, mem.LastRaidDay);
			}
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (++tickTimer < 30)
				return;
			tickTimer = 0;

			var config = ModContent.GetInstance<HysteriaServerConfig>();
			if (config == null || config.Level == HysteriaLevel.Calm)
			{
				// A schedule made before Calm must not launch stale
				// when the level is raised again later.
				scheduledFaction = null;
				wasDayTime = Main.dayTime;
				return;
			}

			ThreatLedger ledger = ThreatLedger.Instance;

			// Dawn: any unlaunched schedule is stale (its night is
			// over). Truce gifts are TributeBeaconSystem's dawn path.
			if (Main.dayTime && !wasDayTime)
			{
				scheduledFaction = null;
			}
			wasDayTime = Main.dayTime;

			// Dusk: decide tonight, telegraph it plainly. One night,
			// one owner: blood moons, eclipses, invasions, and bosses
			// already own their nights, we do not pile on.
			if (Main.dayTime && Main.time > 47000 && telegraphedDay != ledger.DayCount)
			{
				telegraphedDay = ledger.DayCount;
				scheduledFaction = DecideTonight(config, ledger);
				if (scheduledFaction.HasValue)
				{
					scheduledArc = ledger.PreferredArc(scheduledFaction.Value);
					Announce(TelegraphLine(scheduledFaction.Value, scheduledArc, ledger));
				}
			}

			// Nightfall: the scheduled raid arrives, or the schedule
			// dies. It never launches a night late: if a raid is
			// still active, the window has passed, an event owns
			// the night, or the rest-gap no longer holds, cancel
			// without consuming cooldown (lastRaidDay is only set
			// in StartRaid) and without rewards.
			if (scheduledFaction.HasValue && !Main.dayTime)
			{
				if (Main.time >= 3600 || raidActive || NightExcluded()
					|| ledger.DayCount - lastRaidDay < MinGap(config))
					scheduledFaction = null;
				else
				{
					StartRaid(config, ledger, scheduledFaction.Value, scheduledArc);
					scheduledFaction = null;
				}
			}

			if (raidActive)
				UpdateRaid(ledger);
		}

		private static int MinGap(HysteriaServerConfig config) => config.Level switch {
			HysteriaLevel.Stirring => 4,
			HysteriaLevel.Frenzy => 3,
			_ => 2
		};

		private Faction? DecideTonight(HysteriaServerConfig config, ThreatLedger ledger)
		{
			if (NightExcluded())
				return null;

			// Rest nights are guaranteed. Frequency scales with level,
			// never below one clear night between raids.
			// DayCount increments once at dawn, so a gap of 2 is the
			// minimum that guarantees one full clear night between
			// raid nights at every level, Hysteria included.
			int minGap = MinGap(config);
			if (ledger.DayCount - lastRaidDay < minGap)
				return null;

			// Attention gates raids, on the unified director scale
			// (cap 40 pre-hardmode). Thresholds sit above the probe
			// thresholds (14/8/5) so scouts precede raids, and are
			// reachable from town presence plus normal killing.
			float threshold = config.Level switch {
				HysteriaLevel.Stirring => 18f,
				HysteriaLevel.Frenzy => 12f,
				_ => 7f
			};
			if (ledger.Attention < threshold)
				return null;

			// The faction with the biggest grudge against anyone present
			// comes calling. Era gates who is organised enough to raid.
			Faction? best = null;
			float bestScore = 0f;
			foreach (Faction faction in Enum.GetValues(typeof(Faction)))
			{
				if (!FactionAvailable(faction))
					continue;
				FactionMemory mem = ledger.Of(faction);
				if (ledger.DayCount - mem.LastRaidDay < minGap)
					continue;

				float score = 10f + Main.rand.NextFloat(0f, 15f) - mem.Fear * 0.3f;
				bool everyoneAtTruce = true;
				bool anyonePresent = false;
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player player = Main.player[i];
					if (player == null || !player.active || player.dead)
						continue;
					anyonePresent = true;
					var hp = player.GetModPlayer<HysteriaPlayer>();
					score += mem.GrudgeFor(hp.PlayerKey) * hp.TargetWeight;
					if (!mem.IsAtTruce(hp.PlayerKey))
						everyoneAtTruce = false;
				}
				if (!anyonePresent)
					return null;
				if (everyoneAtTruce)
				{
					MaybeLeaveGift(faction);
					continue;
				}
				if (score > bestScore)
				{
					bestScore = score;
					best = faction;
				}
			}
			return best;
		}

		private static bool FactionAvailable(Faction faction)
		{
			Era era = ThreatLedger.CurrentEra();
			switch (faction)
			{
				case Faction.Hallow:
				case Faction.Underworld:
					return Main.hardMode;
				case Faction.Dungeon:
					return NPC.downedBoss3;
				case Faction.Corruption:
					return WorldGen.crimson == false;
				case Faction.Crimson:
					return WorldGen.crimson;
				default:
					return era >= Era.PreBoss;
			}
		}

		// One night, one owner. Shared by dusk scheduling and
		// nightfall launch so the two can never disagree.
		private static bool NightExcluded()
		{
			return Main.bloodMoon || Main.eclipse
				|| Main.invasionType > 0 || AnyBossActive();
		}

		private static bool AnyBossActive()
		{
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active && npc.boss)
					return true;
			}
			return false;
		}

		// Town anchor from signals vanilla trusts: where town NPCs
		// actually live. Nonsense layouts count. No town: world spawn.
		public static Vector2 TownAnchor()
		{
			Vector2 sum = Vector2.Zero;
			int count = 0;
			for (int i = 0; i < Main.maxNPCs; i++)
			{
				NPC npc = Main.npc[i];
				if (npc != null && npc.active && npc.townNPC && !npc.homeless)
				{
					// Home tile, not current position: sky-base NPCs
					// fall, underground NPCs wander, the town is
					// where they live, not where they ended up.
					sum += new Vector2(npc.homeTileX * 16f, npc.homeTileY * 16f);
					count++;
				}
			}
			if (count > 0)
				return sum / count;
			return new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);
		}

		// Era-capped budget in composition points. Capability and
		// per-player weights shift it inside the band; fear shrinks it.
		private int RaidBudget(HysteriaServerConfig config, ThreatLedger ledger, Faction faction)
		{
			int eraBase = ThreatLedger.CurrentEra() switch {
				Era.PreBoss => 8,
				Era.Probing => 14,
				Era.Hardmode => 24,
				Era.PostPlantera => 34,
				_ => 44
			};
			float levelMult = config.Level switch {
				HysteriaLevel.Stirring => 0.8f,
				HysteriaLevel.Frenzy => 1.15f,
				_ => 1.4f
			};

			float playerShare = 0f;
			float capability = 0f;
			int present = 0;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player == null || !player.active)
					continue;
				var hp = player.GetModPlayer<HysteriaPlayer>();
				playerShare += hp.TargetWeight;
				capability += hp.Capability;
				present++;
			}
			if (present == 0)
				return 0;
			capability /= present;
			// Extra players add share, with diminishing returns, and a
			// low-pressure player adds almost nothing. That is the point.
			float shareMult = 0.6f + 0.4f * (float)Math.Sqrt(Math.Max(0.1f, playerShare));

			FactionMemory mem = ledger.Of(faction);
			float fearMult = 1f - Math.Min(0.4f, mem.Fear / 250f);

			int budget = (int)(eraBase * levelMult * shareMult * capability * fearMult * Features.DefenceSystem.BudgetMultiplier * Features.Presets.Current.RaidBudgetMultiplier);
			return Math.Clamp(budget, 4, 90);
		}

		private void StartRaid(HysteriaServerConfig config, ThreatLedger ledger, Faction faction, EntryArc arc)
		{
			int budget = RaidBudget(config, ledger, faction);
			if (budget <= 0)
				return;

			anchor = TownAnchor();
			activeFaction = faction;
			squad.Clear();
			leaderNpc = null;
			squadSpawned = 0;
			squadKilled = 0;
			retreating = false;
			leaderEscapedPending = false;
			boughtOff = false;
			raidActive = true;
			IsRaidActive = true;
			RaidId++;
			lastRaidDay = ledger.DayCount;
			ledger.Of(faction).LastRaidDay = ledger.DayCount;

			// Two or three waves, so the night has a shape instead of
			// one blob. Leader arrives with the first wave.
			wavesLeft = budget > 26 ? 3 : 2;
			waveTimer = 25; // ~12.5s before wave two, same as later waves
			SpawnWave(ledger, faction, arc, budget / wavesLeft, withLeader: true);
			wavesLeft--;
		}

		private void SpawnWave(ThreatLedger ledger, Faction faction, EntryArc arc, int points, bool withLeader)
		{
			if (!Pools.TryGetValue(faction, out var pool))
				pool = Pools[Faction.Wilds];
			var (meleeKnob, rangedKnob, flyerKnob) = ledger.CompositionKnobs(faction);

			// Base mix, shifted by the capped knobs. Melee 2pts,
			// ranged 3pts, flyer 3pts, leader 6pts.
			float meleeWeight = 0.5f * meleeKnob;
			float rangedWeight = 0.3f * rangedKnob;
			float flyerWeight = 0.2f * flyerKnob;
			// Sky town: ground squads fall to the surface and never
			// arrive. Factions are not stupid; they send wings.
			if (anchor.Y < Main.worldSurface * 16f - 60f * 16f)
				flyerWeight *= 4f;
			float totalWeight = meleeWeight + rangedWeight + flyerWeight;

			if (withLeader)
			{
				int leaderType = pool.melee[Main.rand.Next(pool.melee.Length)];
				SpawnRaidNPC(ledger, faction, arc, leaderType, isLeader: true);
				points -= 6;
			}

			int guard = 0;
			while (points > 0 && guard++ < 60)
			{
				float roll = Main.rand.NextFloat() * totalWeight;
				int type;
				int cost;
				if (roll < meleeWeight) { type = pool.melee[Main.rand.Next(pool.melee.Length)]; cost = 2; }
				else if (roll < meleeWeight + rangedWeight) { type = pool.ranged[Main.rand.Next(pool.ranged.Length)]; cost = 3; }
				else { type = pool.flyer[Main.rand.Next(pool.flyer.Length)]; cost = 3; }
				if (cost > points && points < 3)
					break;
				SpawnRaidNPC(ledger, faction, arc, type, isLeader: false);
				points -= cost;
			}
		}

		private int SpawnRaidNPC(ThreatLedger ledger, Faction faction, EntryArc arc, int type, bool isLeader)
		{
			Vector2 pos = anchor + arc switch {
				EntryArc.West => new Vector2(-950f, -120f),
				EntryArc.East => new Vector2(950f, -120f),
				EntryArc.Above => new Vector2(Main.rand.Next(-300, 300), -750f),
				_ => new Vector2(Main.rand.Next(-300, 300), 750f)
			};
			pos.X += Main.rand.Next(-80, 80);
			pos.Y += Main.rand.Next(-60, 60);
			pos = FindOpenSpawn(pos);

			int index = NPC.NewNPC(new EntitySource_SpawnNPC(), (int)pos.X, (int)pos.Y, type);
			if (index < 0 || index >= Main.maxNPCs)
				return -1;
			NPC npc = Main.npc[index];
			var raid = npc.GetGlobalNPC<RaidNPC>();
			raid.IsRaid = true;
			raid.IsLeader = isLeader;
			raid.Faction = faction;
			raid.Anchor = anchor;
			// Raid squads spawn far from town; vanilla despawn would
			// eat them before they arrive.
			npc.despawnEncouraged = false;
			npc.timeLeft = 60 * 60 * 10;
			squad.Add(npc);
			if (isLeader)
				leaderNpc = npc;
			squadSpawned++;

			if (isLeader)
				TagLeader(ledger, faction, npc);
			npc.netUpdate = true;
			return index;
		}

		// Underground towns and below-arcs spawn inside solid ground
		// otherwise, and a squad stuck in rock is not a raid. Scan
		// upward, then in widening rings, for open space.
		internal static Vector2 FindOpenSpawn(Vector2 pos)
		{
			bool Solid(Vector2 p)
			{
				int x = (int)(p.X / 16f), y = (int)(p.Y / 16f);
				if (x < 1 || y < 1 || x >= Main.maxTilesX - 1 || y >= Main.maxTilesY - 1)
					return true;
				Tile t = Main.tile[x, y];
				return t != null && t.HasTile && Main.tileSolid[t.TileType];
			}
			if (!Solid(pos))
				return pos;
			for (int r = 1; r <= 40; r++)
			{
				for (int dx = -r; dx <= r; dx += Math.Max(1, r / 2))
				{
					var up = pos + new Vector2(dx * 16f, -r * 16f);
					if (!Solid(up)) return up;
					var side = pos + new Vector2(dx * 16f, 0f);
					if (!Solid(side)) return side;
				}
			}
			return pos;
		}

		// Nemesis-lite tagging: a returning name if the faction has one,
		// a fresh name if not. Slightly bigger, tougher, same damage.
		// The fantasy is recognition, not a stat wall.
		private void TagLeader(ThreatLedger ledger, Faction faction, NPC npc)
		{
			LeaderRecord leader = ledger.Of(faction).Leader;
			if (!leader.Alive || string.IsNullOrEmpty(leader.Name))
			{
				leader.Name = LeaderNames[Main.rand.Next(LeaderNames.Length)];
				leader.Scars = 0;
				leader.RaidsSurvived = 0;
				leader.Alive = true;
			}
			npc.GivenName = leader.Scars > 0
				? $"{leader.Name} the Scarred"
				: leader.Name;
			npc.scale *= 1.15f;
			npc.lifeMax = (int)(npc.lifeMax * 1.5f);
			npc.life = npc.lifeMax;
			npc.knockBackResist = Math.Max(npc.knockBackResist, 0.5f);

			if (!string.IsNullOrEmpty(leader.GrudgePlayerKey))
				Announce($"{leader.Name} is back, and still remembers {leader.GrudgePlayerKey}.");
		}

		private void UpdateRaid(ThreatLedger ledger)
		{
			int alive = 0;
			bool leaderAlive = false;
			foreach (NPC npc in squad)
			{
				if (npc != null && npc.active && npc.life > 0
					&& npc.GetGlobalNPC<RaidNPC>().IsRaid)
				{
					alive++;
					if (npc == leaderNpc)
						leaderAlive = true;
				}
			}

			if (wavesLeft > 0 && --waveTimer <= 0)
			{
				waveTimer = 25; // UpdateRaid runs every 30 ticks: ~12.5s between waves
				int budget = RaidBudget(ModContent.GetInstance<HysteriaServerConfig>(), ledger, activeFaction);
				SpawnWave(ledger, activeFaction, ledger.PreferredArc(activeFaction),
					Math.Max(6, budget / 3), withLeader: false);
				wavesLeft--;
				return;
			}

			// Morale: leader dead or squad mauled, the rest break and
			// run. Fleeing is information: the fight is won, and what
			// escapes carries the memory home.
			if (!retreating && squadSpawned >= 4
				&& (!leaderAlive || alive <= squadSpawned * 0.35f))
			{
				retreating = true;
				wavesLeft = 0; // no fresh wave after the break
				foreach (NPC npc in squad)
				{
					if (npc != null && npc.active && npc.GetGlobalNPC<RaidNPC>().IsRaid)
						npc.GetGlobalNPC<RaidNPC>().Retreating = true;
				}
				Announce("The raid is breaking off, and the survivors will remember this.");
			}

			if (alive == 0 && wavesLeft <= 0)
				EndRaid(ledger);
		}

		private void EndRaid(ThreatLedger ledger)
		{
			raidActive = false;
			IsRaidActive = false;
			LastSpawned = squadSpawned;
			LastKilled = squadKilled;
			LastBoughtOff = boughtOff;
			FactionMemory mem = ledger.Of(activeFaction);
			// Escape is recorded explicitly at retreat despawn
			// (NoteLeaderEscaped) because EndRaid only runs once
			// no squad member is live, by which time an escaped
			// leader is long inactive. Consumed exactly once.
			bool leaderEscaped = leaderEscapedPending
				|| (leaderNpc != null && leaderNpc.active
					&& leaderNpc.GetGlobalNPC<RaidNPC>().IsLeader);
			leaderEscapedPending = false;

			if (leaderEscaped)
			{
				// The leader lives, scarred, holding a grudge against
				// whoever mauled the squad hardest.
				mem.Leader.Alive = true;
				mem.Leader.Scars++;
				mem.Leader.RaidsSurvived++;
				string worst = null;
				float worstGrudge = 0f;
				foreach (var pair in mem.Grudge)
				{
					if (!string.IsNullOrEmpty(pair.Key) && pair.Value > worstGrudge)
					{
						worstGrudge = pair.Value;
						worst = pair.Key;
					}
				}
				if (worst != null)
					mem.Leader.GrudgePlayerKey = worst;
				if (leaderNpc != null)
					leaderNpc.active = false;
			}

			// A defended town pays out. Raids are a loop, not a tax.
			if (squadKilled >= Math.Max(2, squadSpawned / 2))
			{
				int coins = 2000 + squadKilled * 350;
				bool marked = false;
				for (int i = 0; i < Main.maxPlayers; i++)
				{
					Player player = Main.player[i];
					if (player != null && player.active
						&& player.GetModPlayer<HysteriaPlayer>().ChallengeMark)
						marked = true;
				}
				if (marked)
					coins = (int)(coins * 1.5f);
				Item.NewItem(new EntitySource_Misc("HysteriaRaidReward"),
					anchor, ItemID.GoldCoin, Math.Max(1, coins / 10000));
				Announce("The town held, and the raiders left some coin behind.");
			}

			ledger.AddAttention(-6f);
			squad.Clear();
			leaderNpc = null;
		}

		private void MaybeLeaveGift(Faction faction)
		{
			// No gift here: TributeBeaconSystem's dawn gift is the
			// single truce-gift path. Two independent rolls stacked
			// into a near-guaranteed payout.
		}

		private string TelegraphLine(Faction faction, EntryArc arc, ThreatLedger ledger)
		{
			string who = faction switch {
				Faction.Wilds => "Something out in the wilds",
				Faction.Corruption => "The corruption",
				Faction.Crimson => "The crimson",
				Faction.Jungle => "The jungle",
				Faction.Snow => "Things from the snow",
				Faction.Desert => "Things from the desert",
				Faction.Ocean => "Things from the ocean",
				Faction.Underworld => "Things from below",
				Faction.Hallow => "The hallow",
				_ => "The dungeon"
			};
			string where = arc switch {
				EntryArc.West => "from the west",
				EntryArc.East => "from the east",
				EntryArc.Above => "from above",
				_ => "from below"
			};
			string verb = who.StartsWith("Things") ? "are" : "is";
			string line = $"{who} {verb} coming {where} tonight.";
			string hint = ledger.AdaptationHint(faction);
			if (hint != null)
				line += " " + hint;
			return line;
		}

		internal static void Announce(string line) =>
			Announcer.Announce(line, new Color(255, 220, 160));

		internal void NoteBuyOff()
		{
			if (!raidActive || boughtOff)
				return;
			boughtOff = true;
			retreating = true;
			wavesLeft = 0;
			foreach (NPC npc in squad)
			{
				if (npc != null && npc.active && npc.GetGlobalNPC<RaidNPC>().IsRaid)
					npc.GetGlobalNPC<RaidNPC>().Retreating = true;
			}
		}

		internal void NoteSquadKill()
		{
			squadKilled++;
		}

		internal void NoteLeaderEscaped()
		{
			if (raidActive)
				leaderEscapedPending = true;
		}

		internal void NoteLeaderDied()
		{
			// Killed during retreat: no survival credit, even if
			// an escape was somehow already recorded.
			leaderEscapedPending = false;
		}
	}

	// Raid squad behaviour plus the kill bookkeeping that feeds the
	// ledger. Steer, don't drive: capped velocity bias in PostAI,
	// vanilla AI keeps the wheel, npc.ai[] is never written.
	public class RaidNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public bool IsRaid;
		public bool IsLeader;
		public bool Retreating;
		public Faction Faction = Faction.Wilds;

		internal Vector2 Anchor;
		private int retreatTicks;
		private int stuckTicks;
		private string lastHitterKey;
		private DamageClass lastDamageClass;
		private int lastHitTick = -100000;
		private int retargetTimer;

		public override bool CheckActive(NPC npc)
		{
			if (!IsRaid || Retreating)
				return true;
			npc.despawnEncouraged = false;
			npc.timeLeft = 60 * 60 * 10;
			return false;
		}

		public override void PostAI(NPC npc)
		{
			if (!IsRaid || npc.boss)
				return;
			// Stuck in solid ground (underground arcs): rescue to
			// open space toward town instead of sitting in rock.
			{
				int tx = (int)(npc.Center.X / 16f), ty = (int)(npc.Center.Y / 16f);
				bool solid = tx > 0 && ty > 0 && tx < Main.maxTilesX && ty < Main.maxTilesY
					&& Main.tile[tx, ty] != null && Main.tile[tx, ty].HasTile
					&& Main.tileSolid[Main.tile[tx, ty].TileType];
				if (solid && ++stuckTicks > 180)
				{
					stuckTicks = 0;
					npc.Center = RaidSystem.FindOpenSpawn(
						Vector2.Lerp(npc.Center, Anchor, 0.5f));
					npc.velocity = Vector2.Zero;
					npc.netUpdate = true;
				}
				else if (!solid)
					stuckTicks = 0;
			}
			if (!Retreating)
			{
				npc.despawnEncouraged = false;
				if (npc.timeLeft < 60 * 60)
					npc.timeLeft = 60 * 60 * 10;
			}

			if (Retreating)
			{
				retreatTicks++;
				Vector2 away = npc.Center - Anchor;
				if (away.LengthSquared() < 1f)
					away = new Vector2(npc.direction, -0.3f);
				away.Normalize();
				Vector2 desired = away * Math.Max(3f, npc.velocity.Length());
				npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.08f);
				// Clean despawn once clear of town, or after a 20s
				// retreat. No chase across the map, and a stuck
				// survivor must not block EndRaid forever.
				if (Vector2.DistanceSquared(npc.Center, Anchor) > 1600f * 1600f
					|| retreatTicks > 60 * 20)
				{
					if (IsLeader)
						ModContent.GetInstance<RaidSystem>()?.NoteLeaderEscaped();
					npc.active = false;
				}
				return;
			}

			// Advance on the town when far out. Some vanilla types
			// (antlions, slimes) will happily sit where they spawned
			// forever; a raid that never arrives is not a raid.
			// Capped bias only, vanilla AI still drives in close.
			float distToAnchor = Vector2.Distance(npc.Center, Anchor);
			if (distToAnchor > 30f * 16f)
			{
				Vector2 toward = Anchor - npc.Center;
				toward.Normalize();
				Vector2 desired = toward * Math.Max(2.5f, npc.velocity.Length());
				npc.velocity = Vector2.Lerp(npc.velocity, desired, 0.05f);
			}

			// Target preference bends toward high-pressure and marked
			// players, away from grace and idle farmers. Re-rolled on a
			// timer, weighted, never a hard lock.
			if (++retargetTimer >= 120)
			{
				retargetTimer = 0;
				int pick = PickTarget(npc);
				if (pick >= 0)
					npc.target = pick;
			}
		}

		private int PickTarget(NPC npc)
		{
			float total = 0f;
			float[] weights = new float[Main.maxPlayers];
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				Player player = Main.player[i];
				if (player == null || !player.active || player.dead)
					continue;
				var hp = player.GetModPlayer<HysteriaPlayer>();
				float weight = hp.TargetWeight;
				// A leader with a grudge prefers that player. Personal.
				if (IsLeader)
				{
					string grudge = ThreatLedger.Instance.Of(Faction).Leader.GrudgePlayerKey;
					if (!string.IsNullOrEmpty(grudge) && grudge == hp.PlayerKey)
						weight *= 2f;
				}
				// Distance still matters; they are not teleporting.
				float dist = Vector2.Distance(npc.Center, player.Center);
				weight *= 1200f / (1200f + dist);
				weights[i] = weight;
				total += weight;
			}
			if (total <= 0f)
				return -1;
			float roll = Main.rand.NextFloat() * total;
			for (int i = 0; i < Main.maxPlayers; i++)
			{
				roll -= weights[i];
				if (roll <= 0f && weights[i] > 0f)
					return i;
			}
			return -1;
		}

		public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone)
		{
			lastHitterKey = player.name;
			lastDamageClass = item.DamageType;
			lastHitTick = (int)Main.GameUpdateCount;
		}

		public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
		{
			if (projectile.owner >= 0 && projectile.owner < Main.maxPlayers)
			{
				Player owner = Main.player[projectile.owner];
				if (owner != null && owner.active)
				{
					lastHitterKey = owner.name;
					lastDamageClass = projectile.DamageType;
					lastHitTick = (int)Main.GameUpdateCount;
				}
			}
		}

		public override void OnKill(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			ThreatLedger ledger = ThreatLedger.Instance;
			if (npc.boss)
			{
				// Boss kills are loud: the whole wilds hears about it.
				ledger.AddAttention(12f);
				return;
			}
			if (npc.friendly || npc.townNPC || npc.lifeMax <= 5)
				return;

			Faction faction = IsRaid ? Faction : Features.ModCallApi.FactionFor(npc);
			// Attribution expires: a tap minutes ago does not make a
			// lava death your kill. Fresh hit (~10s) or environmental.
			bool freshHit = lastHitterKey != null
				&& (int)Main.GameUpdateCount - lastHitTick <= 600;
			bool environmental = !freshHit && npc.lavaWet;

			if (freshHit)
			{
				ledger.RecordKill(faction, lastHitterKey, lastDamageClass, environmental: false);
				ledger.AddAttention(IsRaid ? 0.4f : 0.15f);
			}
			else if (environmental)
			{
				ledger.RecordKill(faction, null, lastDamageClass, environmental: true);
				ledger.AddAttention(0.15f);
			}

			if (IsRaid)
			{
				ModContent.GetInstance<RaidSystem>()?.NoteSquadKill();
				if (IsLeader)
				{
					FactionMemory mem = ledger.Of(faction);
					mem.Leader.Alive = false;
					mem.Fear = Math.Min(100f, mem.Fear + 25f);
					string name = string.IsNullOrEmpty(mem.Leader.Name) ? "Their leader" : mem.Leader.Name;
					RaidSystem.Announce($"{name} is dead, and the rest are retreating.");
					mem.Leader.Name = "";
					mem.Leader.GrudgePlayerKey = "";
					mem.Leader.Scars = 0;
					ModContent.GetInstance<RaidSystem>()?.NoteLeaderDied();
				}
			}
		}
	}
}
