using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GatesOfGeorgia.Field {

    /// Every magnitude in Field Command lives in one embedded text table so
    /// that balance can be argued about, and changed, without rebuilding a
    /// DLL. Nothing here reads the game.
    ///
    /// The parser is deliberately unforgiving. A typo should stop the module
    /// loading - and therefore leave the stock rule in place - rather than
    /// silently substitute a default and change the campaign behind the
    /// player's back.
    public sealed class FieldRules {

        readonly Dictionary<string, string> raw =
            new Dictionary<string, string>(StringComparer.Ordinal);

        public FieldRules(TextReader source) {
            if (source == null) throw new ArgumentNullException("source");
            string line;
            int number = 0;
            while ((line = source.ReadLine()) != null) {
                number++;
                int hash = line.IndexOf('#');
                if (hash >= 0) line = line.Substring(0, hash);
                line = line.Trim();
                if (line.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0 || eq == line.Length - 1)
                    throw new InvalidDataException("field-rules line " + number + ": expected key = value");
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (key.Length == 0 || value.Length == 0)
                    throw new InvalidDataException("field-rules line " + number + ": empty key or value");
                if (raw.ContainsKey(key))
                    throw new InvalidDataException("field-rules line " + number + ": duplicate key " + key);
                raw[key] = value;
            }
            if (raw.Count == 0) throw new InvalidDataException("field-rules is empty");
        }

        string Need(string key) {
            string v;
            if (!raw.TryGetValue(key, out v))
                throw new InvalidDataException("field-rules missing key " + key);
            return v;
        }

        public bool Has(string key) { return raw.ContainsKey(key); }
        public int Count { get { return raw.Count; } }

        /// The raw value, for keys that are lists of text rather than numbers.
        public string Text(string key) { return Need(key); }

        /// A comma separated list of non-empty trimmed strings.
        public string[] TextList(string key, int minimum) {
            string[] parts = Need(key).Split(',');
            List<string> kept = new List<string>();
            for (int i = 0; i < parts.Length; i++) {
                string piece = parts[i].Trim();
                if (piece.Length != 0) kept.Add(piece);
            }
            if (kept.Count < minimum)
                throw new InvalidDataException("field-rules key " + key + " needs at least "
                    + minimum + " entries");
            return kept.ToArray();
        }

        public double Number(string key, double min, double max) {
            double d;
            if (!double.TryParse(Need(key), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                throw new InvalidDataException("field-rules key " + key + " is not a number");
            if (d < min || d > max)
                throw new InvalidDataException("field-rules key " + key + " out of range [" + min + ", " + max + "]");
            return d;
        }

        public int Integer(string key, int min, int max) {
            int i;
            if (!int.TryParse(Need(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out i))
                throw new InvalidDataException("field-rules key " + key + " is not an integer");
            if (i < min || i > max)
                throw new InvalidDataException("field-rules key " + key + " out of range [" + min + ", " + max + "]");
            return i;
        }

        public bool Flag(string key) {
            string v = Need(key);
            if (string.Equals(v, "on", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase)
                || v == "1") return true;
            if (string.Equals(v, "off", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "false", StringComparison.OrdinalIgnoreCase)
                || v == "0") return false;
            throw new InvalidDataException("field-rules key " + key + " is not on/off");
        }

        /// A comma separated list of exactly `length` numbers.
        public double[] Curve(string key, int length, double min, double max) {
            string[] parts = Need(key).Split(',');
            if (parts.Length != length)
                throw new InvalidDataException("field-rules key " + key + " needs " + length + " values");
            double[] result = new double[length];
            for (int i = 0; i < length; i++) {
                double d;
                if (!double.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    throw new InvalidDataException("field-rules key " + key + " value " + (i + 1) + " is not a number");
                if (d < min || d > max)
                    throw new InvalidDataException("field-rules key " + key + " value " + (i + 1)
                        + " out of range [" + min + ", " + max + "]");
                result[i] = d;
            }
            return result;
        }

        /// A seven entry curve indexed by Arc offset, 0 (dead ahead) to 6.
        public double[] ArcCurve(string key, double min, double max) {
            return Curve(key, Arc.MaxOffset + 1, min, max);
        }
    }
}
