using System;

namespace GatesOfGeorgia.Field {

    /// Where an attack falls relative to the way a defending formation is
    /// facing. This is the single fact the stock engine does not model and the
    /// one the Atlanta campaign turns on: a line of battle could be held
    /// frontally almost indefinitely and came apart when it was turned.
    ///
    /// Bearings are kept in half-faces (30 degrees each, twelve to the circle)
    /// so that the two rotations the engine allows which do not line up with a
    /// hex face - EAST and WEST, used by units whose AllowedRotation is
    /// LEFT_RIGHT - sit exactly between two faces instead of being rounded to
    /// one. All arithmetic is integer.
    public static class Arc {

        public const int HalfFaces = 12;
        /// Largest possible separation: six half-faces is dead astern.
        public const int MaxOffset = 6;

        public const int Unknown = -1;

        /// Facing rotation identifiers, matching the engine's FacingRotations
        /// member names. The mod maps the engine enum onto these by name so
        /// that this file stays free of game references and testable offline.
        public const int FaceNorth = 0;
        public const int FaceNorthEast = 1;
        public const int FaceSouthEast = 2;
        public const int FaceSouth = 3;
        public const int FaceSouthWest = 4;
        public const int FaceNorthWest = 5;
        public const int FaceEast = 6;
        public const int FaceWest = 7;

        /// Bearing of each rotation in half-faces, clockwise from north.
        static readonly int[] Bearing = {
            0,   // NORTH
            2,   // NORTH_EAST
            4,   // SOUTH_EAST
            6,   // SOUTH
            8,   // SOUTH_WEST
            10,  // NORTH_WEST
            3,   // EAST  - between NORTH_EAST and SOUTH_EAST
            9    // WEST  - between SOUTH_WEST and NORTH_WEST
        };

        public static bool IsRotation(int rotation) {
            return rotation >= 0 && rotation < Bearing.Length;
        }

        public static int BearingOf(int rotation) {
            return IsRotation(rotation) ? Bearing[rotation] : Unknown;
        }

        /// Separation in half-faces, 0 (dead ahead) to 6 (dead astern),
        /// between the way the defender faces and the face its attacker sits
        /// on. Returns Unknown when either input is not usable, in which case
        /// callers must fall back to stock behaviour rather than guess.
        public static int Offset(int defenderRotation, int attackerFace) {
            return OffsetFromBearing(BearingOf(defenderRotation), attackerFace);
        }

        /// As Offset, but taking the bearing directly. The mod calls this so
        /// that it can supply a bearing it has calibrated against the engine's
        /// own rotation behaviour instead of the assumed one.
        public static int OffsetFromBearing(int bearing, int attackerFace) {
            if (bearing == Unknown || bearing < 0 || bearing >= HalfFaces) return Unknown;
            if (attackerFace < 0 || attackerFace >= HexGrid.Faces) return Unknown;
            int attack = attackerFace * 2;
            int d = Math.Abs(attack - bearing) % HalfFaces;
            if (d > HalfFaces / 2) d = HalfFaces - d;
            return d;
        }

        /// Convenience: the offset for an attack coming from a given cell.
        public static int OffsetFromCell(int defenderRotation,
                                         int defenderCol, int defenderRow,
                                         int attackerCol, int attackerRow) {
            int face = HexGrid.BearingFace(defenderCol, defenderRow, attackerCol, attackerRow);
            if (face < 0) return Unknown;
            return Offset(defenderRotation, face);
        }

        public const int BandFront = 0;
        public const int BandFlank = 1;
        public const int BandRear = 2;

        /// Coarse band, for reporting and for the AI's attack appraisal.
        /// Offsets 0-1 are frontal, 2-3 are a flank, 4-6 are the rear.
        public static int Band(int offset) {
            if (offset == Unknown) return Unknown;
            if (offset <= 1) return BandFront;
            if (offset <= 3) return BandFlank;
            return BandRear;
        }

        public static string BandName(int band) {
            if (band == BandFront) return "frontal";
            if (band == BandFlank) return "flank";
            if (band == BandRear) return "rear";
            return "unknown";
        }

        /// Linear interpolation across a seven-entry table indexed by offset.
        /// Used for both the attacker's advantage and the defender's loss of
        /// cover so the two always agree about where the front is.
        public static double Across(double[] byOffset, int offset) {
            if (byOffset == null || byOffset.Length != MaxOffset + 1) return 1.0;
            if (offset == Unknown) return byOffset[0];
            if (offset < 0) offset = 0;
            if (offset > MaxOffset) offset = MaxOffset;
            return byOffset[offset];
        }
    }
}
