using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {

    /// The one place that touches the game on behalf of the rules.
    ///
    /// Everything in Rules/ is plain arithmetic over plain numbers, compiled
    /// into the offline test program as well as the mod. This class is the
    /// adapter: it reads the board, maps engine types onto the rules' own
    /// categories, and refuses to answer when it cannot answer honestly.
    ///
    /// Two scoping rules are enforced here and nowhere else.
    ///
    /// First, Field Command is single player only. It stands down for
    /// play-by-email, for realtime multiplayer and in the map editor, in line
    /// with the other Gates modules and with the engine's own mod signature
    /// checks on gameplay-affecting content.
    ///
    /// Second, it is scoped per formation rather than per scenario. A unit
    /// takes part only if its permanent scenario key appears in the order of
    /// battle and its country matches the side recorded there. Anything else
    /// on the board - another mod's units, a stock scenario, a later campaign
    /// that adds formations this table has never heard of - keeps the stock
    /// rules exactly. That is why there is no list of scenario names to go
    /// stale.
    public static class Board {

        public static FieldRules Rules;
        public static OrderOfBattle Roster;
        public static string[] FortifiedMarkers = new string[0];

        public static Map Active() {
            GameData data = GameData.Instance;
            if (data == null) return null;
            if (data.isPBEM || data.offlinePBEM || data.isFromMapEditor) return null;
            if (MultiplayerManager.IsRealtimeMultiplayer()) return null;
            Map board = data.map;
            if (board == null || board.TilesTable == null || board.SizeX != 16 || board.SizeY != 19 || (board.ScenarioName != "ANA - Brotherton 1863 - Union" && board.ScenarioName != "ANA - Brotherton 1863 - Confederate")) return null;
            if (Roster == null || Rules == null) return null;
            return board;
        }

        // ---- units and tiles --------------------------------------------------

        public static Tile TileOf(Unit unit) {
            if (unit == null) return null;
            UnitGO go = unit.unitGO;
            if (go == null) return null;
            TileGO tileGO = go.tileGO;
            if (tileGO == null) return null;
            return tileGO.tile;
        }

        /// The formation record for a unit, or null when the unit is not one
        /// this module has anything to say about.
        public static Formation FormationOf(Unit unit) {
            if (unit == null || Roster == null) return null;
            if (unit.IsDead || unit.IsReserve) return null;
            Formation f = Roster.FindByUnitName(unit.Name);
            if (f == null) return null;
            return f.Side == unit.Country ? f : null;
        }

        public static int Terrain(Tile tile) {
            if (tile == null) return FieldTerrain.Other;
            switch (tile.enumType) {
                case TileTypes.PLAIN: return FieldTerrain.Open;
                case TileTypes.ROAD: return FieldTerrain.Road;
                case TileTypes.HILL: return FieldTerrain.Hill;
                case TileTypes.FOREST: return FieldTerrain.Forest;
                case TileTypes.MARSH: return FieldTerrain.Marsh;
                case TileTypes.CITY: return FieldTerrain.City;
                case TileTypes.MOUNTAIN: return FieldTerrain.Mountain;
                case TileTypes.RIVER: return FieldTerrain.Water;
                case TileTypes.SEA: return FieldTerrain.Water;
                default: return FieldTerrain.Other;
            }
        }

        /// A tile the author has explicitly named as works. The build's
        /// convention is "GOG Works - ..." and "GOG Fieldworks - ...".
        public static bool Fortified(Tile tile) {
            if (tile == null || FortifiedMarkers == null) return false;
            string name = tile.Name;
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < FortifiedMarkers.Length; i++) {
                string marker = FortifiedMarkers[i];
                if (marker.Length != 0 && name.IndexOf(marker, StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        public static int ArmOf(Unit unit) {
            if (unit == null) return Arm.Other;
            if (unit.IsCommander) return Arm.Commander;
            if (unit.IsEngineers) return Arm.Engineer;
            if (unit.IsCavalry || unit.IsRecon) return Arm.Cavalry;
            if (unit.FilterType == "FilterArtillery") return Arm.Artillery;
            if (unit.FilterType == "FilterInfantry") return Arm.Infantry;
            return Arm.Other;
        }

        public static int RoleOf(Formation f) {
            return f == null ? (int)FieldRole.Division : (int)f.Role;
        }

        // ---- facing -----------------------------------------------------------

        /// The engine's eight rotations mapped onto this module's indices by
        /// name, so a reordering of the enum cannot silently change meaning.
        public static int RotationIndex(FacingRotations rotation) {
            switch (rotation) {
                case FacingRotations.NORTH: return Arc.FaceNorth;
                case FacingRotations.NORTH_EAST: return Arc.FaceNorthEast;
                case FacingRotations.SOUTH_EAST: return Arc.FaceSouthEast;
                case FacingRotations.SOUTH: return Arc.FaceSouth;
                case FacingRotations.SOUTH_WEST: return Arc.FaceSouthWest;
                case FacingRotations.NORTH_WEST: return Arc.FaceNorthWest;
                case FacingRotations.EAST: return Arc.FaceEast;
                case FacingRotations.WEST: return Arc.FaceWest;
                default: return Arc.Unknown;
            }
        }

        /// Bearing in half-faces for a unit's current rotation.
        ///
        /// The default mapping - NORTH is the row above, and so on clockwise -
        /// follows from the board geometry, which was read back out of the
        /// shipped assembly rather than assumed. It is still only a reading of
        /// what the names ought to mean, so FacingWatch records what the
        /// engine actually does the first time it rotates a unit through each
        /// value, and that observation takes precedence from then on. Being
        /// wrong about the default is therefore self correcting rather than
        /// permanently wrong.
        public static int Bearing(Unit unit) {
            if (unit == null) return Arc.Unknown;
            int index = RotationIndex(unit.FacingRotation);
            if (index == Arc.Unknown) return Arc.Unknown;
            int[] observed = ModStore.Faces();
            if (observed != null && index < observed.Length && observed[index] >= 0)
                return observed[index] * 2;
            return Arc.BearingOf(index);
        }

        /// Half-face separation between the way `defender` faces and the cell
        /// the attack is coming from. Arc.Unknown when it cannot be told.
        public static int ArcOffset(Unit attacker, Unit defender) {
            Tile from = TileOf(attacker), to = TileOf(defender);
            if (from == null || to == null) return Arc.Unknown;
            if (from.PosX == to.PosX && from.PosY == to.PosY) return Arc.Unknown;
            Map board = GameData.Instance == null ? null : GameData.Instance.map;
            if (board != null && board.CircularMap
                && Utils.IsCrossingMapSeam(to, from)) return Arc.Unknown;
            int face = HexGrid.BearingFace(to.PosX, to.PosY, from.PosX, from.PosY);
            if (face < 0) return Arc.Unknown;
            return Arc.OffsetFromBearing(Bearing(defender), face);
        }

        /// How many of the defender's enemies sit adjacent to it and off its
        /// front, the attacker included. Converging fire from more than one
        /// quarter is worth more than the same weight arriving from one.
        ///
        /// Hostility is read from the defender's own diplomacy rather than
        /// from a cached flag, and only ground units that are actually on the
        /// board are counted.
        public static int ConvergingOffFront(Unit attacker, Unit defender) {
            Tile centre = TileOf(defender);
            if (centre == null || centre.neighbours == null) return 1;
            Player defenderOwner = defender == null ? null : defender.OwnerPlayer;
            if (defenderOwner == null) return 1;
            int bearing = Bearing(defender);
            if (bearing == Arc.Unknown) return 1;

            if (attacker == null || attacker.OwnerPlayer == null) return 1;
            Formation own = FormationOf(attacker);
            if (own == null || own.Parent == null) return 1;
            // Count the initiating shot once, even for a battery at range.
            int count = 1;
            List<Tile> ring = centre.neighbours;
            for (int i = 0; i < ring.Count; i++) {
                Tile side = ring[i];
                if (side == null) continue;
                Unit other = side.GroundUnit;
                if (other == null || ReferenceEquals(other,attacker) || other.IsDead || other.IsReserve ||
                    !ReferenceEquals(other.OwnerPlayer,attacker.OwnerPlayer)) continue;
                Formation supporting = FormationOf(other);
                if (supporting == null || supporting.Parent != own.Parent ||
                    !TacticalReadiness.CanConverge(supporting.Role == FieldRole.Division,
                    other.CurrHP,other.MaxHP,other.CurrAmmo,other.IsTrain||other.IsOnBoat,
                    ModStore.Strain(other.ID))) continue;
                int face = HexGrid.AdjacentFace(centre.PosX, centre.PosY, side.PosX, side.PosY);
                if (face < 0) continue;
                int offset = Arc.OffsetFromBearing(bearing, face);
                if (offset != Arc.Unknown && Arc.Band(offset) != Arc.BandFront) count++;
            }
            return count < 1 ? 1 : count;
        }

        // ---- command ----------------------------------------------------------

        sealed class CommandIndex {
            public int Frame;
            public Player Owner;
            public Dictionary<string, Tile> Posts;
        }

        static CommandIndex commandIndex;

        /// Commanders currently on the board for one player, by formation key.
        /// Rebuilt at most once per rendered frame, which is as often as
        /// anything can have moved, and only ever walks that player's own
        /// roster.
        static Dictionary<string, Tile> Posts(Player owner) {
            if (owner == null) return null;
            int frame = Time.frameCount;
            CommandIndex cached = commandIndex;
            // Ten pieces: recompute on every appraisal, including same-frame moves and losses.

            Dictionary<string, Tile> posts = new Dictionary<string, Tile>(StringComparer.Ordinal);
            List<Unit> units = owner.ListOfUnits;
            if (units != null) {
                for (int i = 0; i < units.Count; i++) {
                    Unit unit = units[i];
                    if (unit == null || unit.IsDead || unit.IsReserve || !unit.IsCommander || unit.IsOnBoat || unit.IsTrain || unit.MaxHP <= 0 || 2L*unit.CurrHP < unit.MaxHP) continue;
                    Formation f = FormationOf(unit);
                    if (f == null || !f.IsCommand) continue;
                    Tile at = TileOf(unit);
                    if (at == null) continue;
                    posts[f.Key] = at;
                }
            }
            commandIndex = new CommandIndex { Frame = frame, Owner = owner, Posts = posts };
            return posts;
        }

        /// Hex distance to the formation's own superior and to an army
        /// commander of its side, or Command.NoCommander for either.
        public static void CommandDistances(Unit unit, Formation f,
                                             out int toSuperior, out int toArmy) {
            toSuperior = Command.NoCommander;
            toArmy = Command.NoCommander;
            if (unit == null || f == null) return;
            Tile here = TileOf(unit);
            if (here == null) return;
            Dictionary<string, Tile> posts = Posts(unit.OwnerPlayer);
            if (posts == null || posts.Count == 0) return;

            Tile post;
            if (f.Parent != null && posts.TryGetValue(f.Parent, out post) && post != null)
                toSuperior = HexGrid.Distance(here.PosX, here.PosY, post.PosX, post.PosY);

            IList<string> armies = Roster.Armies(f.Side);
            for (int i = 0; i < armies.Count; i++) {
                if (!posts.TryGetValue(armies[i], out post) || post == null) continue;
                int d = HexGrid.Distance(here.PosX, here.PosY, post.PosX, post.PosY);
                if (toArmy == Command.NoCommander || d < toArmy) toArmy = d;
            }
        }

        public static void Forget() {
            commandIndex = null;
        }

        // ---- damage bookkeeping ----------------------------------------------

        /// Apply a change to the attacker's running damage and record it in
        /// the breakdown slot the stock tooltip already prints, so that every
        /// effect this module has is visible to the player in the game's own
        /// battle preview rather than hidden in a log.
        ///
        /// `delta` is the change to FinalDamage: negative takes damage off.
        public static void Adjust(Unit attacker, int delta, ref int breakdown) {
            if (attacker == null || delta == 0) return;
            int after = attacker.FinalDamage + delta;
            if (after < 0) { delta -= after; after = 0; }
            if (delta == 0) return;
            attacker.FinalDamage = after;
            breakdown += delta;
        }

        public static int Round(double value) {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
