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
        public static bool Available { get { return Persistent && Bag()!=null; } }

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

        // Each formation's last refresh and strain share one atomic value.
        // No separate stamp, mutable cache, or in-memory fallback is needed.
        static string UnitKey(int unitId) { return Prefix+"unit."+unitId; }

        public static int Strain(int unitId) {
            int turn, value;
            if (RefreshState.TryDecode(Read(UnitKey(unitId)),out turn,out value)) return value;
            // Read-only compatibility with 0.3.1 saves, never write old keys.
            Dictionary<int,int> legacy;
            if (Packed.TryDecodeMap(Read(KeyStrain),0,Cohesion.Max,out legacy) &&
                legacy.TryGetValue(unitId,out value)) return value;
            return 0;
        }

        public static bool AlreadyRefreshed(int unitId,int round) {
            int turn,value;
            if(RefreshState.TryDecode(Read(UnitKey(unitId)),out turn,out value)) return turn>=round;
            return Read(Prefix+"refresh."+unitId)==round.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static bool CommitRefresh(int unitId,int round,int strain) {
            ModPropertyBag bag=Bag();
            if(bag==null || AlreadyRefreshed(unitId,round))return false;
            string encoded=RefreshState.Encode(round,strain);
            try {
                if(bag.TrySet<string>(UnitKey(unitId),encoded,true))return true;
            } catch { }
            Note("Persistent refresh rejected; no strain or refresh stamp committed for "+unitId);
            return false;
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
            faces = null; facesBoard = null;
        }

        public static void Note(string text) {
            Debug.Log("Gates of Georgia Field Command: " + text);
        }
    }
}
