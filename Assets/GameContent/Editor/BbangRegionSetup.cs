#if UNITY_EDITOR
using System;
using System.IO;
using Key._01.Scripts;
using UnityEditor;
using UnityEngine;

public static class BbangRegionSetup {
    public const string AssetPath = "Assets/GameContent/Exploration/RestaurantRegion.asset";

    public static void Configure(SpawnManager spawn) {
        if (spawn == null) throw new ArgumentNullException(nameof(spawn));
        var serialized = new SerializedObject(spawn);
        var assignedRegion = serialized.FindProperty("regionData");
        if (assignedRegion.objectReferenceValue != null) return;

        RegionSpawnSO region = AssetDatabase.LoadAssetAtPath<RegionSpawnSO>(AssetPath);
        if (region == null) {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            region = ScriptableObject.CreateInstance<RegionSpawnSO>();
            region.regionName = "식당 주변";
            region.items = ReadEntries(serialized.FindProperty("itemSpawns"));
            region.animals = ReadEntries(serialized.FindProperty("animalSpawns"));
            region.plants = ReadEntries(serialized.FindProperty("plantSpawns"));
            region.safePlants = ReadEntries(serialized.FindProperty("safePlantSpawns"));
            AssetDatabase.CreateAsset(region, AssetPath);
        }

        assignedRegion.objectReferenceValue = region;
        var defaultRange = serialized.FindProperty("defaultItemSpawnRange");
        var items = serialized.FindProperty("itemSpawns");
        if (defaultRange.objectReferenceValue == null) {
            for (int i = 0; i < items.arraySize; i++) {
                var range = items.GetArrayElementAtIndex(i).FindPropertyRelative("spawnRange").objectReferenceValue;
                if (range == null) continue;
                defaultRange.objectReferenceValue = range;
                break;
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawn);
    }

    private static RegionSpawnSO.Entry[] ReadEntries(SerializedProperty source) {
        var entries = new RegionSpawnSO.Entry[source.arraySize];
        for (int i = 0; i < source.arraySize; i++) {
            var element = source.GetArrayElementAtIndex(i);
            entries[i] = new RegionSpawnSO.Entry {
                prefab = element.FindPropertyRelative("prefab").objectReferenceValue as GameObject,
                count = Mathf.Max(0, element.FindPropertyRelative("count").intValue)
            };
        }
        return entries;
    }
}
#endif
