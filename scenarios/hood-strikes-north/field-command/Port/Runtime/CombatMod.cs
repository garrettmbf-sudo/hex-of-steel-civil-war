using System;
using System.Reflection;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

internal sealed class CombatMod
{
	private sealed class Shot
	{
		public Unit Attacker;

		public Unit Defender;

		public int Offset;

		public int Band;

		public int Terrain;

		public int Arm;

		public bool Fortified;
	}

	private const string Id = "hsn.columbia.field.combat.1";

	private const string Owner = "combat";

	private static FieldSettings rules;

	private static FieldInfo engineModifier;

	private Harmony harmony;

	private static int complaints;

	public static string Name => "combat";

	public static void Declare(SeamAudit audit)
	{
		Type typeFromHandle = typeof(Unit);
		Type typeFromHandle2 = typeof(BattleContext);
		audit.Method("combat", typeFromHandle, "ApplyEntrenchmentDamageModifier", typeof(void), typeFromHandle2);
		audit.Method("combat", typeFromHandle, "ApplyTerrainDamageModifier", typeof(void), typeFromHandle2);
		audit.Method("combat", typeFromHandle, "ApplyEncirclementDamageModifier", typeof(void), typeFromHandle2);
		audit.Method("combat", typeFromHandle, "ApplyRepeatedAttacksDamageModifier", typeof(void), typeFromHandle2);
		audit.Field("combat", typeFromHandle, "FinalDamage", typeof(int));
		audit.Field("combat", typeFromHandle, "entrenchmentBreakdown", typeof(int));
		audit.Field("combat", typeFromHandle, "terrainBreakdown", typeof(int));
		audit.Field("combat", typeFromHandle, "encirclementBreakdown", typeof(int));
		audit.Field("combat", typeFromHandle, "repeatedAttacksBreakdown", typeof(int));
		audit.Field("combat", typeFromHandle, "othersBreakdown", typeof(int));
		audit.Property("combat", typeFromHandle, "EntrenchmentLevel", typeof(byte));
		audit.Property("combat", typeFromHandle, "FacingRotation", typeof(FacingRotations));
		audit.Property("combat", typeFromHandle, "AttackedAmountThisTurn", typeof(byte));
		audit.Property("combat", typeFromHandle2, "TargetUnit", typeof(Unit));
		audit.Property("combat", typeFromHandle2, "IsRetaliation", typeof(bool));
	}

	public bool Start(FieldSettings settings, SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		if (!audit.Holds("combat"))
		{
			audit.Skipped("combat", "seam missing");
			return false;
		}
		rules = settings;
		engineModifier = AccessTools.Field(typeof(Database), "entrenchmentDamageModifier");
		if (engineModifier == null || engineModifier.FieldType != typeof(float) || !engineModifier.IsStatic)
		{
			engineModifier = null;
		}
		try
		{
			harmony = new Harmony("hsn.columbia.field.combat.1");
			Type typeFromHandle = typeof(Unit);
			Type typeFromHandle2 = typeof(BattleContext);
			if (settings.DoWorks)
			{
				harmony.Patch(AccessTools.Method(typeFromHandle, "ApplyEntrenchmentDamageModifier", new Type[1] { typeFromHandle2 }), Hook("BeforeWorks"), Hook("AfterWorks"));
				harmony.Patch(AccessTools.Method(typeFromHandle, "ApplyTerrainDamageModifier", new Type[1] { typeFromHandle2 }), Hook("BeforeGround"), Hook("AfterGround"));
			}
			if (settings.DoFlank)
			{
				harmony.Patch(AccessTools.Method(typeFromHandle, "ApplyEncirclementDamageModifier", new Type[1] { typeFromHandle2 }), null, Hook("AfterFlank"));
			}
			if (settings.DoAssault)
			{
				harmony.Patch(AccessTools.Method(typeFromHandle, "ApplyRepeatedAttacksDamageModifier", new Type[1] { typeFromHandle2 }), null, Hook("AfterAssault"));
			}
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("combat", "failed to patch");
			ModStore.Note("combat rules not armed; stock damage kept. " + ex.Message);
			return false;
		}
	}

