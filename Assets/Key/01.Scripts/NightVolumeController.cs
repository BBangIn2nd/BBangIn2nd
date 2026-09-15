using UnityEngine;
using UnityEngine.Rendering;

namespace Key._01.Scripts {
    public class NightVolumeController : MonoBehaviour {
        [SerializeField] private Volume nightVolume;
        [SerializeField, Range(0f, 1f)] private float nightStage1Weight = 0.5f;
        [SerializeField, Range(0f, 1f)] private float nightStage2Weight = 1f;

        private void Awake() {
            if (nightVolume == null)
                throw new MissingReferenceException($"{name}: Night Volume이 연결되지 않았습니다.");

            EnterDay();
        }

        private void Start() {
            GameManager.Instance.OnDayStart += EnterDay;
            GameManager.Instance.OnNightStage1Start += EnterNightStage1;
            GameManager.Instance.OnNightStage2Start += EnterNightStage2;
            ApplyCurrentState();
        }

        private void OnDestroy() {
            if (GameManager.Instance == null) return;

            GameManager.Instance.OnDayStart -= EnterDay;
            GameManager.Instance.OnNightStage1Start -= EnterNightStage1;
            GameManager.Instance.OnNightStage2Start -= EnterNightStage2;
        }

        private void ApplyCurrentState() {
            switch (GameManager.Instance.CurrentGameState) {
                case GameState.Day:
                    EnterDay();
                    break;
                case GameState.NightStage1:
                    EnterNightStage1();
                    break;
                default:
                    EnterNightStage2();
                    break;
            }
        }

        private void EnterDay() {
            nightVolume.gameObject.SetActive(false);
        }

        private void EnterNightStage1() {
            nightVolume.weight = nightStage1Weight;
            nightVolume.gameObject.SetActive(true);
        }

        private void EnterNightStage2() {
            nightVolume.weight = nightStage2Weight;
            nightVolume.gameObject.SetActive(true);
        }
    }
}
