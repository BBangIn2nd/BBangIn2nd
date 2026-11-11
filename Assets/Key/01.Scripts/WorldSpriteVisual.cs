using UnityEngine;

namespace Key._01.Scripts {
    // Keep rendering scale independent of the body's interaction and combat colliders.
    public static class WorldSpriteVisual {
        public static SpriteRenderer Apply(Transform owner, string childName, SpriteRenderer source,
            Sprite sprite, float height, Vector2 localCenter = default) {
            Transform visual = owner.Find(childName);
            if (visual == null) {
                visual = new GameObject(childName).transform;
                visual.SetParent(owner, false);
                visual.SetAsFirstSibling();
            }
            SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = visual.gameObject.AddComponent<SpriteRenderer>();
            if (source != null && source != renderer) {
                renderer.sharedMaterial = source.sharedMaterial;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder;
                renderer.color = source.color;
                renderer.flipX = source.flipX;
                renderer.flipY = source.flipY;
                source.enabled = false;
                source.sprite = null;
            }
            renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            Fit(renderer, height, localCenter);
            return renderer;
        }

        public static void Fit(SpriteRenderer renderer, float height, Vector2 localCenter = default) {
            if (renderer == null || renderer.sprite == null) return;
            Transform visual = renderer.transform;
            Vector3 parentScale = visual.parent != null ? visual.parent.lossyScale : Vector3.one;
            float scale = Mathf.Max(.05f, height) / Mathf.Max(.001f, renderer.sprite.bounds.size.y);
            visual.localScale = new Vector3(scale / Mathf.Max(.001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(.001f, Mathf.Abs(parentScale.y)), 1f);
            Vector3 center = renderer.sprite.bounds.center;
            visual.localPosition = new Vector3(localCenter.x - center.x * visual.localScale.x,
                localCenter.y - center.y * visual.localScale.y, 0f);
        }
    }
}
