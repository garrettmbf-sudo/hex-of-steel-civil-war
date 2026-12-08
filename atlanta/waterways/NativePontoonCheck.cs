// Standalone native-data fixture. It does not launch Unity or prove UI deployment.
// build-native-check.py compiles this against the installed .NET Framework.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;

internal static class NativePontoonCheck
{
    private static Assembly game;
    private static Type unitType;
    private static int checks, failures;

    private static object Value(object unit, string name)
    {
        return unitType.GetProperty(name).GetValue(unit, null);
    }

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) { failures++; Console.WriteLine("FAIL " + message); }
    }

    private static bool Flag(object unit, string name) { return (bool)Value(unit, name); }
    private static string Text(object unit, string name) { return (string)Value(unit, name); }

    // Read the shipped unit records without invoking OfficialUnits.Load or its
    // Unity-dependent streaming-assets path. Only the trusted installed file is
    // deserialized. Its envelope becomes this inert container; Units stay native.
    [Serializable]
    private sealed class OfficialEnvelope : ISerializable
    {
        internal readonly IEnumerable Units;
        private OfficialEnvelope(SerializationInfo info, StreamingContext context)
        {
            Units = (IEnumerable)info.GetValue("<Units>k__BackingField", typeof(object));
        }
        public void GetObjectData(SerializationInfo info, StreamingContext context)
        { throw new NotSupportedException("Read-only fixture"); }
    }

    private sealed class OfficialBinder : SerializationBinder
    {
        public override Type BindToType(string assemblyName, string typeName)
        {
            if (typeName == "OfficialUnits") return typeof(OfficialEnvelope);
            if (assemblyName.StartsWith("Assembly-CSharp,")) return game.GetType(typeName, true);
            return Type.GetType(typeName + ", " + assemblyName, true);
        }
    }

    private static object Find(IEnumerable units, string country, string name)
    {
        return units.Cast<object>().Single(u => Text(u, "Country") == country && Text(u, "Name") == name);
    }

    private static void CheckPontoon(IEnumerable units, object native, string country,
                                     string name, int limit, int cost)
    {
        object unit = units.Cast<object>().SingleOrDefault(u =>
            Text(u, "Country") == country && Text(u, "Name") == name);
        Check(unit != null, country + " purchased pontoon exists: " + name);
        if (unit == null) return;

        string[] nativeFields = {
            "Type", "FilterType", "MaxMP", "MaxHP", "Armour", "SoftDamage",
            "HardDamage", "AirDamage", "Visibility", "Range", "MaxAmmo", "MaxAutonomy",
            "IsPontoonBridge", "BuiltByEngineers", "TileBuilding", "NoCapture",
            "IsEngineers", "IsAmphibious", "AvailabilityOption"
        };
        foreach (string field in nativeFields)
            Check(Object.Equals(Value(unit, field), Value(native, field)),
                  country + " pontoon " + field + " matches shipped Pontoon bridge");
        Check(Convert.ToInt32(Value(unit, "MaxPurchaseTime")) == limit, country + " pontoon purchase cap=" + limit);
        Check(Convert.ToInt32(Value(unit, "CustomCost")) == cost, country + " pontoon cost=" + cost);
        Check((bool)unitType.GetMethod("CanMoveOnRivers").Invoke(unit, null), country + " native CanMoveOnRivers(pontoon)");
        Check((bool)unitType.GetMethod("IsAvailable").Invoke(unit, new object[] { null }), country + " pontoon is available");

        // This pure native method checks cumulative purchases by exact Name.
        Type playerType = game.GetType("Player", true);
        object player = FormatterServices.GetUninitializedObject(playerType);
        var purchased = new Dictionary<string, int>();
        playerType.GetProperty("PurchasedUnits").SetValue(player, purchased, null);
        MethodInfo reached = playerType.GetMethod("HasReachedMaxPurchaseLimit");
        purchased[name] = limit - 1;
        Check(!(bool)reached.Invoke(player, new[] { unit }), country + " native cap permits purchase below limit");
        purchased[name] = limit;
        Check((bool)reached.Invoke(player, new[] { unit }), country + " native cap rejects purchase at limit");
    }

    private static int Main(string[] args)
    {
        if (args.Length != 2) { Console.Error.WriteLine("Usage: NativePontoonCheck.exe <game Managed directory> <Units.csv>"); return 2; }
        try
        {
            string managed = Path.GetFullPath(args[0]);
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
                string candidate = Path.Combine(managed, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(candidate) ? Assembly.LoadFrom(candidate) : null;
            };
            // Prefer host System.Core for HashSet/LINQ, avoiding Unity's facade.
            GC.KeepAlive(typeof(HashSet<int>));
            game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
            unitType = game.GetType("Unit", true);
            object table = game.GetType("CSVTables", true).GetField("Units").GetValue(null);
            object[] parseArgs = { File.ReadAllText(args[1]), Path.GetFullPath(args[1]), null };
            IEnumerable patches = (IEnumerable)table.GetType().GetMethod("Parse").Invoke(table, parseArgs);
            var warnings = ((IEnumerable<string>)parseArgs[2]).ToList();
            foreach (string warning in warnings) Console.WriteLine("CSV warning: " + warning);
            Check(warnings.Count == 0, "actual native CSV parser reports no warnings");
            var units = new List<object>();
            MethodInfo create = table.GetType().GetMethod("CreateItem");
            foreach (object patch in patches) units.Add(create.Invoke(table, new[] { patch }));
            Console.WriteLine("Actual native CSVTable<Unit>.Parse/CreateItem loaded " + units.Count + " definitions.");
            Check(units.Count == 47, "prepared roster has 47 definitions (45 original plus two pontoons)");

            string officialPath = Path.Combine(Directory.GetParent(managed).FullName, "StreamingAssets", "Official units.txt");
            OfficialEnvelope official;
            using (var stream = File.OpenRead(officialPath))
                official = (OfficialEnvelope)new BinaryFormatter { Binder = new OfficialBinder() }.Deserialize(stream);
            object engineer = Find(official.Units, "USA", "Engineers");
            object pontoon = Find(official.Units, "USA", "Pontoon bridge");
            foreach (string country in new[] { "GOG Union", "GOG Confederacy" })
            {
                var engineers = units.Where(u => Text(u, "Country") == country && Flag(u, "IsEngineers")).ToList();
                Check(engineers.Count == 1, country + " has exactly one engineer definition");
                foreach (object unit in engineers)
                {
                    foreach (string field in new[] { "IsEngineers", "IsAmphibious", "IsPontoonBridge", "BuiltByEngineers", "TileBuilding" })
                        Check(Object.Equals(Value(unit, field), Value(engineer, field)), country + " engineer " + field + " matches shipped Engineers");
                    Check((bool)unitType.GetMethod("CanMoveOnRivers").Invoke(unit, null), country + " native CanMoveOnRivers(engineer)");
                }
            }
            CheckPontoon(units, pontoon, "GOG Union", "GOG Federal Pontoon Train [us-pontoons]", 8, 100);
            CheckPontoon(units, pontoon, "GOG Confederacy", "GOG Confederate Pontoon Train [cs-pontoons]", 2, 150);
            object ordinary = Activator.CreateInstance(unitType);
            unitType.GetProperty("Type").SetValue(ordinary, "Infantry", null);
            Check(!(bool)unitType.GetMethod("CanMoveOnRivers").Invoke(ordinary, null), "native control: ordinary infantry cannot move on rivers unaided");
            Console.WriteLine("Native data/movement checks: " + (checks - failures) + "/" + checks + " passed.");
            Console.WriteLine("Scope: actual CSV loader, shipped profiles, river eligibility and cumulative purchase caps. Unity purchase UI, engineer deployment and occupied-hex transit require in-game verification.");
            return failures == 0 ? 0 : 1;
        }
        catch (Exception e)
        {
            while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            Console.Error.WriteLine("Native fixture error: " + e);
            return 2;
        }
    }
}
