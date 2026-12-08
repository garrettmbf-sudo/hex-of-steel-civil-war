using System;

namespace GatesOfGeorgia.Field {

    /// Board geometry for the Atlanta board, in the engine's own convention.
    ///
    /// The convention was not assumed. It was read back from the shipped
    /// Assembly-CSharp 8.5.2 by calling Utils.ConvertToAxial over a sample of
    /// the lattice and comparing the result against every candidate offset
    /// formula, then confirmed against Utils.GetAxialDistance over the
    /// two-ring of both an even and an odd column. The engine uses
    ///
    ///     q = col
    ///     r = row - (col + (col &amp; 1)) / 2
    ///
    /// which is odd-q offset over flat-top hexes arranged in columns, with row
    /// increasing southward. Nothing in this file touches the game; it is
    /// compiled into the offline test program as well as the mod.
    public static class HexGrid {

        /// Hex faces, clockwise from north. Opposite(d) == (d + 3) % 6.
        public const int N = 0, NE = 1, SE = 2, S = 3, SW = 4, NW = 5;
        public const int Faces = 6;

        /// Column delta per face.
        static readonly int[] ColStep = { 0, 1, 1, 0, -1, -1 };
        /// Row delta per face, even column then odd column.
        static readonly int[] RowStepEven = { -1, 0, 1, 1, 1, 0 };
        static readonly int[] RowStepOdd = { -1, -1, 0, 1, 0, -1 };

        public static int Opposite(int face) {
            return (face + 3) % Faces;
        }

        public static void Axial(int col, int row, out int q, out int r) {
            q = col;
            r = row - (col + (col & 1)) / 2;
        }

        /// Hex distance between two offset cells, matching Utils.GetHeuristicDistance.
        public static int Distance(int colA, int rowA, int colB, int rowB) {
            int qa, ra, qb, rb;
            Axial(colA, rowA, out qa, out ra);
            Axial(colB, rowB, out qb, out rb);
            int dq = qa - qb;
            int dr = ra - rb;
            int ds = (-qa - ra) - (-qb - rb);
            int m = Math.Abs(dq);
            if (Math.Abs(dr) > m) m = Math.Abs(dr);
            if (Math.Abs(ds) > m) m = Math.Abs(ds);
            return m;
        }

        /// The cell reached by stepping one face from (col,row).
        public static void Step(int col, int row, int face, out int outCol, out int outRow) {
            if (face < 0 || face >= Faces) { outCol = col; outRow = row; return; }
            bool odd = (col & 1) != 0;
            outCol = col + ColStep[face];
            outRow = row + (odd ? RowStepOdd[face] : RowStepEven[face]);
        }

        /// Which face of (fromCol,fromRow) points at an adjacent cell, or -1.
        public static int AdjacentFace(int fromCol, int fromRow, int toCol, int toRow) {
            for (int f = 0; f < Faces; f++) {
                int c, r;
                Step(fromCol, fromRow, f, out c, out r);
                if (c == toCol && r == toRow) return f;
            }
            return -1;
        }

        /// The face of `from` that best points at `to`, for any separation.
        /// Adjacent cells resolve exactly; distant cells resolve to the face
        /// whose axis is closest to the true bearing. Returns -1 for the same
        /// cell, since a bearing to yourself has no meaning.
        public static int BearingFace(int fromCol, int fromRow, int toCol, int toRow) {
            if (fromCol == toCol && fromRow == toRow) return -1;
            int exact = AdjacentFace(fromCol, fromRow, toCol, toRow);
            if (exact >= 0) return exact;

            // Work in cube space so the comparison is isotropic. Project the
            // separation onto each face axis and take the largest.
            int q0, r0, q1, r1;
            Axial(fromCol, fromRow, out q0, out r0);
            Axial(toCol, toRow, out q1, out r1);
            int dq = q1 - q0, dr = r1 - r0;
            int ds = -dq - dr;

            int best = -1;
            long bestScore = long.MinValue;
            for (int f = 0; f < Faces; f++) {
                int fc, fr;
                Step(fromCol, fromRow, f, out fc, out fr);
                int fq, frr;
                Axial(fc, fr, out fq, out frr);
                int aq = fq - q0, ar = frr - r0;
                int asx = -aq - ar;
                // Dot product in cube space (negated cross terms cancel for
                // unit hex vectors), scaled so ties break toward lower face.
                long score = (long)dq * aq + (long)dr * ar + (long)ds * asx;
                if (score > bestScore) { bestScore = score; best = f; }
            }
            return best;
        }

        public static bool InBounds(int col, int row, int sizeX, int sizeY) {
            return col >= 0 && row >= 0 && col < sizeX && row < sizeY;
        }
    }
}
