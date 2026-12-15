using System;
using HarmonyLib;

namespace GatesOfGeorgia.Field {

    /// Learns what the engine's facing names actually mean.
    ///
    /// Every rule about flanks needs to know which hex face a formation is
    /// pointing at. The engine stores that as one of eight FacingRotations
    /// values and sets it in UnitGO.RotateUnit from the direction a unit just
    /// moved. The default mapping in Board follows from the board geometry -
    /// which was read out of the shipped assembly rather than guessed - but it
    /// is still only a reading of what the names ought to mean.
    ///
    /// So rather than trust it, this watches the engine do the rotation: in a
    /// postfix on RotateUnit both the hex face the unit moved along and the
    /// rotation the engine chose for it are known, which pins the mapping down
    /// exactly. One observation settles one rotation value, the table is kept
    /// in the save, and from then on the measured value is used in preference
    /// to the assumed one.
    ///
    /// Being wrong about the default is therefore self correcting within the
    /// first few moves of a campaign instead of permanently wrong, and if this
    /// hook is ever lost the assumed mapping still stands.
    internal sealed class FacingWatch {

        const string Id = "ana.hexofsteel.brotherton.field.facing.1";
        const string Owner = "facing";

        Harmony harmony;

        public static void Declare(SeamAudit audit) {
            audit.Method(Owner, typeof(UnitGO), "RotateUnit", typeof(void),
                typeof(TileGO), typeof(TileGO));
            audit.Field(Owner, typeof(UnitGO), "unit", typeof(Unit));
            audit.Field(Owner, typeof(TileGO), "tile", typeof(Tile));
            audit.Property(Owner, typeof(Unit), "FacingRotation", typeof(FacingRotations));
        }

        public bool Start(SeamAudit audit) {
            if (harmony != null) return true;
            if (!audit.Holds(Owner)) { audit.Skipped("facing", "seam missing"); return false; }
            try {
                harmony = new Harmony(Id);
                harmony.Patch(AccessTools.Method(typeof(UnitGO), "RotateUnit",
                        new Type[] { typeof(TileGO), typeof(TileGO) }),
                    postfix: new HarmonyMethod(typeof(FacingWatch), "AfterRotate"));
                return true;
            } catch (Exception e) {
                Stop();
                audit.Skipped("facing", "failed to patch");
                ModStore.Note("facing calibration unavailable; assumed mapping used. " + e.Message);
                return false;
            }
        }

        public void Stop() {
            if (harmony != null) { harmony.UnpatchAll(Id); harmony = null; }
        }

        static void AfterRotate(UnitGO __instance, TileGO __0, TileGO __1) {
            try {
                if (__instance == null || __0 == null || __1 == null) return;
                if (Board.Active() == null) return;
                Unit unit = __instance.unit;
                if (unit == null) return;
                Tile from = __0.tile, to = __1.tile;
                if (from == null || to == null) return;

                int face = HexGrid.AdjacentFace(from.PosX, from.PosY, to.PosX, to.PosY);
                if (face < 0) return;                 // not a single step; tells us nothing
                int rotation = Board.RotationIndex(unit.FacingRotation);
                if (rotation == Arc.Unknown) return;
                ModStore.SetFace(rotation, face);
            } catch {
                // A failed observation is not worth a log line; the assumed
                // mapping remains in force.
            }
        }
    }
}
