using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace GatesOfGeorgia.Field {

    /// Every seam this module leans on, declared in one place and checked
    /// before anything is patched.
    ///
    /// The existing Gates modules each validate their own hooks and fall back
    /// to stock on failure, which is right, but the only trace of a failure is
    /// a line in Player.log. After a game update that moves one method, half a
    /// design can quietly stop existing and the campaign plays differently
    /// with no visible sign. This class exists so that cannot happen silently:
    /// it collects the result for every module and the entry point reports it
    /// once, in the client.
    public sealed class SeamAudit {

        public sealed class Requirement {
            public readonly string Owner;
            public readonly string Description;
            public readonly Func<bool> Check;
            public Requirement(string owner, string description, Func<bool> check) {
                Owner = owner; Description = description; Check = check;
            }
        }

        readonly List<Requirement> wanted = new List<Requirement>();
        readonly List<string> failures = new List<string>();
        readonly List<string> armed = new List<string>();
        readonly List<string> skipped = new List<string>();

        public void Method(string owner, Type type, string name, Type returns, params Type[] args) {
            string what = (type == null ? "?" : type.Name) + "." + name;
            wanted.Add(new Requirement(owner, what, delegate {
                if (type == null) return false;
                MethodInfo m = (args == null || args.Length == 0)
                    ? AccessTools.Method(type, name)
                    : AccessTools.Method(type, name, args);
                return m != null && m.ReturnType == returns;
            }));
        }

        public void Field(string owner, Type type, string name, Type expected) {
            string what = (type == null ? "?" : type.Name) + "." + name;
            wanted.Add(new Requirement(owner, what, delegate {
                if (type == null) return false;
                FieldInfo f = AccessTools.Field(type, name);
                return f != null && (expected == null || f.FieldType == expected);
            }));
        }

        public void Property(string owner, Type type, string name, Type expected) {
            string what = (type == null ? "?" : type.Name) + "::" + name;
            wanted.Add(new Requirement(owner, what, delegate {
                if (type == null) return false;
                PropertyInfo p = AccessTools.Property(type, name);
                return p != null && (expected == null || p.PropertyType == expected);
            }));
        }

        /// True when every seam declared for `owner` is present. Records the
        /// ones that are not.
        public bool Holds(string owner) {
            bool ok = true;
            for (int i = 0; i < wanted.Count; i++) {
                Requirement r = wanted[i];
                if (r.Owner != owner) continue;
                bool present;
                try { present = r.Check(); } catch { present = false; }
                if (!present) {
                    ok = false;
                    failures.Add(owner + ": " + r.Description);
                }
            }
            return ok;
        }

        public void Armed(string module) { armed.Add(module); }
        public void Skipped(string module, string why) { skipped.Add(module + " (" + why + ")"); }

        public int ArmedCount { get { return armed.Count; } }
        public int SkippedCount { get { return skipped.Count; } }
        public IList<string> Failures { get { return failures; } }

        /// One line for the client. Short enough to read in a toast.
        public string Headline() {
            StringBuilder sb = new StringBuilder();
            sb.Append("Field Command: ");
            if (armed.Count == 0) sb.Append("nothing armed");
            else { sb.Append(armed.Count); sb.Append(" of "); sb.Append(armed.Count + skipped.Count); sb.Append(" rules armed"); }
            if (skipped.Count != 0) {
                sb.Append(" - stock rules kept for ");
                for (int i = 0; i < skipped.Count; i++) {
                    if (i > 0) sb.Append(", ");
                    sb.Append(skipped[i]);
                }
            }
            sb.Append('.');
            return sb.ToString();
        }

        /// The full account, for Player.log. The caller prefixes the module
        /// name, so this does not repeat it.
        public string Report() {
            StringBuilder sb = new StringBuilder();
            sb.Append("seam audit. armed: ");
            sb.Append(armed.Count == 0 ? "none" : string.Join(", ", armed.ToArray()));
            sb.Append(". skipped: ");
            sb.Append(skipped.Count == 0 ? "none" : string.Join(", ", skipped.ToArray()));
            sb.Append('.');
            if (failures.Count != 0) {
                sb.Append(" missing seams: ");
                sb.Append(string.Join("; ", failures.ToArray()));
                sb.Append('.');
            }
            return sb.ToString();
        }
    }
}