	private static HarmonyMethod Hook(string name)
	{
		return new HarmonyMethod(typeof(CombatMod), name);
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.combat.1");
			harmony = null;
		}
		rules = null;
	}

	private static Shot Look(Unit attacker, BattleContext context, bool skipRetaliation)
	{
		if (rules == null || attacker == null || context == null)
		{
			return null;
		}
		if (skipRetaliation && context.IsRetaliation)
		{
			return null;
		}
		Unit targetUnit = context.TargetUnit;
		if (targetUnit == null || targetUnit.IsDead)
		{
			return null;
		}
		if (Board.Active() == null)
		{
			return null;
		}
		if (Board.FormationOf(attacker) == null)
		{
			return null;
		}
		if (Board.FormationOf(targetUnit) == null)
		{
			return null;
		}
		Tile tile = Board.TileOf(targetUnit);
		Shot obj = new Shot
		{
			Attacker = attacker,
			Defender = targetUnit,
			Offset = Board.ArcOffset(attacker, targetUnit)
		};
		obj.Band = Arc.Band(obj.Offset);
		obj.Terrain = Board.Terrain(tile);
		obj.Fortified = Board.Fortified(tile);
		obj.Arm = Board.ArmOf(attacker);
		return obj;
	}

	private static void BeforeWorks(Unit __instance, out int __state)
	{
		__state = __instance?.entrenchmentBreakdown ?? 0;
	}

	private static double ExactReduction(Unit defender, Unit attacker, int applied)
	{
		if (engineModifier == null || defender == null || attacker == null)
		{
			return applied;
		}
		try
		{
			float num = (float)engineModifier.GetValue(null);
			if (num <= 0f)
			{
				return applied;
			}
			double num2 = (double)attacker.baseDamageMinusArmour * (double)num * (double)(int)defender.EntrenchmentLevel;
			return (Math.Abs(num2 - (double)applied) <= 1.0) ? num2 : ((double)applied);
		}
		catch
		{
			return applied;
		}
	}

	private static void AfterWorks(Unit __instance, BattleContext __0, int __state)
	{
		try
		{
			Shot shot = Look(__instance, __0, skipRetaliation: true);
			if (shot != null)
			{
				int num = __state - __instance.entrenchmentBreakdown;
				if (num > 0 && shot.Offset != -1)
				{
					double openDamage = __instance.FinalDamage + num;
					double nativeReduction = ExactReduction(shot.Defender, __instance, num);
					double reduction = Works.Reduction(rules.WorksRules, nativeReduction, shot.Defender.EntrenchmentLevel, shot.Offset, shot.Terrain, shot.Arm);
					reduction = Works.CapReduction(rules.WorksRules, reduction, openDamage);
					int delta = num - Board.Round(reduction);
					Board.Adjust(__instance, delta, ref __instance.entrenchmentBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
	}

	private static void BeforeGround(Unit __instance, out int __state)
	{
		__state = __instance?.terrainBreakdown ?? 0;
	}

	private static void AfterGround(Unit __instance, BattleContext __0, int __state)
	{
		try
		{
			if (rules == null || rules.WorksRules.ConstructedShare <= 0.0)
			{
				return;
			}
			Shot shot = Look(__instance, __0, skipRetaliation: true);
			if (shot != null && shot.Fortified && shot.Offset != -1)
			{
				int num = __state - __instance.terrainBreakdown;
				if (num > 0)
				{
					double value = Works.TerrainReduction(rules.WorksRules, num, fortified: true, shot.Offset);
					int delta = num - Board.Round(value);
					Board.Adjust(__instance, delta, ref __instance.terrainBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
	}

	private static void AfterFlank(Unit __instance, BattleContext __0)
	{
		try
		{
			Shot shot = Look(__instance, __0, skipRetaliation: true);
			if (shot == null || shot.Offset == -1 || shot.Band == 0)
			{
				return;
			}
			int finalDamage = __instance.FinalDamage;
			if (finalDamage > 0)
			{
				int convergingOffFront = Board.ConvergingOffFront(shot.Attacker, shot.Defender);
				double num = Flank.Multiplier(rules.FlankRules, shot.Offset, convergingOffFront, shot.Arm == 2, shot.Defender.IsCommander);
				if (!(num <= 1.0))
				{
					int delta = Board.Round((double)finalDamage * num) - finalDamage;
					Board.Adjust(__instance, delta, ref __instance.othersBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
	}

	private static void AfterAssault(Unit __instance, BattleContext __0)
	{
		try
		{
			Shot shot = Look(__instance, __0, skipRetaliation: true);
			if (shot == null || shot.Band != 0 || (shot.Defender.EntrenchmentLevel <= 0 && !shot.Fortified))
			{
				return;
			}
			if (rules.AssaultRespectsPlayerSetting)
			{
				PlayerSettings instance = PlayerSettings.Instance;
				if (instance == null || !instance.DamageReductionRepeatedAttacks)
				{
					return;
				}
			}
			if (shot.Arm == 1)
			{
				return;
			}
			int attackNumberThisTurn = shot.Defender.AttackedAmountThisTurn + 1;
			int defenderEntrenchmentLevel = ((shot.Defender.EntrenchmentLevel > 0) ? shot.Defender.EntrenchmentLevel : 2);
			double num = Assault.Multiplier(rules.AssaultRules, attackNumberThisTurn, defenderEntrenchmentLevel, shot.Band);
			if (!(num >= 1.0))
			{
				int finalDamage = __instance.FinalDamage;
				if (finalDamage > 0)
				{
					int delta = Board.Round((double)finalDamage * num) - finalDamage;
					Board.Adjust(__instance, delta, ref __instance.repeatedAttacksBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
	}

	private static void Fail(Exception e)
	{
		if (complaints < 3)
		{
			complaints++;
			ModStore.Note("combat rule skipped for one exchange: " + e.Message);
		}
	}
}
