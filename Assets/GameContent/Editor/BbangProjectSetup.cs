#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using GameContent.Customers;
using Key._01.Scripts;
using Key._01.Scripts.Animal;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using NightTeam._03_RealScripts.InteractObject.FoodBox;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BbangProjectSetup {
    public const string DayScene = "Assets/Key/00.Scenes/KeyTestScene.unity";
    public const string NightScene = "Assets/NightTeam/00_Scene/NightScene.unity";
    [MenuItem("이상한 손님들/통합 게임 설정")]
    public static void Setup() {
        Directory.CreateDirectory("Assets/Resources/Bbang");
        Directory.CreateDirectory("Assets/GameContent/Exploration");
        var settings = AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset");
        bool firstSetup = settings == null;
        if (firstSetup) { settings = ScriptableObject.CreateInstance<GameFlowSettingsSO>(); AssetDatabase.CreateAsset(settings, "Assets/Resources/Bbang/GameFlowSettings.asset"); }
        if (firstSetup) { settings.debtAmount = 50000; settings.customersPerNight = 12; }
        settings.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/NightTeam/08_Assets/GalmuriMono11 SDF - 복사본.asset");
        var latinFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (settings.font != null && latinFont != null) {
            if (settings.font.fallbackFontAssetTable == null) settings.font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            if (!settings.font.fallbackFontAssetTable.Contains(latinFont)) settings.font.fallbackFontAssetTable.Add(latinFont);
            EditorUtility.SetDirty(settings.font);
        }
        settings.customers = AssetDatabase.LoadAssetAtPath<CustomerCatalogSO>("Assets/GameContent/Customers/Resources/GameContent/CustomerCatalog.asset");
        var itemNames = new[] { "Apple", "Meat", "Pumkin", "Tomato", "Watermelon" };
        var koreanNames = new[] { "사과", "돼지고기", "호박", "토마토", "수박" };
        var items = itemNames.Select(n => AssetDatabase.LoadAssetAtPath<ItemSO>($"Assets/NightTeam/02_SO/Item/{n}.asset")).ToList();
        var appleOld = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Key/01.Scripts/SO/Items/Apple Data.asset");
        var porkOld = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Key/01.Scripts/SO/Pork.asset");
        var lemon = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/Key/01.Scripts/SO/Items/Lemon data.asset");
        for (int i = 0; i < items.Count; i++) {
            var item = items[i]; if (item == null) throw new Exception("Missing existing ingredient " + itemNames[i]);
            if (firstSetup) { item.itemID = 100 + i; item.itemName = koreanNames[i]; item.itemDesc = "식당 요리에 사용하는 " + koreanNames[i] + "."; item.purchasePrice = i == 1 ? 90 : 50; }
            if (item.sprite == null) {
                var spriteRenderer = item.prefab != null ? item.prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
                if (spriteRenderer != null) item.sprite = spriteRenderer.sprite;
            }
            if (item.minigameData == null) item.minigameData = appleOld.minigameData;
            EditorUtility.SetDirty(item);
        }
        items[0].sprite = appleOld.sprite; items[1].sprite = porkOld.sprite;
        if (items[2].sprite == null) items[2].sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/2D Restaurant Bundle/Sprite/Food Icon/food-icon.png").OfType<Sprite>().First(s => s.name == "food-icon_28");
        if (items[3].sprite == null) items[3].sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/2D Restaurant Bundle/Sprite/Food Icon/TotmatoSprite.png").OfType<Sprite>().FirstOrDefault();
        if (items[4].sprite == null) items[4].sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/2D Restaurant Bundle/Sprite/Food Icon/Watewrmelone.png").OfType<Sprite>().FirstOrDefault();
        if (lemon != null) { if (firstSetup) { lemon.itemID = 105; lemon.itemName = "레몬"; lemon.purchasePrice = 50; } items.Add(lemon); EditorUtility.SetDirty(lemon); }
        settings.items = items.ToArray();
        settings.menus = AssetDatabase.FindAssets("t:MenuSO", new[] { "Assets/NightTeam/02_SO/Menu" }).Select(g => AssetDatabase.LoadAssetAtPath<MenuSO>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(m => m.name).ToArray();
        var titles = new System.Collections.Generic.Dictionary<string,string> { {"AppleOne","사과 한 접시"}, {"AppleJuice","사과주스"}, {"DeliciousMeat","고기구이"}, {"PumkinOne","호박 한 접시"}, {"PumkinJuice","호박주스"}, {"WatermeloneTomato","수박 토마토 요리"} };
        foreach (var menu in settings.menus) {
            if (firstSetup) { if (titles.TryGetValue(menu.name,out string title)) menu.menuName = title; menu.price = menu.itemSOList.Length > 1 ? 500 : 300; menu.cookingSeconds = 2f; }
            if (menu.sprite == null && menu.itemSOList.Length > 0) menu.sprite = menu.itemSOList[0].sprite;
            EditorUtility.SetDirty(menu);
        }
        foreach (var entry in settings.customers.customers) {
            if (entry?.customer == null) continue;
            if (firstSetup) { entry.customer.patienceSeconds = 0; entry.customer.enableMoodChanges = false; }
            if (entry.customer.sprite == null) entry.customer.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png").OfType<Sprite>().FirstOrDefault();
            EditorUtility.SetDirty(entry.customer);
        }
        var wasd = AssetDatabase.LoadAssetAtPath<MiniGameDataSO>("Assets/GameContent/Exploration/WasdGathering.asset");
        if (wasd == null) { wasd = ScriptableObject.CreateInstance<MiniGameDataSO>(); wasd.gameName = "재료 손질"; wasd.description = "나오는 방향을 다섯 번 입력하세요."; wasd.minigameType = MinigameType.Wasd; AssetDatabase.CreateAsset(wasd,"Assets/GameContent/Exploration/WasdGathering.asset"); }
        items[2].minigameData = wasd;
        // The outdoor item points to the same ingredient asset used by recipes; the ingredient keeps its 3D carrying prefab.
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Key/02.Prefabs" })) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            foreach (var item in prefab.GetComponentsInChildren<AbstractInteractable>(true)) {
                var so = new SerializedObject(item); var data = so.FindProperty("itemData");
                if (data.objectReferenceValue == appleOld) { data.objectReferenceValue = items[0]; changed = true; }
                if (data.objectReferenceValue == porkOld) { data.objectReferenceValue = items[1]; changed = true; }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (changed) PrefabUtility.SaveAsPrefabAsset(prefab, path);
            PrefabUtility.UnloadPrefabContents(prefab);
        }
        var pig = AssetDatabase.LoadAssetAtPath<AnimalDataSO>("Assets/Key/01.Scripts/SO/Pig.asset");
        pig.dropItem = items[1]; EditorUtility.SetDirty(pig);
        var pursuer = AssetDatabase.LoadAssetAtPath<AnimalDataSO>("Assets/GameContent/Exploration/NightPursuer.asset");
        if (pursuer == null) { pursuer = UnityEngine.Object.Instantiate(pig); pursuer.name = "NightPursuer"; pursuer.relentlessChase = true; pursuer.maxHealth = 300; pursuer.chaseSpeed = 4.5f; AssetDatabase.CreateAsset(pursuer, "Assets/GameContent/Exploration/NightPursuer.asset"); }
        string pursuerPath = "Assets/GameContent/Exploration/NightPursuer.prefab";
        var pursuerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pursuerPath);
        if (pursuerPrefab == null) {
            var body = PrefabUtility.LoadPrefabContents("Assets/Key/02.Prefabs/Pig.prefab");
            body.name = "밤의 추격자 (곰 아트 교체 예정)";
            SetReference(body.GetComponent<Animal>(), "data", pursuer);
            body.transform.localScale *= 1.5f;
            pursuerPrefab = PrefabUtility.SaveAsPrefabAsset(body,pursuerPath); PrefabUtility.UnloadPrefabContents(body);
        }
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(DayScene);
        settings = AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset");
        foreach (var listGuid in AssetDatabase.FindAssets("t:ItemListSO",new[]{"Assets/Key"})) {
            var list = AssetDatabase.LoadAssetAtPath<ItemListSO>(AssetDatabase.GUIDToAssetPath(listGuid)); list.list = items.ToList(); EditorUtility.SetDirty(list);
        }
        var spawn = UnityEngine.Object.FindFirstObjectByType<SpawnManager>();
        SetReference(spawn,"nightPursuerPrefab",pursuerPrefab);
        var spawnPoint = GameObject.Find("Night Pursuer Spawn");
        if (spawnPoint == null) { spawnPoint = new GameObject("Night Pursuer Spawn"); spawnPoint.transform.position = new Vector3(8,8,0); }
        SetReference(spawn,"nightPursuerSpawnPoint",spawnPoint.transform);
        // Add existing cooking ingredients to the existing outdoor spawn region.
        var spawnData = new SerializedObject(spawn); var entries = spawnData.FindProperty("itemSpawns");
        var region = entries.arraySize > 0 ? entries.GetArrayElementAtIndex(0).FindPropertyRelative("spawnRange").objectReferenceValue : null;
        for (int i = 2; i < 5; i++) {
            string path = $"Assets/GameContent/Exploration/{itemNames[i]}Gatherable.prefab";
            var resource = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (resource == null) {
                var basis = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(appleOld.prefab));
                basis.name = koreanNames[i]; SetReference(basis.GetComponentInChildren<AbstractInteractable>(true),"itemData",items[i]);
                foreach(var sprite in basis.GetComponentsInChildren<SpriteRenderer>()) sprite.sprite = items[i].sprite != null ? items[i].sprite : appleOld.sprite;
                resource = PrefabUtility.SaveAsPrefabAsset(basis,path); PrefabUtility.UnloadPrefabContents(basis);
            }
            var gatheringVisual = PrefabUtility.LoadPrefabContents(path);
            if (items[i].sprite != null) {
                gatheringVisual.transform.localScale = appleOld.prefab.transform.localScale *
                    (appleOld.sprite.bounds.size.y / Mathf.Max(.01f,items[i].sprite.bounds.size.y));
                foreach(var sr in gatheringVisual.GetComponentsInChildren<SpriteRenderer>()) sr.sprite = items[i].sprite;
            }
            PrefabUtility.SaveAsPrefabAsset(gatheringVisual,path); PrefabUtility.UnloadPrefabContents(gatheringVisual);
            bool exists = false;
            for(int e=0;e<entries.arraySize;e++) if(entries.GetArrayElementAtIndex(e).FindPropertyRelative("prefab").objectReferenceValue == resource) exists=true;
            if (!exists) { int e = entries.arraySize++; var entry = entries.GetArrayElementAtIndex(e); entry.FindPropertyRelative("prefab").objectReferenceValue=resource; entry.FindPropertyRelative("count").intValue=8; entry.FindPropertyRelative("spawnRange").objectReferenceValue=region; }
        }
        spawnData.ApplyModifiedPropertiesWithoutUndo();
        BbangRegionSetup.Configure(spawn);
        var huntingWeapon = BbangWeaponSetup.Configure(spawn);
        if (settings.huntingWeapons == null || settings.huntingWeapons.Length == 0) settings.huntingWeapons = new[]{huntingWeapon};
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        BbangDayVisualSetup.Configure();
        BbangExplorationSetup.Configure();
        SetAllFonts(settings.font); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        EditorSceneManager.OpenScene(NightScene);
        settings = AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset");
        BbangNightVisualSetup.Configure();
        foreach (var foodBox in UnityEngine.Object.FindObjectsByType<N_FoodBox>(FindObjectsInactive.Include,FindObjectsSortMode.None)) {
            var so = new SerializedObject(foodBox); var list = so.FindProperty("itemList"); list.arraySize = 5;
            for(int i=0;i<5;i++) list.GetArrayElementAtIndex(i).objectReferenceValue=items[i]; so.ApplyModifiedPropertiesWithoutUndo();
        }
        var make = UnityEngine.Object.FindFirstObjectByType<MakeFood>(); if (make != null) { make.allMenus = settings.menus; EditorUtility.SetDirty(make); }
        SetAllFonts(settings.font); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        EditorBuildSettings.scenes = new[]{ new EditorBuildSettingsScene(DayScene,true), new EditorBuildSettingsScene(NightScene,true) };
        if (TMP_Settings.instance != null) SetReference(TMP_Settings.instance,"m_defaultFontAsset",settings.font);
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(DayScene);
        Debug.Log("BBANG_SETUP_COMPLETE");
    }
    private static void SetAllFonts(TMP_FontAsset font) {
        if (font == null) return;
        foreach(var text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None)) { text.font=font; EditorUtility.SetDirty(text); }
    }
    private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value) {
        if(target == null) throw new Exception("Missing component for " + field);
        var so = new SerializedObject(target); var p = so.FindProperty(field);
        if(p == null) throw new Exception(target.name + " missing field " + field);
        p.objectReferenceValue=value; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
    }
}
#endif
