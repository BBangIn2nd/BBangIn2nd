#if UNITY_EDITOR
using System;
using System.Linq;
using Key._01.Scripts;
using Key._01.Scripts.Animal;
using Key._01.Scripts.Player;
using TMPro;
using UnityEditor;
using UnityEngine;

public static class BbangDayVisualSetup {
    public static void Configure() {
        ConfigureOutdoorPrefabs();
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png")
            .OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).FirstOrDefault();
        if (sprite == null) throw new InvalidOperationException("기존 낮 플레이어 그림을 찾을 수 없습니다.");

        foreach (Player player in UnityEngine.Object.FindObjectsByType<Player>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            Transform visual = player.transform.Find("Sprite");
            if (visual == null || visual.GetComponent<Collider2D>() != null) {
                visual = player.transform.Find("Day Player Visual");
                if (visual == null) {
                    var child = new GameObject("Day Player Visual");
                    child.transform.SetParent(player.transform, false);
                    visual = child.transform;
                }
            }

            var renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visual.gameObject.AddComponent<SpriteRenderer>();
            var oldRootRenderer = player.GetComponent<SpriteRenderer>();
            if (oldRootRenderer != null) {
                renderer.sharedMaterial = oldRootRenderer.sharedMaterial;
                renderer.sortingLayerID = oldRootRenderer.sortingLayerID;
                renderer.sortingOrder = oldRootRenderer.sortingOrder;
                oldRootRenderer.enabled = false;
                EditorUtility.SetDirty(oldRootRenderer);
            }

            renderer.sprite = sprite;
            renderer.enabled = true;
            renderer.drawMode = SpriteDrawMode.Simple;
            renderer.color = Color.white;
            float scale = 1.05f / Mathf.Max(0.001f, sprite.bounds.size.y);
            Vector3 parentScale = visual.parent.lossyScale;
            visual.localScale = new Vector3(scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
            visual.localRotation = Quaternion.identity;
            visual.localPosition = new Vector3(-sprite.bounds.center.x * visual.localScale.x,
                -sprite.bounds.min.y * visual.localScale.y, 0f);
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(visual);
        }

        foreach (GameTimeUI clock in UnityEngine.Object.FindObjectsByType<GameTimeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            var serialized = new SerializedObject(clock);
            var text = serialized.FindProperty("timeText").objectReferenceValue as TMP_Text;
            if (text == null) continue;
            text.enabled = false;
            EditorUtility.SetDirty(text);
        }
    }

    public static void ConfigureOutdoorPrefabs() {
        BbangWeaponSetup.UpdatePickupVisual();
        Sprite pigSprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Key/04.Sprites/Pig Imsi sprite.png")
            .OfType<Sprite>().FirstOrDefault();
        if (pigSprite == null) throw new InvalidOperationException("기존 낮 돼지 그림을 찾을 수 없습니다.");
        ConfigureAnimal("Assets/Key/01.Scripts/SO/Pig.asset", "Assets/Key/02.Prefabs/Pig.prefab", pigSprite, 1f);
        ConfigureAnimal("Assets/GameContent/Exploration/NightPursuer.asset",
            "Assets/GameContent/Exploration/NightPursuer.prefab", pigSprite, 1.5f);
    }

    // Explicit one-time migration for the five legacy icon pickups. Keep this out of Configure()
    // so later authored collision choices and new resource prefabs are never overwritten.
    public static void MigrateLegacyGatherableTriggers() {
        string[] paths = {
            "Assets/Key/02.Prefabs/Item.prefab",
            "Assets/Key/02.Prefabs/Item/Lemon.prefab",
            "Assets/GameContent/Exploration/PumkinGatherable.prefab",
            "Assets/GameContent/Exploration/TomatoGatherable.prefab",
            "Assets/GameContent/Exploration/WatermelonGatherable.prefab"
        };
        foreach (string path in paths) {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                throw new InvalidOperationException("기존 채집 프리팹을 찾을 수 없습니다: " + path);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try {
                bool changed = false;
                foreach (Collider2D collider in prefab.GetComponentsInChildren<Collider2D>(true)) {
                    if (collider.isTrigger) continue;
                    collider.isTrigger = true;
                    changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(prefab, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
    }

    private static void ConfigureAnimal(string dataPath, string prefabPath, Sprite pigSprite, float placeholderHeight) {
        var data = AssetDatabase.LoadAssetAtPath<AnimalDataSO>(dataPath);
        if (data == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
        // Replace only the old test ice-cream icon; a designer's chosen sprite stays intact.
        if (data.sprite == null || data.sprite.name == "food-icon_57"
            && AssetDatabase.GetAssetPath(data.sprite) == "Assets/2D Restaurant Bundle/Sprite/Food Icon/food-icon.png") {
            data.sprite = pigSprite;
            data.visualHeight = placeholderHeight;
            EditorUtility.SetDirty(data);
        }
        var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        try {
            prefab.GetComponent<Animal>().RefreshVisual();
            PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }
}
#endif
