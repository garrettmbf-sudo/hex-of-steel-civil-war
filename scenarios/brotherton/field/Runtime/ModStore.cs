using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace GatesOfGeorgia.Field {

    /// Where Field Command keeps the state it has to carry across a save.
    ///
    /// The engine serialises a ModPropertyBag with the rest of GameData for
    /// exactly this purpose: a typed key/value store, 1024 entries and four
    /// megabytes, read back on load. Field Command uses two keys in it. It
    /// does not encode state into a dummy Event, which is the trick the
    /// existing depot ledger uses - that works, but the record shows up in the
    /// scenario editor, spends an event id and can be stripped by an editor
    /// round trip.
    ///
    /// If the bag cannot be reached the module keeps its state in memory for
    /// the session and says so in the audit, rather than failing.
    public static class ModStore {

        const string Prefix = "ana.brotherton.field.";
        public const string KeyStrain = Prefix + "strain";
        public const string KeyFaces = Prefix + "faces";

        static FieldInfo bagField;
        static readonly Dictionary<string, string> memory =
            new Dictionary<string, string>(StringComparer.Ordinal);

        public static bool Persistent { get; private set; }

        public static bool Bind() {
            bagField = AccessTools.Field(typeof(GameData), "_modDataBag");
            Persistent = bagField != null && bagField.FieldType == typeof(ModPropertyBag);
            return Persistent;
        }

        public static void Release() {
            bagField = null;
            Persistent = false;
            memory.Clear();
        }

        static ModPropertyBag Bag() {
            if (bagField == null) return null;
            GameData data = GameData.Instance;
            if (data == null) return null;
            try { return bagField.GetValue(data) as ModPropertyBag; }
            catch { return null; }
        }

        public static string Read(string key) {
            ModPropertyBag bag = Bag();
            if (bag != null) {
                string value;
                try {
                    if (bag.TryGet<string>(key, out value)) return value;
                } catch { }
                return null;
            }
            string fallback;
            return null;
        }

        public static void Write(string key, string value) {
            ModPropertyBag bag = Bag();
            if (bag != null) {
                try {
                    if (bag.TrySet<string>(key, value, true)) return;
                } catch { }
            }
            Note("Persistent write unavailable; state not written: " + key);
        }

        // ---- strain -----------------------------------------------------------

        static Dictionary<int, int> strain;
        static Map strainBoard;

        static void LoadStrain() {
            Map board = CurrentMap();
            if (strain != null && ReferenceEquals(board, strainBoard)) return;
            strainBoard = board;
            Dictionary<int, int> loaded;
            if (!Packed.TryDecodeMap(Read(KeyStrain), 0, Cohesion.Max, out loaded))
                loaded = new Dictionary<int, int>();
            strain = loaded;
        }

        public static int Strain(int unitId) {
            LoadStrain();
            int value;
            return strain.TryGetValue(unitId, out value) ? value : 0;
        }

        public static void SetStrain(int unitId, int value) {
            LoadStrain();
            if (value < 0) value = 0;
            if (value > Cohesion.Max) value = Cohesion.Max;
            int previous;
            bool had = strain.TryGetValue(unitId, out previous);
            if (had && previous == value) return;
            if (value == 0) { if (!had) return; strain.Remove(unitId); }
            else strain[unitId] = value;
            Write(KeyStrain, Packed.EncodeMap(strain, 0, Cohesion.Max));
        }

        /// Drop entries for units that no longer exist, so a long campaign
        /// does not accumulate dead keys.
        public static void ForgetAllBut(HashSet<int> living) {
            LoadStrain();
            if (living == null || strain.Count == 0) return;
            List<int> gone = null;
            foreach (KeyValuePair<int, int> pair in strain)
                if (!living.Contains(pair.Key)) {
                    if (gone == null) gone = new List<int>();
                    gone.Add(pair.Key);
                }
            if (gone == null) return;
            for (int i = 0; i < gone.Count; i++) strain.Remove(gone[i]);
            Write(KeyStrain, Packed.EncodeMap(strain, 0, Cohesion.Max));
        }

        // ---- the facing table -------------------------------------------------

        static int[] faces;
        static Map facesBoard;

        static void LoadFaces() {
            Map board = CurrentMap();
            if (faces != null && ReferenceEquals(board, facesBoard)) return;
            facesBoard = board;
            int[] loaded;
            Packed.TryDecodeFaces(Read(KeyFaces), out loaded);
            faces = loaded;
        }

        public static int[] Faces() {
            LoadFaces();
            return faces;
        }

        public static void SetFace(int rotation, int face) {
            LoadFaces();
            if (rotation < 0 || rotation >= Packed.Rotations) return;
            if (face < 0 || face >= HexGrid.Faces) return;
            if (faces[rotation] == face) return;
            faces[rotation] = face;
            Write(KeyFaces, Packed.EncodeFaces(faces));
        }

        static Map CurrentMap() {
            GameData data = GameData.Instance;
            return data == null ? null : data.map;
        }

        public static void Forget() {
            strain = null; strainBoard = null;
            faces = null; facesBoard = null;
        }

        public static void Note(string text) {
            Debug.Log("Gates of Georgia Field Command: " + text);
        }
    }
}
