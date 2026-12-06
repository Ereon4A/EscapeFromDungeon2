using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using UnityEditor;
using UnityEngine;

namespace EscapeFromDungeon.EditorTools
{
    /// <summary>
    /// Copies the built-in starter rooms into editable assets and makes a config that uses them.
    /// Existing assets are left as they are, so running it again never overwrites your edits;
    /// it only adds starter rooms that are new since the last run.
    /// </summary>
    public static class StarterTemplatesMenu
    {
        private const string DataFolder = "Assets/Data";
        private const string GenerationFolder = DataFolder + "/Generation";
        private const string RoomsFolder = GenerationFolder + "/Rooms";
        private const string ConfigPath = GenerationFolder + "/LevelGenerationConfig.asset";

        [MenuItem("Tools/Escape From Dungeon/Create Starter Templates")]
        public static void CreateStarterTemplates() => Run(resetExisting: false);

        /// <summary>
        /// Overwrites the starter room assets with the versions in code. Rooms you added yourself
        /// (other names) are not touched. Use it after the starter rooms change in code.
        /// </summary>
        [MenuItem("Tools/Escape From Dungeon/Reset Starter Templates")]
        public static void ResetStarterTemplates()
        {
            bool confirmed = EditorUtility.DisplayDialog("Reset starter templates",
                "Overwrite every starter room asset in " + RoomsFolder + " with the version from code? " +
                "Your edits to those rooms will be lost. Rooms with other names are kept.",
                "Reset", "Cancel");

            if (confirmed) Run(resetExisting: true);
        }

        private static void Run(bool resetExisting)
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder(DataFolder, "Generation");
            EnsureFolder(GenerationFolder, "Rooms");

            var rooms = new List<RoomTemplateAsset>();
            int created = 0, reset = 0;

            foreach (RoomTemplateSource source in StarterRoomTemplates.Sources)
            {
                string path = $"{RoomsFolder}/{source.Name}.asset";
                var room = AssetDatabase.LoadAssetAtPath<RoomTemplateAsset>(path);
                if (room == null)
                {
                    room = ScriptableObject.CreateInstance<RoomTemplateAsset>();
                    AssetDatabase.CreateAsset(room, path);
                    Fill(room, source);
                    created++;
                }
                else if (resetExisting)
                {
                    Fill(room, source);
                    reset++;
                }

                rooms.Add(room);
            }

            var config = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LevelGenerationConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                created++;
            }

            int added = AddMissingRooms(config, rooms);

            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(config);
            Debug.Log($"Starter templates: {created} asset(s) created, {reset} reset, " +
                      $"{added} room(s) added to the config ({GenerationFolder}).");
        }

        private static void Fill(RoomTemplateAsset room, RoomTemplateSource source)
        {
            var serialized = new SerializedObject(room);
            serialized.FindProperty("_kind").enumValueIndex = (int)source.Kind;
            serialized.FindProperty("_weight").floatValue = source.Weight;
            serialized.FindProperty("_maxPerFloor").intValue = source.MaxPerFloor;
            serialized.FindProperty("_layout").stringValue = source.Layout.Trim('\r', '\n');
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(room);
        }

        /// <summary>Appends starter rooms the config does not list yet; never removes or reorders.</summary>
        private static int AddMissingRooms(LevelGenerationConfig config, List<RoomTemplateAsset> rooms)
        {
            var serialized = new SerializedObject(config);
            SerializedProperty templates = serialized.FindProperty("_templates");

            var listed = new HashSet<Object>();
            for (int i = 0; i < templates.arraySize; i++)
            {
                listed.Add(templates.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            int added = 0;
            foreach (RoomTemplateAsset room in rooms)
            {
                if (listed.Contains(room)) continue;

                templates.arraySize++;
                templates.GetArrayElementAtIndex(templates.arraySize - 1).objectReferenceValue = room;
                added++;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return added;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
