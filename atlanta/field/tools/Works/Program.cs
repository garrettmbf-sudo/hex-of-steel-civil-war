using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;

/// Sets a starting entrenchment level on the formations holding the authored
/// works hexes, in the native scenario files.
///
/// Why this belongs in the scenario rather than in the mod: the build
/// expresses its prepared positions - Rocky Face, Dug Gap, Little Kennesaw,
/// New Hope Church, Cheatham Hill, the Atlanta exterior line - as named tiles
/// carrying a large DamageModificator. That is terrain cover, and terrain
/// cover is only worth about a point and a half of damage at this scale, so
/// however it is re-weighted a hand-placed fortified ridge ends up weaker than
/// a division that simply dug in. The engine already has the right field for
/// this, Unit.EntrenchmentLevelOnStart, so the fix is to use it and let the
/// works rule do the rest.
///
/// A scenario file is a Deflate stream wrapping a BinaryFormatter graph of the
/// game's own types, which is why this references Assembly-CSharp and runs on
/// the .NET Framework. It writes nothing without -apply, and never without
/// taking a backup first.
///
/// Usage: Works.exe <Managed folder> <maps folder> [-apply] [-level N]
public static class WorksSetup {

    static string managed;
    static readonly string[] Sys = { "mscorlib", "System", "System.Core", "System.Xml",
                                     "System.Data", "System.Runtime", "System.Configuration" };
    static readonly string[] Markers = { "Works - ", "Fieldworks - " };

    static Assembly Resolve(object sender, ResolveEventArgs e) {
        string n = new AssemblyName(e.Name).Name;
        for (int i = 0; i < Sys.Length; i++)
            if (string.Equals(n, Sys[i], StringComparison.OrdinalIgnoreCase)) return null;
        string p = Path.Combine(managed, n + ".dll");
        if (File.Exists(p)) return Assembly.LoadFrom(p);
        return null;
    }

    public static int Main(string[] argv) {
        if (argv.Length < 2) {
            Console.WriteLine("usage: Works.exe <Managed> <maps folder> [-apply] [-level N]");
            return 2;
        }
        managed = argv[0];
        AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(Resolve);
        bool apply = false;
        int level = 2;
        for (int i = 2; i < argv.Length; i++) {
            if (argv[i] == "-apply") apply = true;
            else if (argv[i] == "-level" && i + 1 < argv.Length) level = int.Parse(argv[++i]);
        }
        return Run(argv[1], apply, level);
    }

    static object Load(string path) {
        byte[] raw = File.ReadAllBytes(path);
        using (MemoryStream source = new MemoryStream(raw))
        using (DeflateStream inflate = new DeflateStream(source, CompressionMode.Decompress))
        using (MemoryStream plain = new MemoryStream()) {
            inflate.CopyTo(plain);
            plain.Position = 0;
            BinaryFormatter formatter = new BinaryFormatter();
            return formatter.Deserialize(plain);
        }
    }

    static void Save(object graph, string path) {
        using (MemoryStream plain = new MemoryStream()) {
            new BinaryFormatter().Serialize(plain, graph);
            plain.Position = 0;
            using (MemoryStream packed = new MemoryStream()) {
                using (DeflateStream deflate = new DeflateStream(packed, CompressionMode.Compress, true))
                    plain.CopyTo(deflate);
                File.WriteAllBytes(path, packed.ToArray());
            }
        }
    }

    /// Stronger ground gets a stronger starting position. The thresholds
    /// follow the build's own authored cover values: Rocky Face and Little
    /// Kennesaw carry 34, New Hope Church 22, Cheatham Hill and the Atlanta
    /// exterior line 10.
    static int Grade(object damageModificator, int cap) {
        int cover = 0;
        try { cover = Convert.ToInt32(damageModificator); } catch { cover = 0; }
        int want = cover >= 30 ? 3 : (cover >= 18 ? 2 : 1);
        if (want > cap) want = cap;
        return want;
    }

