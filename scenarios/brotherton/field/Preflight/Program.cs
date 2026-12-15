using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

/// Pre-flight for Gates.Field.dll, run outside the game.
///
/// Checks the three things that can make a Hex of Steel mod assembly load and
/// then quietly do nothing:
///
///   1. the entry class is discoverable the way ModBase.LoadAssemblies looks
///      for it - a concrete public GameModification subclass with a public
///      (Mod) constructor;
///   2. the embedded data tables are present under the names the mod asks for,
///      and parse;
///   3. every Harmony seam the mod declares is present in the installed
///      Assembly-CSharp, checked by the mod's own SeamAudit rather than by a
///      separate list that could drift.
///
/// Usage: Preflight.exe <Gates.Field.dll> <Managed folder> <0Harmony.dll>
public static class Preflight {

    static string managed, harmonyPath;
    static int problems;

    /// The game's Managed folder carries its own mscorlib, System and
    /// System.Core. Loading any of those as an ordinary assembly puts a second
    /// copy of the system module in the domain, and the next call into one of
    /// its ECall methods fails with "ECall methods must be packaged into a
    /// system module". They must come from the running framework instead.
    static readonly string[] SystemAssemblies = {
        "mscorlib", "System", "System.Core", "System.Xml", "System.Data",
        "System.Runtime", "System.Configuration", "System.Numerics"
    };

    static Assembly Resolve(object sender, ResolveEventArgs e) {
        string name = new AssemblyName(e.Name).Name;
        for (int i = 0; i < SystemAssemblies.Length; i++)
            if (string.Equals(name, SystemAssemblies[i], StringComparison.OrdinalIgnoreCase))
                return null;
        if (name == "0Harmony" && File.Exists(harmonyPath)) return Assembly.LoadFrom(harmonyPath);
        string p = Path.Combine(managed, name + ".dll");
        if (File.Exists(p)) return Assembly.LoadFrom(p);
        return null;
    }

    static void Ok(bool condition, string what) {
        Console.WriteLine((condition ? "ok       " : "PROBLEM  ") + what);
        if (!condition) problems++;
    }

    public static int Main(string[] argv) {
        if (argv.Length < 3) {
            Console.WriteLine("usage: Preflight.exe <Gates.Field.dll> <Managed> <0Harmony.dll>");
            return 2;
        }
        string modPath = argv[0];
        managed = argv[1];
        harmonyPath = argv[2];
        AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(Resolve);
        int result=Run(modPath);
        if(argv.Length>3) {
            Assembly ui=Assembly.LoadFrom(argv[3]);Assembly game=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
            Type b=game.GetType("GameModification");int entries=0;
            foreach(Type t in ui.GetTypes())if(!t.IsAbstract && b.IsAssignableFrom(t))entries++;
            Ok(entries==1,"Field Desk has exactly one native mod entry point");
            Type dock=ui.GetType("CounterDock");
            Ok(dock!=null && (bool)dock.GetMethod("CheckSdk").Invoke(null,null),"native counter overlay fields and refresh hooks present");
        }
        return result==0 && problems==0?0:1;
    }

