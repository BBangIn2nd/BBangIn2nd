using UnityEngine;

namespace Key._01.Scripts.Plant {
    public class SafePlant : MonoBehaviour {
        [SerializeField] private SafePlantDataSO data;

        private void Awake() {
            GetComponentInChildren<SpriteRenderer>().sprite = data.sprite;
        }
    }
}