    static bool Fortified(string name) {
        if (string.IsNullOrEmpty(name)) return false;
        for (int i = 0; i < Markers.Length; i++)
            if (name.IndexOf(Markers[i], StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    static int Run(string maps, bool apply, int level) {
        string[] files = Directory.GetFiles(maps, "*.sav");
        Console.WriteLine(apply
            ? ("APPLYING starting entrenchment level " + level)
            : "DRY RUN - nothing will be written; pass -apply to write");
        Console.WriteLine();

        int touchedTotal = 0;
        for (int f = 0; f < files.Length; f++) {
            string path = files[f];
            Console.WriteLine("=== " + Path.GetFileName(path));
            object data;
            try { data = Load(path); }
            catch (Exception e) { Console.WriteLine("    could not read: " + Unwrap(e)); continue; }

            object map = Get(data, "map");
            if (map == null) { Console.WriteLine("    no map in this file"); continue; }
            Array tiles = Get(map, "TilesTable") as Array;
            if (tiles == null) { Console.WriteLine("    no tile table"); continue; }
            Console.WriteLine("    scenario: " + Get(map, "ScenarioName"));
            Console.WriteLine("    board:    " + Get(map, "SizeX") + " x " + Get(map, "SizeY"));

            int works = 0, held = 0, touched = 0;
            List<string> lines = new List<string>();
            int sizeX = tiles.GetLength(0), sizeY = tiles.GetLength(1);
            for (int x = 0; x < sizeX; x++) {
                for (int y = 0; y < sizeY; y++) {
                    object tile = tiles.GetValue(x, y);
                    if (tile == null) continue;
                    string name = Get(tile, "Name") as string;
                    if (!Fortified(name)) continue;
                    works++;
                    object unit = Get(tile, "GroundUnit");
                    if (unit == null) continue;
                    held++;
                    object mod = Get(tile, "DamageModificator");
                    int want = Grade(mod, level);
                    object current = Get(unit, "EntrenchmentLevelOnStart");
                    string unitName = Get(unit, "Name") as string;
                    string country = Get(unit, "Country") as string;
                    lines.Add("      " + name + "  [" + x + "," + y + "]  "
                        + unitName + " (" + country + ")  on-start was "
                        + (current == null ? "unset" : current.ToString())
                        + "  cover " + mod + " -> level " + want);
                    if (apply) {
                        Set(unit, "EntrenchmentLevelOnStart", (byte)want);
                        touched++;
                    }
                }
            }
            Console.WriteLine("    authored works hexes: " + works + ", of which held at start: " + held);
            for (int i = 0; i < lines.Count; i++) Console.WriteLine(lines[i]);

            if (apply && touched > 0) {
                string backup = path + ".before-field-command";
                if (!File.Exists(backup)) File.Copy(path, backup);
                Save(data, path);
                Console.WriteLine("    wrote " + touched + " formation(s); backup at "
                    + Path.GetFileName(backup));
                // Read it straight back and confirm.
                object again = Load(path);
                Console.WriteLine("    reread ok: scenario " + Get(Get(again, "map"), "ScenarioName"));
            }
            touchedTotal += touched;
            Console.WriteLine();
        }
        Console.WriteLine(apply ? ("done, " + touchedTotal + " formation(s) changed")
                                : "dry run complete");
        return 0;
    }

    // ---- reflection helpers ------------------------------------------------

    static object Get(object target, string member) {
        if (target == null) return null;
        Type t = target.GetType();
        BindingFlags fl = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        PropertyInfo p = t.GetProperty(member, fl);
        if (p != null) return p.GetValue(target, null);
        FieldInfo fi = t.GetField(member, fl);
        if (fi != null) return fi.GetValue(target);
        return null;
    }

    static void Set(object target, string member, object value) {
        Type t = target.GetType();
        BindingFlags fl = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        PropertyInfo p = t.GetProperty(member, fl);
        if (p != null && p.GetSetMethod(true) != null) { p.SetValue(target, value, null); return; }
        FieldInfo fi = t.GetField(member, fl);
        if (fi != null) { fi.SetValue(target, value); return; }
        throw new MissingMemberException(t.Name, member);
    }

    static string Unwrap(Exception e) {
        while (e.InnerException != null) e = e.InnerException;
        return e.GetType().Name + ": " + e.Message;
    }
}

