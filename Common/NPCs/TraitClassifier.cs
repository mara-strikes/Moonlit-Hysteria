using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace Hysteria.Common.NPCs
{
	public enum MovementFamily
	{
		Ground,
		Fly,
		Swim,
		Burrow,
		Stationary,
		Unknown
	}

	public enum AttackStyle
	{
		Contact,
		Ranged,
		Caster,
		Summoner,
		Passive,
		Unknown
	}

	// What the director is allowed to do with this enemy. Ambient is the
	// safe default: mild steering at most, never fleeing, never a raid role.
	public enum Handling
	{
		Exempt,      // bosses, friendlies, town NPCs, critters: hands off
		AmbientOnly, // unknown or grind: vanilla behaviour, tiny bias at most
		Steerable,   // known hostile: squad steering allowed
		MayFlee      // humanoid-ish known hostile: morale/fleeing allowed
	}

	public struct EnemyTraits
	{
		public MovementFamily Movement;
		public AttackStyle Attack;
		public Handling Handling;
		public bool IsBoss;
		public bool IsFriendly;
		public bool IsTown;
		public bool IsCritter;
		public bool IsEventEnemy;
		public bool IsSegment;
		public bool IsModded;
		public bool IsRegistered; // another mod told us what this is via Mod.Call
		public bool Humanoid;
		public int LifeMax;
		public int Damage;
		public int Defense;
		public float KnockbackResist;
		public float SizeTiles; // rough footprint, for leader/scout suitability
		public string SourceMod; // null for vanilla

		public bool NeverFlees =>
			Handling == Handling.Exempt ||
			Handling == Handling.AmbientOnly ||
			IsBoss || IsEventEnemy || IsSegment;
	}

	// Classifies enemies by observed traits, never by hardcoded type lists
	// for role assignment. The one exception is the event-enemy exclusion
	// set below: fleeing invasion enemies would break event counters, so
	// they are excluded by identity on purpose. Unknown (unregistered
	// modded) enemies always land in AmbientOnly.
	public static class TraitClassifier
	{
		private static readonly Dictionary<int, EnemyTraits> Cache = new Dictionary<int, EnemyTraits>();
		private static readonly Dictionary<int, EnemyTraits> Registered = new Dictionary<int, EnemyTraits>();

		// Invasion/event enemies. Exclusion only, never role assignment.
		private static readonly HashSet<int> EventTypes = new HashSet<int>
		{
			// Goblin Army
			NPCID.GoblinPeon, NPCID.GoblinThief, NPCID.GoblinWarrior,
			NPCID.GoblinSorcerer, NPCID.GoblinArcher, NPCID.GoblinSummoner,
			// Pirate Invasion
			NPCID.PirateDeckhand, NPCID.PirateCorsair, NPCID.PirateDeadeye,
			NPCID.PirateCrossbower, NPCID.PirateCaptain, NPCID.Parrot,
			// Martian Madness
			NPCID.MartianDrone, NPCID.MartianOfficer, NPCID.MartianEngineer,
			NPCID.MartianTurret, NPCID.GigaZapper, NPCID.Scutlix,
			// Frost / Pumpkin Moon, Old One's Army, pillars are handled
			// by boss/event context checks in MoraleSystem as a backstop.
			NPCID.Scarecrow1, NPCID.Splinterling, NPCID.Hellhound,
			NPCID.Poltergeist, NPCID.HeadlessHorseman,
			NPCID.ElfCopter, NPCID.Nutcracker, NPCID.Yeti, NPCID.Krampus,
			NPCID.DD2GoblinT1, NPCID.DD2GoblinT2, NPCID.DD2GoblinT3,
			NPCID.DD2WyvernT1, NPCID.DD2WyvernT2, NPCID.DD2WyvernT3,
			NPCID.DD2JavelinstT1, NPCID.DD2JavelinstT2, NPCID.DD2JavelinstT3,
			NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3,
			NPCID.DD2SkeletonT1, NPCID.DD2SkeletonT3,
			NPCID.DD2WitherBeastT2, NPCID.DD2WitherBeastT3,
			NPCID.DD2DrakinT2, NPCID.DD2DrakinT3,
			NPCID.DD2KoboldWalkerT2, NPCID.DD2KoboldWalkerT3, NPCID.DD2KoboldFlyerT2, NPCID.DD2KoboldFlyerT3,
			NPCID.DD2LightningBugT3, NPCID.DD2OgreT2, NPCID.DD2OgreT3,
			NPCID.DD2Betsy,
			NPCID.LunarTowerSolar, NPCID.LunarTowerVortex,
			NPCID.LunarTowerNebula, NPCID.LunarTowerStardust,
			// Pumpkin / Frost Moon
			NPCID.Pumpking, NPCID.MourningWood, NPCID.SantaNK1,
			NPCID.Everscream, NPCID.IceQueen, NPCID.PresentMimic,
			NPCID.Flocko, NPCID.ZombieElf, NPCID.GingerbreadMan,
			NPCID.ElfArcher, NPCID.Scarecrow2, NPCID.Scarecrow3,
			NPCID.Scarecrow4, NPCID.Scarecrow5, NPCID.Scarecrow6,
			NPCID.Scarecrow7, NPCID.Scarecrow8, NPCID.Scarecrow9,
			NPCID.Scarecrow10,
			// Lunar pillar minions
			NPCID.SolarCorite, NPCID.SolarSroller, NPCID.SolarSolenian,
			NPCID.SolarDrakomire, NPCID.SolarDrakomireRider,
			NPCID.SolarCrawltipedeHead, NPCID.SolarCrawltipedeBody,
			NPCID.SolarCrawltipedeTail,
			NPCID.VortexHornet, NPCID.VortexHornetQueen, NPCID.VortexLarva,
			NPCID.VortexRifleman, NPCID.VortexSoldier,
			NPCID.NebulaBeast, NPCID.NebulaBrain, NPCID.NebulaHeadcrab,
			NPCID.NebulaSoldier,
			NPCID.StardustCellBig, NPCID.StardustCellSmall,
			NPCID.StardustJellyfishBig, NPCID.StardustJellyfishSmall,
			NPCID.StardustSoldier, NPCID.StardustSpiderBig,
			NPCID.StardustSpiderSmall, NPCID.StardustWormHead,
			NPCID.StardustWormBody, NPCID.StardustWormTail
		};

		private static readonly HashSet<int> RangedTypes = new HashSet<int>
		{
			NPCID.SkeletonArcher, NPCID.GoblinArcher, NPCID.ElfArcher,
			NPCID.PirateDeadeye, NPCID.PirateCrossbower,
			NPCID.SkeletonSniper, NPCID.TacticalSkeleton,
			NPCID.SkeletonCommando, NPCID.MartianOfficer,
			NPCID.VortexRifleman, NPCID.NebulaSoldier,
			NPCID.DD2JavelinstT1, NPCID.DD2JavelinstT2, NPCID.DD2JavelinstT3,
			NPCID.SpikedIceSlime, NPCID.SpikedJungleSlime,
			NPCID.DesertLamiaLight, NPCID.DesertLamiaDark
		};

		// Context backstop for event families identity lists miss
		// (moon events, DD2, lunar apocalypse).
		public static bool EventActive() =>
			Main.invasionType > 0 || Main.bloodMoon || Main.eclipse ||
			Main.pumpkinMoon || Main.snowMoon ||
			Terraria.GameContent.Events.DD2Event.Ongoing;

		// Called from the Mod.Call handler (another chunk) when a mod
		// author registers explicit traits for their enemy. Observed
		// reality still wins for boss/friendly/town flags at classify time.
		public static void Register(int npcType, EnemyTraits traits)
		{
			traits.IsRegistered = true;
			Registered[npcType] = traits;
			Cache.Remove(npcType);
		}

		public static void ClearCache()
		{
			Cache.Clear();
		}

		public static EnemyTraits Classify(NPC npc)
		{
			if (Cache.TryGetValue(npc.type, out EnemyTraits cached))
			{
				// Instance flags differ from the type default and
				// must not freeze from the first instance seen:
				// segments, critters, boss/friendly flips, and
				// scaled life all patch per instance.
				cached.IsBoss = npc.boss;
				cached.IsFriendly = npc.friendly;
				cached.IsTown = npc.townNPC;
				cached.IsCritter = npc.catchItem != 0;
				cached.IsSegment = npc.realLife >= 0;
				if (npc.lifeMax > 0)
					cached.LifeMax = npc.lifeMax;
				cached.Damage = npc.damage;
				if (cached.IsBoss || cached.IsFriendly || cached.IsTown ||
					cached.IsCritter)
					cached.Handling = Handling.Exempt;
				else if (cached.IsSegment || cached.IsEventEnemy)
					cached.Handling = Handling.AmbientOnly;
				return cached;
			}

			EnemyTraits traits = ClassifyUncached(npc);
			Cache[npc.type] = traits;
			return traits;
		}

		private static EnemyTraits ClassifyUncached(NPC npc)
		{
			bool isModded = npc.ModNPC != null;
			string sourceMod = isModded ? npc.ModNPC.Mod.Name : null;

			if (Registered.TryGetValue(npc.type, out EnemyTraits reg))
			{
				reg.IsBoss = npc.boss;
				reg.IsFriendly = npc.friendly;
				reg.IsTown = npc.townNPC;
				reg.IsCritter = npc.catchItem != 0;
				reg.IsSegment = npc.realLife >= 0;
				reg.IsEventEnemy = EventTypes.Contains(npc.type);
				reg.IsModded = isModded;
				reg.SourceMod = sourceMod;
				// Registration carries intent, not stats: fill every
				// zero field from the observed instance, or a
				// registered enemy reads LifeMax 0 and tiers Dumb.
				if (reg.LifeMax <= 0) reg.LifeMax = npc.lifeMax;
				if (reg.Damage <= 0) reg.Damage = npc.damage;
				if (reg.Defense == 0) reg.Defense = npc.defense;
				if (reg.SizeTiles <= 0f)
					reg.SizeTiles = Math.Max(npc.width, npc.height) / 16f;
				if (reg.IsBoss || reg.IsFriendly || reg.IsTown || reg.IsCritter)
					reg.Handling = Handling.Exempt;
				else if (reg.IsSegment || reg.IsEventEnemy)
					reg.Handling = Handling.AmbientOnly;
				return reg;
			}

			var t = new EnemyTraits
			{
				IsBoss = npc.boss,
				IsFriendly = npc.friendly,
				IsTown = npc.townNPC,
				IsCritter = npc.catchItem != 0,
				IsEventEnemy = EventTypes.Contains(npc.type),
				IsSegment = npc.realLife >= 0,
				IsModded = isModded,
				IsRegistered = false,
				LifeMax = npc.lifeMax,
				Damage = npc.damage,
				Defense = npc.defense,
				KnockbackResist = npc.knockBackResist,
				SizeTiles = Math.Max(npc.width, npc.height) / 16f,
				SourceMod = sourceMod,
				Movement = MovementFamily.Unknown,
				Attack = AttackStyle.Unknown,
				Handling = Handling.AmbientOnly
			};

			if (t.IsBoss || t.IsFriendly || t.IsTown || t.IsCritter)
			{
				t.Handling = Handling.Exempt;
				return t;
			}

			// Movement family from physics flags + aiStyle family.
			// aiStyle numbers are vanilla AI families, not enemy identity:
			// 1 slime, 2 demon eye, 3 fighter, 9 caster, 10 jellyfish,
			// 13 bat. Anything unrecognised stays Unknown.
			if (npc.noGravity)
				t.Movement = MovementFamily.Fly;
			else if (npc.aiStyle == 10)
				t.Movement = MovementFamily.Swim;
			else if (t.IsSegment)
				t.Movement = MovementFamily.Burrow;
			else if (npc.aiStyle == 1 || npc.aiStyle == 3 || npc.aiStyle == 9)
				t.Movement = MovementFamily.Ground;

			if (npc.damage <= 0)
				t.Attack = AttackStyle.Passive;
			else if (npc.aiStyle == 9)
				t.Attack = AttackStyle.Caster;
			else if (RangedTypes.Contains(npc.type))
				// Archers/gunners ride the fighter aiStyle but shoot;
				// without this they close to contact like idiots.
				// Modded ranged enemies register via Mod.Call.
				t.Attack = AttackStyle.Ranged;
			else if (npc.aiStyle == 3)
				t.Attack = AttackStyle.Contact;

			// Humanoid-ish: ground fighter/caster with a body plan that
			// could plausibly decide to run. Hands, weapon, brain.
			t.Humanoid = t.Movement == MovementFamily.Ground &&
				(npc.aiStyle == 3 || npc.aiStyle == 9) &&
				npc.height >= 32;

			if (isModded)
			{
				// Unknown modded enemy: safe ambient fallback. It can be
				// promoted later by registration or observed behaviour,
				// never by guessing.
				t.Handling = Handling.AmbientOnly;
				return t;
			}

			// Vanilla hostile we understand.
			if (t.IsEventEnemy || t.IsSegment)
			{
				t.Handling = Handling.AmbientOnly;
				return t;
			}

			t.Handling = t.Humanoid ? Handling.MayFlee : Handling.Steerable;
			return t;
		}
	}
}
