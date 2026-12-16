using System;
using System.Collections.Generic;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

internal sealed class CommandMod
{
	private const string Id = "hsn.columbia.field.command.1";

	private const string Owner = "command";

	private static FieldSettings rules;

	private Harmony harmony;

	private static int complaints;

	public static void Declare(SeamAudit audit)
	{
		Type typeFromHandle = typeof(Unit);
		audit.Method("command", typeFromHandle, "ApplyCommanderDamageModifier", typeof(void), typeof(BattleContext));
		audit.Field("command", typeFromHandle, "generalBreakdown", typeof(int));
		audit.Field("command", typeFromHandle, "OwnerPlayer", typeof(Player));
		audit.Property("command", typeFromHandle, "IsCommander", typeof(bool));
		audit.Property("command", typeof(Player), "ListOfUnits", typeof(List<Unit>));
	}

	public bool Start(FieldSettings settings, SeamAudit audit)
	{
		if (harmony != null)
		{
			return true;
		}
		if (!settings.DoCommand)
		{
			audit.Skipped("command", "switched off");
			return false;
		}
		if (!audit.Holds("command"))
		{
			audit.Skipped("command", "seam missing");
			return false;
		}
		rules = settings;
		try
		{
			harmony = new Harmony("hsn.columbia.field.command.1");
			harmony.Patch(AccessTools.Method(typeof(Unit), "ApplyCommanderDamageModifier", new Type[1] { typeof(BattleContext) }), null, new HarmonyMethod(typeof(CommandMod), "AfterCommander"));
			return true;
		}
		catch (Exception ex)
		{
			Stop();
			audit.Skipped("command", "failed to patch");
			ModStore.Note("command reach not armed. " + ex.Message);
			return false;
		}
	}

	public void Stop()
	{
		if (harmony != null)
		{
			harmony.UnpatchAll("hsn.columbia.field.command.1");
			harmony = null;
		}
		rules = null;
	}

	private static void AfterCommander(Unit __instance, BattleContext __0)
	{
		try
		{
			if (rules == null || __instance == null || __0 == null || Board.Active() == null)
			{
				return;
			}
			Formation formation = Board.FormationOf(__instance);
			if (formation == null || formation.IsCommand)
			{
				return;
			}
			int finalDamage = __instance.FinalDamage;
			if (finalDamage > 0)
			{
				Board.CommandDistances(__instance, formation, out var toSuperior, out var toArmy);
				double num = Command.Multiplier(rules.CommandRules, (int)formation.Role, toSuperior, toArmy);
				if (toSuperior >= 0 && Board.Roster.Find(formation.Parent)?.Role==FieldRole.Corps)
				{
					num = Math.Max(rules.CommandRules.Floor, num * Command.CorpsModifier(Board.Upper(__instance, formation)));
				}
				if (!(num >= 1.0))
				{
					int delta = Board.Round((double)finalDamage * num) - finalDamage;
					Board.Adjust(__instance, delta, ref __instance.generalBreakdown);
				}
			}
		}
		catch (Exception e)
		{
			Complain(e);
		}
	}

	private static void Complain(Exception e)
	{
		if (complaints < 3)
		{
			complaints++;
			ModStore.Note("command reach skipped once: " + e.Message);
		}
	}
}
