using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using UnityEditor;
using UnityEngine;

namespace EscapeFromDungeon.EditorTools
{
    /// <summary>
    /// Creates four starter depth zones (100 -> 1), each with its own copy of the level config,
    /// and a zone set that lists them. Existing assets are left as they are, so your edits survive a rerun;
    /// Reset Starter Zones overwrites them with the values in code.
    /// </summary>
    public static class StarterZonesMenu
    {
        private const string GenerationFolder = "Assets/Data/Generation";
        private const string ZonesFolder = GenerationFolder + "/Zones";
        private const string BaseConfigPath = GenerationFolder + "/LevelGenerationConfig.asset";
        private const string ZoneSetPath = ZonesFolder + "/DepthZoneSet.asset";

        private sealed class ZoneSource
        {
            public string Name, DisplayName;
            public int From, To, ExtraRooms;
            public int MinRooms, MaxRooms, Chests, Enemies, Gates, Loops;
            public float ClosedShare, ShiftMin, ShiftMax;
            public Color Fog, Ambient, HeartColor;
            public float FogDensity, HeartIntensity, HeartRange, RootThickness;
        }

        // Deep = close to the heart: bright, small and calm. Toward the surface the tree's reach fades:
        // darker, thinner roots, bigger floors, more gates that shift faster, more enemies.
        private static readonly ZoneSource[] Sources =
        {
            new ZoneSource
            {
                Name = "Heartwood", DisplayName = "Heartwood", From = 100, To = 76, ExtraRooms = 4,
                MinRooms = 20, MaxRooms = 28, Chests = 5, Enemies = 1, Gates = 6, Loops = 5,
                ClosedShare = 0.5f, ShiftMin = 75f, ShiftMax = 100f,
                Fog = new Color(0.03f, 0.09f, 0.1f), FogDensity = 0.025f, Ambient = new Color(0.06f, 0.12f, 0.14f),
                HeartColor = new Color(0.3f, 0.9f, 1f), HeartIntensity = 6f, HeartRange = 20f, RootThickness = 1.3f
            },
            new ZoneSource
            {
                Name = "Rootways", DisplayName = "Rootways", From = 75, To = 51, ExtraRooms = 5,
                MinRooms = 28, MaxRooms = 38, Chests = 6, Enemies = 2, Gates = 8, Loops = 6,
                ClosedShare = 0.5f, ShiftMin = 60f, ShiftMax = 90f,
                Fog = new Color(0.03f, 0.07f, 0.06f), FogDensity = 0.035f, Ambient = new Color(0.05f, 0.09f, 0.08f),
                HeartColor = new Color(0.35f, 1f, 0.75f), HeartIntensity = 4.5f, HeartRange = 16f, RootThickness = 1f
            },
            new ZoneSource
            {
                Name = "OldMasonry", DisplayName = "Old Masonry", From = 50, To = 26, ExtraRooms = 6,
                MinRooms = 36, MaxRooms = 48, Chests = 7, Enemies = 2, Gates = 10, Loops = 7,
                ClosedShare = 0.55f, ShiftMin = 50f, ShiftMax = 75f,
                Fog = new Color(0.05f, 0.05f, 0.05f), FogDensity = 0.045f, Ambient = new Color(0.05f, 0.05f, 0.06f),
                HeartColor = new Color(0.6f, 0.85f, 0.7f), HeartIntensity = 3f, HeartRange = 13f, RootThickness = 0.75f
            },
            new ZoneSource
            {
                Name = "CollapsedGalleries", DisplayName = "Collapsed Galleries", From = 25, To = 1, ExtraRooms = 8,
                MinRooms = 46, MaxRooms = 60, Chests = 8, Enemies = 3, Gates = 12, Loops = 8,
                ClosedShare = 0.6f, ShiftMin = 40f, ShiftMax = 60f,
                Fog = new Color(0.04f, 0.03f, 0.03f), FogDensity = 0.06f, Ambient = new Color(0.03f, 0.03f, 0.035f),
                HeartColor = new Color(0.9f, 0.6f, 0.4f), HeartIntensity = 2f, HeartRange = 10f, RootThickness = 0.5f
            }
        };

        [MenuItem("Tools/Escape From Dungeon/Create Starter Zones")]
        public static void CreateStarterZones() => Run(resetExisting: false);

        /// <summary>
        /// Overwrites the starter zones and the size / content / shifting values of their configs with the
        /// versions in code. The configs keep their room lists. Use it after the starter zones change in code.
        /// </summary>
        [MenuItem("Tools/Escape From Dungeon/Reset Starter Zones")]
        public static void ResetStarterZones()
        {
            bool confirmed = EditorUtility.DisplayDialog("Reset starter zones",
                "Overwrite the starter zones in " + ZonesFolder + " and the size, content and shifting values of " +
                "their configs with the versions from code? Your edits to those values will be lost.",
                "Reset", "Cancel");

            if (confirmed) Run(resetExisting: true);
        }

