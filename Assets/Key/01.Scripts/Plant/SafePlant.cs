using UnityEngine;

namespace Key._01.Scripts.Plant {
    public class SafePlant : MonoBehaviour {
        [SerializeField] private SafePlantDataSO data;

        private void Awake() {
            SpriteRenderer sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null && data != null) sprite.sprite = data.sprite;
        }
    }
}
