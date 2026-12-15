using System;
using System.Collections.Generic;
using System.IO;

namespace GatesOfGeorgia.Field {

    /// The build already names every counter "GOG <proper name> [key]", and
    /// the key is a permanent unique scenario key. Field Command reads that
    /// key rather than matching on display text, so renaming a counter for
    /// clarity cannot silently detach it from its command.
    public static class UnitKey {

        public const string Prefix = "GOG ";

        /// The bracketed key, or null if the name is not one of ours. A unit
        /// without a key is left entirely to the stock rules.
        public static string Of(string unitName) {
            if (unitName == null) return null;
            if (!unitName.StartsWith(Prefix, StringComparison.Ordinal) && !unitName.StartsWith("ANA ", StringComparison.Ordinal)) return null;
            if (!unitName.EndsWith("]", StringComparison.Ordinal)) return null;
            int open = unitName.LastIndexOf(" [", StringComparison.Ordinal);
            if (open < Prefix.Length) return null;
            int start = open + 2;
            int length = unitName.Length - start - 1;
            if (length <= 0) return null;
            string key = unitName.Substring(start, length);
            if (unitName.StartsWith("ANA ", StringComparison.Ordinal) && key.StartsWith("HQ ", StringComparison.Ordinal)) key = key.Substring(3);
            if (key.Length == 0) return null;
            for (int i = 0; i < key.Length; i++) {
                char c = key[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-';
                if (!ok) return null;
            }
            return key;
        }
    }

    public enum FieldRole { Army, Corps, Division, Cavalry, Artillery, Engineer }

    public sealed class Formation {
        public readonly string Key;
        public readonly string Side;
        public readonly string Parent;   // null for an army commander
        public readonly FieldRole Role;

        public Formation(string key, string side, string parent, FieldRole role) {
            Key = key; Side = side; Parent = parent; Role = role;
        }

        public bool IsCommand {
            get { return Role == FieldRole.Army || Role == FieldRole.Corps; }
        }
    }

    /// Who belongs to whom. Parsed from an embedded table of the form
    ///
    ///     side | formation key | parent key or - | role
    ///
    /// Validated on load: every parent must exist, must be on the same side,
    /// must itself be a command, and the graph must have no cycle and exactly
    /// one army per side.
    public sealed class OrderOfBattle {

        readonly Dictionary<string, Formation> byKey =
            new Dictionary<string, Formation>(StringComparer.Ordinal);
        readonly Dictionary<string, List<string>> armiesOfSide =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        public OrderOfBattle(TextReader source) {
            if (source == null) throw new ArgumentNullException("source");
            string line;
            int number = 0;
            while ((line = source.ReadLine()) != null) {
                number++;
                int hash = line.IndexOf('#');
                if (hash >= 0) line = line.Substring(0, hash);
                line = line.Trim();
                if (line.Length == 0) continue;
                string[] cells = line.Split('|');
                if (cells.Length != 4)
                    throw new InvalidDataException("order-of-battle line " + number + ": expected four fields");
                string side = cells[0].Trim();
                string key = cells[1].Trim();
                string parent = cells[2].Trim();
                string role = cells[3].Trim();
                if (side.Length == 0 || key.Length == 0 || role.Length == 0)
                    throw new InvalidDataException("order-of-battle line " + number + ": empty field");
                if (byKey.ContainsKey(key))
                    throw new InvalidDataException("order-of-battle line " + number + ": duplicate key " + key);

                FieldRole parsed;
                if (!TryRole(role, out parsed))
                    throw new InvalidDataException("order-of-battle line " + number + ": unknown role " + role);
                if (parent == "-") parent = null;
                if (parsed == FieldRole.Army) {
                    if (parent != null)
                        throw new InvalidDataException("order-of-battle line " + number + ": an army has no parent");
                    List<string> armies;
                    if (!armiesOfSide.TryGetValue(side, out armies)) {
                        armies = new List<string>();
                        armiesOfSide[side] = armies;
                    }
                    armies.Add(key);
                } else if (parent == null) {
                    throw new InvalidDataException("order-of-battle line " + number + ": " + key + " needs a parent");
                }
                byKey[key] = new Formation(key, side, parent, parsed);
            }

            if (byKey.Count == 0) throw new InvalidDataException("order-of-battle is empty");
            if (armiesOfSide.Count == 0) throw new InvalidDataException("order-of-battle has no army commander");

            foreach (KeyValuePair<string, Formation> pair in byKey) {
                Formation f = pair.Value;
                if (f.Parent == null) continue;
                Formation up;
                if (!byKey.TryGetValue(f.Parent, out up))
                    throw new InvalidDataException("order-of-battle: " + f.Key + " reports to unknown " + f.Parent);
                if (!up.IsCommand)
                    throw new InvalidDataException("order-of-battle: " + f.Key + " reports to non-command " + f.Parent);
                if (up.Side != f.Side)
                    throw new InvalidDataException("order-of-battle: " + f.Key + " reports across sides");
                // Walk to the root; a cycle shows up as an over-long walk.
                int guard = 0;
                Formation walk = f;
                while (walk.Parent != null) {
                    walk = byKey[walk.Parent];
                    if (++guard > byKey.Count)
                        throw new InvalidDataException("order-of-battle: command cycle at " + f.Key);
                }
                if (walk.Role != FieldRole.Army)
                    throw new InvalidDataException("order-of-battle: " + f.Key + " does not reach an army");
            }
        }

        static bool TryRole(string text, out FieldRole role) {
            switch (text) {
                case "army": role = FieldRole.Army; return true;
                case "corps": role = FieldRole.Corps; return true;
                case "division": role = FieldRole.Division; return true;
                case "cavalry": role = FieldRole.Cavalry; return true;
                case "artillery": role = FieldRole.Artillery; return true;
                case "engineer": role = FieldRole.Engineer; return true;
            }
            role = FieldRole.Division;
            return false;
        }

        public int Count { get { return byKey.Count; } }

        public Formation Find(string key) {
            if (key == null) return null;
            Formation f;
            return byKey.TryGetValue(key, out f) ? f : null;
        }

        public Formation FindByUnitName(string unitName) {
            return Find(UnitKey.Of(unitName));
        }

        /// Every top-level command on a side. The Federal army has three of
        /// them in this build - Thomas, McPherson and Schofield - because
        /// those are the counters that exist and that is the level at which
        /// the three armies actually manoeuvred. The Confederate side has one.
        public IList<string> Armies(string side) {
            List<string> armies;
            if (side != null && armiesOfSide.TryGetValue(side, out armies)) return armies;
            return new List<string>();
        }

        /// The army a formation ultimately belongs to, or null.
        public string ArmyOf(string key) {
            Formation f = Find(key);
            if (f == null) return null;
            int guard = 0;
            while (f.Parent != null && ++guard <= byKey.Count) {
                Formation up = Find(f.Parent);
                if (up == null) return null;
                f = up;
            }
            return f.Role == FieldRole.Army ? f.Key : null;
        }

        /// The immediate superior, then the army, in that order. Command reach
        /// is measured to the first of these that is present on the board.
        public IEnumerable<string> ChainOfCommand(string key) {
            Formation f = Find(key);
            if (f == null) yield break;
            int guard = 0;
            string parent = f.Parent;
            while (parent != null && ++guard <= byKey.Count) {
                yield return parent;
                Formation up = Find(parent);
                if (up == null) break;
                parent = up.Parent;
            }
        }
    }
}
