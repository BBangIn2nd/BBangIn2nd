#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Key._01.Scripts;
using Key._01.Scripts.Player;
using UnityEditor;
using UnityEngine;

public static class BbangWeaponSetup {
    public const string WeaponPath = "Assets/GameContent/Exploration/HuntingKnife.asset";
    public const string PrefabPath = "Assets/GameContent/Exploration/HuntingKnifePickup.prefab";

    public static HuntingWeaponSO Configure(SpawnManager spawn) {
        if (spawn == null) throw new ArgumentNullException(nameof(spawn));
        Directory.CreateDirectory("Assets/GameContent/Exploration");
        var weapon = AssetDatabase.LoadAssetAtPath<HuntingWeaponSO>(WeaponPath);
        if (weapon == null) {
            weapon = ScriptableObject.CreateInstance<HuntingWeaponSO>();
            weapon.weaponId = 1;
            weapon.weaponName = "손질 칼";
            weapon.description = "탐험에서 얻는 사냥 도구. 식당에 한 자루를 보관할 수 있습니다.";
            weapon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D Restaurant Bundle/Sprite/Weapon/knife.png");
            var attack = UnityEngine.Object.FindFirstObjectByType<PlayerAttack>();
            if (attack != null) {
                var source = new SerializedObject(attack);
                weapon.attackDamage = source.FindProperty("attackDamage").intValue;
                weapon.attackCastTime = source.FindProperty("attackCastTime").floatValue;
                weapon.attackRange = source.FindProperty("attackRange").vector2Value;
            }
            AssetDatabase.CreateAsset(weapon, WeaponPath);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) {
            var root = new GameObject("손질 칼");
            try {
                int interactableLayer = LayerMask.NameToLayer("Interactable");
                if (interactableLayer >= 0) root.layer = interactableLayer;
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = weapon.sprite;
                var collider = root.AddComponent<CircleCollider2D>();
                collider.radius = 0.35f;
                collider.isTrigger = true;
                var pickup = root.AddComponent<HuntingWeaponPickup>();
                var data = new SerializedObject(pickup);
                data.FindProperty("weapon").objectReferenceValue = weapon;
                data.ApplyModifiedPropertiesWithoutUndo();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        UpdatePickupVisual();
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        BbangRegionSetup.Configure(spawn);
        var spawnData = new SerializedObject(spawn);
        var region = spawnData.FindProperty("regionData").objectReferenceValue as RegionSpawnSO;
        if (region != null && !(region.items ?? Array.Empty<RegionSpawnSO.Entry>()).Any(e => e != null && e.prefab == prefab)) {
            region.items = (region.items ?? Array.Empty<RegionSpawnSO.Entry>())
                .Concat(new[] { new RegionSpawnSO.Entry { prefab = prefab, count = 1 } }).ToArray();
            EditorUtility.SetDirty(region);
        }
        return weapon;
    }

    public static void UpdatePickupVisual() {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return;
        var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try {
            contents.GetComponent<HuntingWeaponPickup>().RefreshVisual();
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }
}
#endif
