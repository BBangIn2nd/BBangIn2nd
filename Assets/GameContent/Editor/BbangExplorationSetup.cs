#if UNITY_EDITOR
using System;
using System.Linq;
using Key._01.Scripts;
using Key._01.Scripts.Item;
using Key._01.Scripts.MonsterTaxi;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>기존 첫 지역을 한 번 배치합니다. 이후 씬에서 수정한 배치는 보존합니다.</summary>
public static class BbangExplorationSetup {
    public const string RootName = "식당 주변 탐험 배치";
    private const string ForestPath = "Assets/NightTeam/08_Assets/Forest Isometric Pack Free/";

    public static void Configure() {
        foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (camera.name == "Minimap Camera" && camera.CompareTag("MainCamera")) {
                camera.tag = "Untagged";
                EditorUtility.SetDirty(camera.gameObject);
            }
        }
        if (UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Any(t => t.name == RootName)) return;
        var spawn = UnityEngine.Object.FindFirstObjectByType<SpawnManager>();
        if (spawn == null) throw new InvalidOperationException("탐험 씬에 SpawnManager가 없습니다.");

        // 필요한 자료를 먼저 확인하여 불완전한 배치를 완료로 취급하지 않게 합니다.
        Sprite pathSprite = LoadSprite("Tileset/Slice 12.png");
        Sprite[] trees = { LoadSprite("Trees/Tree_1.png"), LoadSprite("Trees/Tree_2.png"), LoadSprite("Trees/Tree_3.png") };
        Sprite[] rocks = { LoadSprite("Rocks/Slice 1.png"), LoadSprite("Rocks/Slice 3.png") };
        var knife = AssetDatabase.LoadAssetAtPath<GameObject>(BbangWeaponSetup.PrefabPath);
        if (knife == null) throw new InvalidOperationException("BbangWeaponSetup.Configure를 먼저 실행해 주세요.");
        var settings = AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset");
        TMP_FontAsset font = settings != null && settings.font != null ? settings.font : TMP_Settings.defaultFontAsset;
        if (font == null) throw new InvalidOperationException("탐험 표지판의 한글 폰트를 찾을 수 없습니다.");