        private static void Run(bool resetExisting)
        {
            var baseConfig = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(BaseConfigPath);
            if (baseConfig == null)
            {
                StarterTemplatesMenu.CreateStarterTemplates();
                baseConfig = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(BaseConfigPath);
            }

            if (!AssetDatabase.IsValidFolder(ZonesFolder)) AssetDatabase.CreateFolder(GenerationFolder, "Zones");

            var zones = new List<DepthZone>();
            int created = 0, reset = 0;

            foreach (ZoneSource source in Sources)
            {
                string configPath = $"{ZonesFolder}/{source.Name}Config.asset";
                var config = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(configPath);
                if (config == null)
                {
                    // A copy of the base config keeps its room list; only size, content and shifting differ
                    config = Object.Instantiate(baseConfig);
                    AssetDatabase.CreateAsset(config, configPath);
                    FillConfig(config, source);
                    created++;
                }
                else if (resetExisting)
                {
                    FillConfig(config, source);
                    reset++;
                }

                string zonePath = $"{ZonesFolder}/{source.Name}.asset";
                var zone = AssetDatabase.LoadAssetAtPath<DepthZone>(zonePath);
                if (zone == null)
                {
                    zone = ScriptableObject.CreateInstance<DepthZone>();
                    AssetDatabase.CreateAsset(zone, zonePath);
                    FillZone(zone, source, config);
                    created++;
                }
                else if (resetExisting)
                {
                    FillZone(zone, source, config);
                    reset++;
                }

                zones.Add(zone);
            }

            var set = AssetDatabase.LoadAssetAtPath<DepthZoneSet>(ZoneSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<DepthZoneSet>();
                AssetDatabase.CreateAsset(set, ZoneSetPath);
                FillSet(set, zones);
                created++;
            }
            else if (resetExisting)
            {
                FillSet(set, zones);
                reset++;
            }

            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(set);
            Debug.Log($"Starter zones: {created} asset(s) created, {reset} reset in {ZonesFolder}. " +
                      "Drag DepthZoneSet into the LevelBuilder's Zones field.");
        }

        private static void FillConfig(LevelGenerationConfig config, ZoneSource source)
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("_minRooms").intValue = source.MinRooms;
            serialized.FindProperty("_maxRooms").intValue = source.MaxRooms;
            serialized.FindProperty("_chestCount").intValue = source.Chests;
            serialized.FindProperty("_enemyCount").intValue = source.Enemies;
            serialized.FindProperty("_gateCount").intValue = source.Gates;
            serialized.FindProperty("_loopCount").intValue = source.Loops;
            serialized.FindProperty("_initiallyClosedShare").floatValue = source.ClosedShare;
            serialized.FindProperty("_shiftIntervalMin").floatValue = source.ShiftMin;
            serialized.FindProperty("_shiftIntervalMax").floatValue = source.ShiftMax;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static void FillZone(DepthZone zone, ZoneSource source, LevelGenerationConfig config)
        {
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("_displayName").stringValue = source.DisplayName;
            serialized.FindProperty("_fromFloor").intValue = source.From;
            serialized.FindProperty("_toFloor").intValue = source.To;
            serialized.FindProperty("_config").objectReferenceValue = config;
            serialized.FindProperty("_extraRoomsAtEnd").intValue = source.ExtraRooms;
            serialized.FindProperty("_overrideFog").boolValue = true;
            serialized.FindProperty("_fogColor").colorValue = source.Fog;
            serialized.FindProperty("_fogDensity").floatValue = source.FogDensity;
            serialized.FindProperty("_overrideAmbient").boolValue = true;
            serialized.FindProperty("_ambientColor").colorValue = source.Ambient;
            serialized.FindProperty("_heartLightColor").colorValue = source.HeartColor;
            serialized.FindProperty("_heartLightIntensity").floatValue = source.HeartIntensity;
            serialized.FindProperty("_heartLightRange").floatValue = source.HeartRange;
            serialized.FindProperty("_rootThickness").floatValue = source.RootThickness;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(zone);
        }

        private static void FillSet(DepthZoneSet set, List<DepthZone> zones)
        {
            var serialized = new SerializedObject(set);
            SerializedProperty list = serialized.FindProperty("_zones");
            list.arraySize = zones.Count;
            for (int i = 0; i < zones.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = zones[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
        }
    }
}
