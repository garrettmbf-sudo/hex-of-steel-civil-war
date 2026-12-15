using System;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {

    /// Wagon haul: why the campaign followed the Western &amp; Atlantic.
    ///
    /// The engine already traces supply outward from a depot and charges a
    /// per-tile penalty, and already draws the result on its supply overlay,
    /// in its route display and in its encirclement calculation. What it does
    /// not do is care much whether a tile carries a railway, a Georgia clay
    /// road or nothing, which is the distinction that decided where either
    /// army could go.
    ///
    /// Re-weighting the penalty the engine computed turns all of that native
    /// presentation into a logistics picture, using one postfix
    /// and no interface code. A cut rail line gets long and expensive by the
    /// engine's own arithmetic rather than by a rule written on top of it.
    internal sealed class HaulMod {

        const string Id = "ana.hexofsteel.brotherton.field.haul.1";
        const string Owner = "haul";

        static FieldSettings rules;
        static bool needsComplexSupplies;
        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            audit.Method(Owner, typeof(Tile), "GetTileSuppliesPenalty", typeof(int), typeof(Unit));
            audit.Field(Owner, typeof(Tile), "enumType", typeof(TileTypes));
            audit.Field(Owner, typeof(Tile), "isFrozen", typeof(bool));
            audit.Property(Owner, typeof(Tile), "Railroad", typeof(bool));
            audit.Property(Owner, typeof(Tile), "Bridge", typeof(bool));
            audit.Property(Owner, typeof(Tile), "IsBridgeDestroyed", typeof(bool));
        }

        public bool Start(FieldSettings settings, SeamAudit audit) {
            if (harmony != null) return true;
            if (!settings.DoHaul) { audit.Skipped("haul", "switched off"); return false; }
            if (!audit.Holds(Owner)) { audit.Skipped("haul", "seam missing"); return false; }
            rules = settings;
            needsComplexSupplies = settings.HaulNeedsComplexSupplies;
            try {
                harmony = new Harmony(Id);
                harmony.Patch(AccessTools.Method(typeof(Tile), "GetTileSuppliesPenalty",
                        new Type[] { typeof(Unit) }),
                    postfix: new HarmonyMethod(typeof(HaulMod), "AfterTilePenalty"));
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("haul", "failed to patch");
                ModStore.Note("wagon haul not armed; stock supply costs kept. " + e.Message);
                return false;
            }
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
            rules = null;
            weatherFrame = -1;
        }

        // The supply trace walks many tiles per call, so the weather lookup is
        // cached for the frame rather than repeated per tile.
        static int weatherFrame = -1;
        static bool weatherBad;

        static bool BadWeather(Map board) {
            int frame = Time.frameCount;
            if (frame == weatherFrame) return weatherBad;
            weatherFrame = frame;
            weatherBad = false;
            if (board != null) {
                try {
                    WeatherPredictionData now = board.GetCurrentTurnWeatherPredictionData();
                    weatherBad = now != null && now.actualWeather == WeatherType.BAD;
                } catch { weatherBad = false; }
            }
            return weatherBad;
        }

        static int Reweigh(Tile tile, Unit unit, int native) {
            if (rules == null || tile == null || unit == null) return native;
            Map board = Board.Active();
            if (board == null) return native;
            if (needsComplexSupplies) {
                PlayerSettings player = PlayerSettings.Instance;
                if (player == null || !player.ComplexSupplies) return native;
            }
            if (Board.FormationOf(unit) == null) return native;

            return Haul.Penalty(rules.HaulRules, native, Board.Terrain(tile),
                tile.enumType == TileTypes.ROAD,
                tile.Railroad, tile.Bridge, tile.IsBridgeDestroyed,
                BadWeather(board), tile.isFrozen);
        }

        static void AfterTilePenalty(Tile __instance, Unit __0, ref int __result) {
            try { __result = Reweigh(__instance, __0, __result); }
            catch (Exception e) { Complain(e); }
        }

        static int complaints;

        static void Complain(Exception e) {
            if (complaints >= 3) return;
            complaints++;
            ModStore.Note("wagon haul skipped once: " + e.Message);
        }
    }
}