        var root = new GameObject(RootName).transform;
        var zones = Child(root, "채집과 사냥 구역 · 위치와 크기 조절");
        var orchard = Zone(zones, "사과 과수원", new Vector2(-6f, -.5f), new Vector2(5.2f, 2.5f));
        var lemon = Zone(zones, "레몬 과수원", new Vector2(-7f, 2.3f), new Vector2(4.4f, 2f));
        var pumpkin = Zone(zones, "호박밭", new Vector2(-4.8f, -3.8f), new Vector2(4.2f, 2.1f));
        var watermelon = Zone(zones, "수박밭", new Vector2(-.2f, -5f), new Vector2(4.2f, 1.9f));
        var tomato = Zone(zones, "토마토밭", new Vector2(4.4f, -4.1f), new Vector2(4.2f, 2f));
        var hunt = Zone(zones, "돼지 사냥터", new Vector2(7f, -1.8f), new Vector2(4.2f, 2.4f));
        var forest = Zone(zones, "위험 식물 숲", new Vector2(8f, 2f), new Vector2(4.2f, 2.2f));
        var spawnData = new SerializedObject(spawn);
        var entries = spawnData.FindProperty("itemSpawns");
        GameObject apple = null;
        for (int i = 0; i < entries.arraySize; i++) {
            var entry = entries.GetArrayElementAtIndex(i);
            var prefab = entry.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
            if (prefab == null) continue;
            var interactable = prefab.GetComponent<AbstractInteractable>();
            string name = (prefab.name + " " + (interactable != null && interactable.ItemData != null
                ? interactable.ItemData.DisplayName : "")).ToLowerInvariant();
            Collider2D zone = orchard;
            if (name.Contains("apple") || name.Contains("사과")) apple = prefab;
            else if (name.Contains("lemon") || name.Contains("레몬")) zone = lemon;
            else if (name.Contains("pumpkin") || name.Contains("pumkin") || name.Contains("호박")) zone = pumpkin;
            else if (name.Contains("tomato") || name.Contains("토마토")) zone = tomato;
            else if (name.Contains("watermelon") || name.Contains("수박")) zone = watermelon;
            entry.FindPropertyRelative("spawnRange").objectReferenceValue = zone;
        }
        spawnData.FindProperty("defaultItemSpawnRange").objectReferenceValue = orchard;
        spawnData.FindProperty("animalSpawnRange").objectReferenceValue = hunt;
        spawnData.FindProperty("plantSpawnRange").objectReferenceValue = forest;
        var firstPickups = Child(root, "식당 앞 첫 채집 · 지역 SO 수량에 포함");
        var fixedSpawns = spawnData.FindProperty("fixedItemSpawns");
        fixedSpawns.arraySize = apple != null ? 2 : 1;
        int index = 0;
        if (apple != null) SetFixed(fixedSpawns.GetArrayElementAtIndex(index++), apple,
            At(firstPickups, "첫 사과", new Vector2(-1.6f, -1.1f)));
        SetFixed(fixedSpawns.GetArrayElementAtIndex(index), knife,
            At(firstPickups, "첫 사냥 도구", new Vector2(1.5f, -1.2f)));
        spawnData.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawn);
        var pool = UnityEngine.Object.FindFirstObjectByType<PoolManager>();
        var house = UnityEngine.Object.FindFirstObjectByType<House>();
        if (pool != null && house != null) {
            var poolData = new SerializedObject(pool);
            var blockers = poolData.FindProperty("spawnBlockers");
            var houseColliders = house.GetComponentsInChildren<Collider2D>(true).Where(c => !c.isTrigger).ToArray();
            blockers.arraySize = houseColliders.Length;
            for (int i = 0; i < houseColliders.Length; i++)
                blockers.GetArrayElementAtIndex(i).objectReferenceValue = houseColliders[i];
            poolData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pool);
        }

        // 타일의 그림과 위치는 그대로 두고 길을 바닥 위, 오브젝트 아래에 그립니다.
        foreach (var tile in UnityEngine.Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (tile.name != "GroundTIlemap" && tile.name != "Isometric Map") continue;
            tile.sortingOrder = -100;
            EditorUtility.SetDirty(tile);
        }
        var paths = Child(root, "식당에서 이어지는 흙길");
        Path(paths, pathSprite, new[] { new Vector2(0f, -.65f), new Vector2(-2.4f, -1.65f),
            new Vector2(-5.7f, -1.65f), new Vector2(-7f, 1.3f) });
        Path(paths, pathSprite, new[] { new Vector2(-5.7f, -1.65f), new Vector2(-3f, -2.7f),
            new Vector2(0f, -3.15f), new Vector2(3.8f, -2.85f), new Vector2(6f, -1.1f) });
        Path(paths, pathSprite, new[] { new Vector2(0f, -.65f), new Vector2(3.5f, -.75f),
            new Vector2(6f, -1.1f), new Vector2(9.7f, .2f), new Vector2(8f, 3f) });

        var scenery = Child(root, "나무와 바위 · 통행을 막지 않는 배경");
        Vector2[] treePoints = {
            new Vector2(-10.1f, 3.1f), new Vector2(-8.9f, 4.2f), new Vector2(-6.7f, 4.6f),
            new Vector2(-4.8f, 3.5f), new Vector2(-10.3f, -.3f), new Vector2(-9.4f, -2.2f),
            new Vector2(-6.7f, -3.1f), new Vector2(-5.1f, -5.6f), new Vector2(-2.8f, -6.5f),
            new Vector2(.3f, -7f), new Vector2(3.4f, -6.2f), new Vector2(6.1f, -4.8f),
            new Vector2(10.3f, -2.8f), new Vector2(11.8f, -.1f), new Vector2(11.1f, 1.4f),
            new Vector2(9.7f, 3.7f), new Vector2(7.2f, 4.8f), new Vector2(5.3f, 4f), new Vector2(5f, 1.5f)
        };
        for (int i = 0; i < treePoints.Length; i++)
            Scenery(scenery, "나무", trees[i % trees.Length], treePoints[i], 1.7f + (i % 3) * .25f);
        Vector2[] rockPoints = { new Vector2(-11.1f, 1.2f), new Vector2(-7.6f, -4f),
            new Vector2(-1.6f, -6.2f), new Vector2(5.1f, -3.9f), new Vector2(9.9f, -1.4f),
            new Vector2(6.1f, 2.8f), new Vector2(3.8f, 2f) };
        for (int i = 0; i < rockPoints.Length; i++)
            Scenery(scenery, "바위", rocks[i % rocks.Length], rockPoints[i], .4f + (i % 2) * .18f);
        Boundary(root, trees);

        var pursuerPoint = GameObject.Find("Night Pursuer Spawn");
        if (pursuerPoint != null) {
            // 이전 (8, 8)은 실제 첫 지역 밖입니다. 추격자가 경계에 막히지 않게 안쪽에서 출현합니다.
            pursuerPoint.transform.position = new Vector3(11.5f, 1.4f, 0f);
            EditorUtility.SetDirty(pursuerPoint.transform);
        }

        var taxi = UnityEngine.Object.FindFirstObjectByType<MonsterTaxi>();
        if (taxi != null) {
            taxi.transform.position = new Vector3(10f, .5f, 0f);
            EditorUtility.SetDirty(taxi.transform);
        }
        var signs = Child(root, "장소 표지판");
        Sign(signs, font, "서쪽 과수원  ·  남쪽 채소밭  ·  동쪽 사냥터", new Vector2(0f, -2.2f), 7.7f);
        Sign(signs, font, "과수원 · 사과와 레몬", new Vector2(-6f, .95f), 3.8f);
        Sign(signs, font, "채소밭 · 호박 · 수박 · 토마토", new Vector2(-.3f, -6.2f), 5.2f);
        Sign(signs, font, "사냥터 · 돼지고기", new Vector2(7f, -.1f), 3.6f);
        Sign(signs, font, "식물 숲 · 밤에는 위험", new Vector2(8f, 3.4f), 4f);
        Sign(signs, font, "몬스터 택시 · E 귀가", new Vector2(10f, -.8f), 3.8f);
        Sign(signs, font, "춘팔의 식당 · E 귀가", new Vector2(0f, 3.8f), 4f);
        RefreshGeneratedLayout();
    }

    /// <summary>첫 배치의 렌더 순서/밀집 생성 오류만 한 번 갱신하며 디자이너가 옮긴 배치는 보존합니다.</summary>
    public static void RefreshGeneratedLayout() {
        var root = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name == RootName);
        if (root == null) throw new InvalidOperationException("Configure로 첫 지역 배치를 먼저 만들어 주세요.");
        const string revisionName = "바닥과 밭 생성 보정 완료 v2";
        if (root.Find(revisionName) != null) {
            RefreshGeneratedSigns(root);
            return;
        }

        // ExTile은 전체 화면을 덮는 불투명 단색 배경입니다. 원래 -1이면 새 바닥/길을 모두 가립니다.
        foreach (var renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (renderer.name == "ExTile" && renderer.sortingOrder == -1) {
                renderer.sortingOrder = -120;
                EditorUtility.SetDirty(renderer);
            }
        }
        foreach (var tile in UnityEngine.Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
            if (tile.name == "GroundTIlemap" && tile.sortingOrder == -100) {
                tile.sortingOrder = -110;
                EditorUtility.SetDirty(tile);
            }
        }
        var signs = root.Find("장소 표지판");
        if (signs != null) foreach (var renderer in signs.GetComponentsInChildren<Renderer>(true)) {
            // 표지판을 월드/안개보다 뒤에 두어 아직 발견하지 않은 곳과 미니맵 위로 비치지 않게 합니다.
            if (renderer is SpriteRenderer && renderer.sortingOrder == 90) renderer.sortingOrder = -20;
            else if (renderer is MeshRenderer && renderer.sortingOrder == 100) renderer.sortingOrder = -19;
            EditorUtility.SetDirty(renderer);
        }
        var zones = root.Find("채집과 사냥 구역 · 위치와 크기 조절");
        if (zones != null) {
            UpdateOriginalZone(zones, "호박밭", new Vector2(-4f, -3.8f), new Vector2(3.4f, 2.1f),
                new Vector2(-4.8f, -3.8f), new Vector2(4.2f, 2.1f));
            UpdateOriginalZone(zones, "수박밭", new Vector2(-.2f, -5f), new Vector2(3.4f, 1.9f),
                new Vector2(-.2f, -5f), new Vector2(4.2f, 1.9f));
            UpdateOriginalZone(zones, "토마토밭", new Vector2(3.3f, -4.1f), new Vector2(3.4f, 2f),
                new Vector2(4.4f, -4.1f), new Vector2(4.2f, 2f));
        }
        var spawn = UnityEngine.Object.FindFirstObjectByType<SpawnManager>();
        if (spawn != null) {
            var data = new SerializedObject(spawn);
            data.FindProperty("orderedItemSpawns").boolValue = true;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawn);
        }
        Child(root, revisionName);
        RefreshGeneratedSigns(root);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    private static void RefreshGeneratedSigns(Transform root) {
        const string revisionName = "표지판 깊이 보정 완료 v3";
        if (root.Find(revisionName) != null) return;
        var signs = root.Find("장소 표지판");
        if (signs != null) foreach (Transform sign in signs) {
            var board = sign.GetComponent<SpriteRenderer>();
            if (board != null && board.sortingOrder == -20 && Mathf.Abs(sign.position.z) < .0001f) {
                // 카메라는 z=-10에 있는 직교 카메라: 집(z=0) 앞, 안개(z=-5) 뒤에 놓습니다.
                board.sortingOrder = 0;
                sign.position = new Vector3(sign.position.x, sign.position.y, -.25f);
                EditorUtility.SetDirty(board);
                EditorUtility.SetDirty(sign);
            }
            if (board == null || board.sortingOrder != 0 || Mathf.Abs(sign.position.z + .25f) > .0001f) continue;
            foreach (var label in sign.GetComponentsInChildren<TextMeshPro>(true)) {
                var renderer = label.GetComponent<MeshRenderer>();
                if (renderer == null || renderer.sortingOrder != -19 || Mathf.Abs(label.transform.localPosition.z) > .0001f) continue;
                renderer.sortingOrder = 0;
                var position = label.transform.localPosition;
                label.transform.localPosition = new Vector3(position.x, position.y, -.01f);
                EditorUtility.SetDirty(renderer);
                EditorUtility.SetDirty(label.transform);
            }
        }
        Child(root, revisionName);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    private static void UpdateOriginalZone(Transform parent, string name, Vector2 oldPosition, Vector2 oldSize,
        Vector2 newPosition, Vector2 newSize) {
        var child = parent.Find(name);
        var collider = child != null ? child.GetComponent<BoxCollider2D>() : null;
        if (collider == null || ((Vector2)child.position - oldPosition).sqrMagnitude > .0001f
            || (collider.size - oldSize).sqrMagnitude > .0001f) return;
        child.position = new Vector3(newPosition.x, newPosition.y, child.position.z);
        collider.size = newSize;
        EditorUtility.SetDirty(child);
        EditorUtility.SetDirty(collider);
    }

    private static Sprite LoadSprite(string path) {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(ForestPath + path).OfType<Sprite>()
            .OrderBy(s => s.name, StringComparer.Ordinal).FirstOrDefault();
        if (sprite == null) throw new InvalidOperationException("기존 숲 그림을 찾을 수 없습니다: " + path);
        return sprite;
    }

    private static Transform Child(Transform parent, string name) {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static Transform At(Transform parent, string name, Vector2 point) {
        var child = Child(parent, name);
        child.position = point;
        return child;
    }

    private static BoxCollider2D Zone(Transform parent, string name, Vector2 center, Vector2 size) {
        var range = At(parent, name, center).gameObject.AddComponent<BoxCollider2D>();
        range.size = size;
        range.isTrigger = true;
        return range;
    }

    private static void SetFixed(SerializedProperty entry, GameObject prefab, Transform point) {
        entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("point").objectReferenceValue = point;
    }

    private static void Path(Transform parent, Sprite sprite, Vector2[] points) {
        for (int segment = 1; segment < points.Length; segment++) {
            int steps = Mathf.CeilToInt(Vector2.Distance(points[segment - 1], points[segment]) / .4f);
            for (int i = 0; i < steps; i++) {
                var tile = At(parent, "흙길", Vector2.Lerp(points[segment - 1], points[segment], (float)i / steps));
                var renderer = tile.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = -90;
                tile.localScale = Vector3.one * (1.05f / sprite.bounds.size.x);
            }
        }
    }

    private static void Scenery(Transform parent, string name, Sprite sprite, Vector2 foot, float height) {
        var visual = At(parent, name, foot);
        float scale = height / sprite.bounds.size.y;
        visual.localScale = Vector3.one * scale;
        visual.position += new Vector3(-sprite.bounds.center.x * scale, -sprite.bounds.min.y * scale, 0f);
        var renderer = visual.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
    }

    private static void Boundary(Transform parent, Sprite[] trees) {
        var boundary = Child(parent, "첫 지역 경계 · 나무 울타리");
        Vector2[] points = { new Vector2(0f, 8.8f), new Vector2(17.4f, 0f),
            new Vector2(0f, -8.8f), new Vector2(-17.4f, 0f), new Vector2(0f, 8.8f) };
        var edge = boundary.gameObject.AddComponent<EdgeCollider2D>();
        edge.points = points;
        edge.edgeRadius = .1f;
        for (int side = 0; side < 4; side++) {
            Vector2 direction = points[side + 1] - points[side];
            Vector2 outside = new Vector2(-direction.y, direction.x).normalized * .55f;
            for (int i = 0; i < 15; i++) {
                Vector2 foot = Vector2.Lerp(points[side], points[side + 1], i / 15f) + outside;
                Scenery(boundary, "경계 나무", trees[(side + i) % trees.Length], foot, 1.8f + (i % 3) * .25f);
            }
        }
    }

    private static void Sign(Transform parent, TMP_FontAsset font, string text, Vector2 point, float width) {
        var sign = At(parent, text, point);
        var boardSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (boardSprite != null) {
            var board = sign.gameObject.AddComponent<SpriteRenderer>();
            board.sprite = boardSprite;
            board.drawMode = SpriteDrawMode.Sliced;
            board.size = new Vector2(width, .55f);
            board.color = new Color(.93f, .9f, .82f, .96f);
            board.sortingOrder = 90;
        }
        var label = Child(sign, "안내").gameObject.AddComponent<TextMeshPro>();
        label.font = font;
        label.text = text;
        label.fontSize = 2.7f;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = new Color(.12f, .11f, .1f);
        label.rectTransform.sizeDelta = new Vector2(width - .15f, .5f);
        label.GetComponent<MeshRenderer>().sortingOrder = 100;
    }
}
#endif
