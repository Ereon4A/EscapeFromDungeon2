using System.Collections.Generic;
using EscapeFromDungeon.Generation;
using UnityEditor;
using UnityEngine;

namespace EscapeFromDungeon.EditorTools
{
    /// <summary>
    /// Copies the built-in starter rooms into editable assets and makes a config that uses them.
    /// Existing assets are left as they are, so running it again never overwrites your edits.
    /// </summary>
    public static class StarterTemplatesMenu
    {
        private const string DataFolder = "Assets/Data";
        private const string GenerationFolder = DataFolder + "/Generation";
        private const string RoomsFolder = GenerationFolder + "/Rooms";
        private const string ConfigPath = GenerationFolder + "/LevelGenerationConfig.asset";

        [MenuItem("Tools/Escape From Dungeon/Create Starter Templates")]
        public static void CreateStarterTemplates()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder(DataFolder, "Generation");
            EnsureFolder(GenerationFolder, "Rooms");

            var rooms = new List<RoomTemplateAsset>();
            int created = 0;

            foreach (RoomTemplateSource source in StarterRoomTemplates.Sources)
            {
                string path = $"{RoomsFolder}/{source.Name}.asset";
                var room = AssetDatabase.LoadAssetAtPath<RoomTemplateAsset>(path);
                if (room == null)
                {
                    room = ScriptableObject.CreateInstance<RoomTemplateAsset>();
                    AssetDatabase.CreateAsset(room, path);

                    var serialized = new SerializedObject(room);
                    serialized.FindProperty("_kind").enumValueIndex = (int)source.Kind;
                    serialized.FindProperty("_weight").floatValue = source.Weight;
                    serialized.FindProperty("_maxPerFloor").intValue = source.MaxPerFloor;
                    serialized.FindProperty("_layout").stringValue = source.Layout.Trim('\r', '\n');
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    created++;
                }

                rooms.Add(room);
            }

            var config = AssetDatabase.LoadAssetAtPath<LevelGenerationConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LevelGenerationConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);

                var serialized = new SerializedObject(config);
                SerializedProperty templates = serialized.FindProperty("_templates");
                templates.arraySize = rooms.Count;
                for (int i = 0; i < rooms.Count; i++)
                {
                    templates.GetArrayElementAtIndex(i).objectReferenceValue = rooms[i];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                created++;
            }

            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(config);
            Debug.Log($"Starter templates: {created} asset(s) created in {GenerationFolder}, existing ones kept.");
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
