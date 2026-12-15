using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GatesOfGeorgia.Field {

    /// Compact codecs for the state Field Command has to keep across a save.
    ///
    /// The engine's save is a binary graph of its own types, so a mod cannot
    /// add a field to Unit. It can, however, write into the per-save mod
    /// property bag the engine serialises for exactly this purpose. These
    /// codecs keep what goes in there small, printable and strictly validated,
    /// so a corrupt or hand-edited value is rejected rather than half-read.
    public static class Packed {

        public const int Version = 1;
        public const int MaxEntries = 512;

        // ---- per-unit integer state, used for strain -------------------------

        public static string EncodeMap(IEnumerable<KeyValuePair<int, int>> values,
                                        int min, int max) {
            StringBuilder sb = new StringBuilder();
            sb.Append(Version.ToString(CultureInfo.InvariantCulture));
            sb.Append(';');
            if (values != null) {
                bool first = true;
                int written = 0;
                foreach (KeyValuePair<int, int> pair in values) {
                    int v = pair.Value;
                    if (v < min) v = min;
                    if (v > max) v = max;
                    if (v == min) continue;              // the default costs nothing to omit
                    if (written >= MaxEntries) break;
                    if (!first) sb.Append(',');
                    sb.Append(pair.Key.ToString(CultureInfo.InvariantCulture));
                    sb.Append(':');
                    sb.Append(v.ToString(CultureInfo.InvariantCulture));
                    first = false;
                    written++;
                }
            }
            return sb.ToString();
        }

        /// Returns false and an empty map for anything it does not fully
        /// understand. Callers treat that as "no state yet".
        public static bool TryDecodeMap(string text, int min, int max,
                                         out Dictionary<int, int> values) {
            values = new Dictionary<int, int>();
            if (string.IsNullOrEmpty(text)) return false;
            int semi = text.IndexOf(';');
            if (semi <= 0) return false;
            int version;
            if (!int.TryParse(text.Substring(0, semi), NumberStyles.Integer,
                              CultureInfo.InvariantCulture, out version)) return false;
            if (version != Version) return false;
            string body = text.Substring(semi + 1);
            if (body.Length == 0) return true;

            string[] cells = body.Split(',');
            if (cells.Length > MaxEntries) return false;
            for (int i = 0; i < cells.Length; i++) {
                string cell = cells[i];
                int colon = cell.IndexOf(':');
                if (colon <= 0 || colon == cell.Length - 1) { values.Clear(); return false; }
                int key, value;
                if (!int.TryParse(cell.Substring(0, colon), NumberStyles.Integer,
                                  CultureInfo.InvariantCulture, out key)
                    || !int.TryParse(cell.Substring(colon + 1), NumberStyles.Integer,
                                     CultureInfo.InvariantCulture, out value)) {
                    values.Clear(); return false;
                }
                if (value < min || value > max) { values.Clear(); return false; }
                if (values.ContainsKey(key)) { values.Clear(); return false; }
                values[key] = value;
            }
            return true;
        }

        // ---- the facing calibration table ------------------------------------

        /// Eight slots, one per engine rotation, each holding the hex face
        /// that rotation was observed to mean, or -1 for not yet observed.
        public const int Rotations = 8;

        public static string EncodeFaces(int[] faces) {
            StringBuilder sb = new StringBuilder();
            sb.Append(Version.ToString(CultureInfo.InvariantCulture));
            sb.Append(';');
            for (int i = 0; i < Rotations; i++) {
                int f = (faces != null && i < faces.Length) ? faces[i] : -1;
                sb.Append(f >= 0 && f < HexGrid.Faces
                    ? (char)('0' + f)
                    : '-');
            }
            return sb.ToString();
        }

        public static bool TryDecodeFaces(string text, out int[] faces) {
            faces = new int[Rotations];
            for (int i = 0; i < Rotations; i++) faces[i] = -1;
            if (string.IsNullOrEmpty(text)) return false;
            int semi = text.IndexOf(';');
            if (semi <= 0) return false;
            int version;
            if (!int.TryParse(text.Substring(0, semi), NumberStyles.Integer,
                              CultureInfo.InvariantCulture, out version)) return false;
            if (version != Version) return false;
            string body = text.Substring(semi + 1);
            if (body.Length != Rotations) return false;
            for (int i = 0; i < Rotations; i++) {
                char c = body[i];
                if (c == '-') continue;
                if (c < '0' || c >= (char)('0' + HexGrid.Faces)) {
                    for (int j = 0; j < Rotations; j++) faces[j] = -1;
                    return false;
                }
                faces[i] = c - '0';
            }
            return true;
        }
    }
}
