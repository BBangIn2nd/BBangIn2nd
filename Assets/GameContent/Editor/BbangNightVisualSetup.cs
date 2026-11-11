using System;
using System.Linq;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.InteractObject.FoodBox;
using NightTeam._03_RealScripts.Player;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Run with NightScene open, before its normal SaveScene call. Physics and scene roots stay unchanged.
public static class BbangNightVisualSetup
{
    private const string VisualName = "Campaign Character Visual";

    public static void Configure()
    {
        Sprite fallback = LoadSprite("Assets/Hyunwoo/Bbang2_-_PlayerMorning_Idle.png");
        if (fallback == null) throw new InvalidOperationException("기존 캐릭터 스프라이트를 찾을 수 없습니다.");
        Quaternion facing = Camera.main != null ? Camera.main.transform.rotation : Quaternion.Euler(45f, -45f, 0f);
        var settings = AssetDatabase.LoadAssetAtPath<GameFlowSettingsSO>("Assets/Resources/Bbang/GameFlowSettings.asset");
        var font = settings != null ? settings.font : TMP_Settings.defaultFontAsset;

        foreach (var customer in Object.FindObjectsByType<N_CustomerInteract>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var definition = customer.Definition;
            Sprite sprite = definition != null && definition.sprite != null ? definition.sprite : fallback;
            float height = definition != null ? definition.spriteHeight : 3f;
            HideLegacyBody(customer.transform);
            var visual = CreateSprite(customer.transform, VisualName, sprite, height, facing);
            visual.transform.localPosition = definition != null ? definition.spriteOffset : Vector3.zero;
            var serialized = new SerializedObject(customer);
            serialized.FindProperty("customerSprite").objectReferenceValue = visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(customer);
        }

        foreach (var player in Object.FindObjectsByType<N_Player>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            // The original Visual is also a camera target/collider. Keep its transform and components in place.
            var original = player.transform.Find("Visual");
            Sprite sprite = original != null ? original.GetComponent<SpriteRenderer>()?.sprite : null;
            if (original != null)
                foreach (var renderer in original.GetComponentsInChildren<Renderer>(true))
                    if (!renderer.transform.name.StartsWith("Campaign ", StringComparison.Ordinal)) renderer.enabled = false;
            var rootBody = player.GetComponent<MeshRenderer>();
            if (rootBody != null) rootBody.enabled = false;
            var visual = CreateSprite(player.transform, VisualName, sprite != null ? sprite : fallback, 3.6f, facing);
            var billboard = visual.GetComponent<BbangBillboard>();
            if (billboard == null) billboard = visual.gameObject.AddComponent<BbangBillboard>();
            billboard.Configure(player.transform);
            EditorUtility.SetDirty(billboard);
        }

        Sprite cabinet = LoadSprite("Assets/2D Restaurant Bundle/Sprite/Scene/cabinet.png");
        Sprite cooker = LoadSprite("Assets/2D Restaurant Bundle/Sprite/Scene/cooker.png");
        var shelves = Object.FindObjectsByType<N_FoodBox>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(s=>s.transform.position.x).ToArray();
        for (int i=0;i<shelves.Length;i++) {
            ConfigureStation(shelves[i].transform, cabinet, "재료 선반", 4f, font, facing);
            shelves[i].transform.Find("Campaign Station Label").gameObject.SetActive(i==shelves.Length/2);
        }
        foreach (var cookerObject in Object.FindObjectsByType<N_CookBox>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ConfigureStation(cookerObject.transform, cooker, "조리대", 4f, font, facing);

        NormalizeBubblePrefab();
        Debug.Log("BBANG_NIGHT_VISUALS_CONFIGURED: physical roots preserved; character/station visuals normalized.");
    }

    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();

    private static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, float worldHeight, Quaternion rotation)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
        }
        child.localPosition = Vector3.zero;
        child.rotation = rotation;
        child.localScale = Vector3.one;
        var renderer = child.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.enabled = true;
        renderer.sortingOrder = 5;
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        float units = Mathf.Max(0.1f, worldHeight) / Mathf.Max(0.001f, sprite.bounds.size.y);
        Vector3 inherited = child.lossyScale;
        child.localScale = new Vector3(units / Safe(inherited.x), units / Safe(inherited.y), units / Safe(inherited.z));
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(child);
        return renderer;
    }

    private static float Safe(float value) => Mathf.Max(0.001f, Mathf.Abs(value));

    private static void HideLegacyBody(Transform body)
    {
        foreach (var renderer in body.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.transform.name.StartsWith("Campaign ", StringComparison.Ordinal)) continue;
            renderer.enabled = false;
            EditorUtility.SetDirty(renderer);
        }
    }

    private static void ConfigureStation(Transform station, Sprite sprite, string title, float height, TMP_FontAsset font, Quaternion facing)
    {
        if (sprite != null)
        {
            HideLegacyBody(station);
            CreateSprite(station, "Campaign Station Visual", sprite, height, facing);
        }
        Transform existing = station.Find("Campaign Station Label");
        var label = existing != null ? existing.gameObject : new GameObject("Campaign Station Label", typeof(RectTransform), typeof(Canvas), typeof(Image));
        var rect = label.GetComponent<RectTransform>();
        rect.SetParent(station, false);
        rect.rotation = facing;
        rect.localScale = Vector3.one;
        Vector3 scale = rect.lossyScale;
        rect.localScale = new Vector3(0.025f / Safe(scale.x), 0.025f / Safe(scale.y), 0.025f / Safe(scale.z));
        rect.position = station.position + Vector3.up * (height * 0.5f + 0.8f);
        rect.sizeDelta = new Vector2(250f, 52f);
        label.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        label.GetComponent<Canvas>().sortingOrder = 30;
        var image = label.GetComponent<Image>();
        image.color = new Color(0.95f, 0.94f, 0.90f, 0.95f);
        image.raycastTarget = false;
        var text = label.GetComponentInChildren<TextMeshProUGUI>();
        if (text == null)
        {
            var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(rect, false);
            text = textObject.GetComponent<TextMeshProUGUI>();
        }
        text.font = font;
        text.text = title;
        text.fontSize = 30f;
        text.color = Color.black;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        EditorUtility.SetDirty(label);
        EditorUtility.SetDirty(text);
    }

    private static void NormalizeBubblePrefab()
    {
        const string path = "Assets/NightTeam/04_Prefabs/Bubblechat.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Old imported sprite/material objects can survive in Library even with missing source assets.
            // Clearing the obsolete background explicitly selects N_BubbleChat's measured Canvas presentation.
            foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.enabled = false;
                renderer.sprite = null;
                renderer.sharedMaterial = null;
            }
            PrefabUtility.SaveAsPrefabAsset(prefab, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }
}