    static int Run(string modPath) {
        Assembly mod = Assembly.LoadFrom(modPath);
        Assembly game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));

        // ---- 1. the entry class ---------------------------------------------
        Type baseType = game.GetType("GameModification");
        Ok(baseType != null, "the game exposes GameModification");
        if (baseType == null) return 1;

        List<Type> entries = new List<Type>();
        Type[] all = mod.GetTypes();
        for (int i = 0; i < all.Length; i++)
            if (!all[i].IsAbstract && baseType.IsAssignableFrom(all[i])) entries.Add(all[i]);

        Ok(entries.Count == 1, "exactly one entry class (" + entries.Count + ")");
        if (entries.Count != 1) return 1;
        Type entry = entries[0];
        Console.WriteLine("         entry: " + entry.FullName);
        Ok(entry.IsPublic, "the entry class is public");
        Ok(!entry.IsGenericTypeDefinition, "the entry class is not generic");

        Type modType = game.GetType("Mod");
        Ok(modType != null, "the game exposes Mod");
        ConstructorInfo ctor = entry.GetConstructor(new Type[] { modType });
        Ok(ctor != null && ctor.IsPublic, "a public (Mod) constructor");

        MethodInfo init = entry.GetMethod("OnModInitialization", new Type[] { modType });
        MethodInfo unload = entry.GetMethod("OnModUnloaded", Type.EmptyTypes);
        Ok(init != null && init.DeclaringType == entry, "OnModInitialization is overridden");
        Ok(unload != null && unload.DeclaringType == entry, "OnModUnloaded is overridden");

        // ---- 2. the embedded tables -----------------------------------------
        string[] wanted = { "GatesOfGeorgia.Field.Rules", "GatesOfGeorgia.Field.OrderOfBattle" };
        for (int i = 0; i < wanted.Length; i++) {
            Stream s = mod.GetManifestResourceStream(wanted[i]);
            Ok(s != null, "embedded resource " + wanted[i]);
            if (s != null) s.Dispose();
        }

        Type rulesType = mod.GetType("GatesOfGeorgia.Field.FieldRules");
        Type rosterType = mod.GetType("GatesOfGeorgia.Field.OrderOfBattle");
        Type settingsType = mod.GetType("GatesOfGeorgia.Field.FieldSettings");
        Ok(rulesType != null && rosterType != null && settingsType != null,
            "the rules types are present in the assembly");

        object settings = null;
        if (rulesType != null && settingsType != null) {
            try {
                using (Stream s = mod.GetManifestResourceStream(wanted[0]))
                using (StreamReader r = new StreamReader(s)) {
                    object rules = Activator.CreateInstance(rulesType, new object[] { r });
                    settings = Activator.CreateInstance(settingsType, new object[] { rules });
                }
                Ok(true, "the embedded rules table parses and validates");
            } catch (Exception e) {
                Ok(false, "the embedded rules table: " + Unwrap(e));
            }
        }
        if (rosterType != null) {
            try {
                using (Stream s = mod.GetManifestResourceStream(wanted[1]))
                using (StreamReader r = new StreamReader(s)) {
                    object roster = Activator.CreateInstance(rosterType, new object[] { r });
                    PropertyInfo count = rosterType.GetProperty("Count");
                    Ok((int)count.GetValue(roster,null)==10,"exactly ten tactical formations");
                }
                Ok(true, "the embedded order of battle parses and validates");
            } catch (Exception e) {
                Ok(false, "the embedded order of battle: " + Unwrap(e));
            }
        }

        // ---- 3. every declared seam -----------------------------------------
        Type auditType = mod.GetType("GatesOfGeorgia.Field.SeamAudit");
        Ok(auditType != null, "SeamAudit is present");
        if (auditType == null) return problems == 0 ? 0 : 1;

        object audit = Activator.CreateInstance(auditType);
        string[] modules = { "CombatMod", "CohesionMod", "CommandMod", "HaulMod",
                             "ConductMod", "FacingWatch" };
        List<string> owners = new List<string>();
        for (int i = 0; i < modules.Length; i++) {
            Type t = mod.GetType("GatesOfGeorgia.Field." + modules[i]);
            if (t == null) { Ok(false, modules[i] + " is present"); continue; }
            MethodInfo declare = t.GetMethod("Declare",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (declare == null) { Ok(false, modules[i] + " declares its seams"); continue; }
            declare.Invoke(null, new object[] { audit });
            owners.Add(modules[i]);
        }
        Ok(owners.Count == modules.Length, "all " + modules.Length + " modules declared their seams");

        MethodInfo holds = auditType.GetMethod("Holds");
        string[] ownerNames = { "combat", "cohesion", "command", "haul", "conduct", "facing" };
        for (int i = 0; i < ownerNames.Length; i++) {
            bool present = (bool)holds.Invoke(audit, new object[] { ownerNames[i] });
            Ok(present, "every seam for \"" + ownerNames[i] + "\" is present in the installed game");
        }

        PropertyInfo failures = auditType.GetProperty("Failures");
        System.Collections.IList list = (System.Collections.IList)failures.GetValue(audit, null);
        if (list != null && list.Count != 0) {
            Console.WriteLine();
            Console.WriteLine("missing seams:");
            for (int i = 0; i < list.Count; i++) Console.WriteLine("   " + list[i]);
        }

        // A spot check that the settings really did come out typed and sane.
        if (settings != null) {
            FieldInfo armed = settingsType.GetField("DoWorks");
            Ok(armed != null && (bool)armed.GetValue(settings), "the works rule is switched on");
        }

        Type store=mod.GetType("GatesOfGeorgia.Field.ModStore");
        Ok(store!=null && (bool)store.GetMethod("Bind").Invoke(null,null),"native persistent mod bag binding");

        // ---- 4. the on-disk override ----------------------------------------
        Overrides(mod, rulesType);

        Console.WriteLine();
        Console.WriteLine(problems == 0
            ? "pre-flight clean: the assembly will load and every seam it needs exists"
            : (problems + " problem(s) found"));
        return problems == 0 ? 0 : 1;
    }

    /// A player who installs the zip has no compiler, so the two tables can
    /// also sit loose in the mod folder and take precedence over the copies
    /// built into the assembly. That path is worth proving: it has to read the
    /// file when there is one, fall back when there is not, and refuse a file
    /// that is present but broken rather than silently using the embedded copy
    /// - which would mean somebody's edit quietly did nothing.
    static void Overrides(Assembly mod, Type rulesType) {
        Type entry = mod.GetType("GatesOfGeorgia.Field.GatesFieldMod");
        MethodInfo open = entry == null ? null : entry.GetMethod("Open",
            BindingFlags.NonPublic | BindingFlags.Static);
        Ok(open != null, "the on-disk override path exists");
        if (open == null || rulesType == null) return;

        string folder = Path.Combine(Path.GetTempPath(), "gates-field-preflight");
        Directory.CreateDirectory(folder);
        try {
            // Nothing on disk: must fall back to the embedded table.
            int embedded = CountSettings(open, rulesType, folder);
            Ok(embedded > 30, "falls back to the embedded table (" + embedded + " settings)");

            // A valid file on disk: must be preferred. Give it one setting the
            // embedded table cannot have, and read it back.
            string path = Path.Combine(folder, "field-rules.txt");
            File.WriteAllText(path, EmbeddedText(mod) + "\nzzz_preflight_marker = 1\n");
            object loose = Invoke(open, folder, "field-rules.txt", "GatesOfGeorgia.Field.Rules", rulesType);
            MethodInfo has = rulesType.GetMethod("Has");
            Ok(loose != null && (bool)has.Invoke(loose, new object[] { "zzz_preflight_marker" }),
                "a table in the mod folder is preferred over the embedded one");

            // A broken file on disk: must throw rather than fall back.
            File.WriteAllText(path, "this is not a setting");
            bool threw = false;
            try { Invoke(open, folder, "field-rules.txt", "GatesOfGeorgia.Field.Rules", rulesType); }
            catch { threw = true; }
            Ok(threw, "a broken table in the mod folder stops the module instead of being ignored");
        } catch (Exception e) {
            Ok(false, "the on-disk override path: " + Unwrap(e));
        } finally {
            try { Directory.Delete(folder, true); } catch { }
        }
    }

    static string EmbeddedText(Assembly mod) {
        using (Stream s = mod.GetManifestResourceStream("GatesOfGeorgia.Field.Rules"))
        using (StreamReader r = new StreamReader(s))
            return r.ReadToEnd();
    }

    static object Invoke(MethodInfo open, string folder, string file, string resource, Type rulesType) {
        object reader = open.Invoke(null, new object[] { folder, file, resource });
        using ((IDisposable)reader)
            return Activator.CreateInstance(rulesType, new object[] { reader });
    }

    static int CountSettings(MethodInfo open, Type rulesType, string folder) {
        object rules = Invoke(open, folder, "field-rules.txt", "GatesOfGeorgia.Field.Rules", rulesType);
        return (int)rulesType.GetProperty("Count").GetValue(rules, null);
    }

    static string Unwrap(Exception e) {
        while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
        return e.Message;
    }
}


