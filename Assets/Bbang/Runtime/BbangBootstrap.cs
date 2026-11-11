using Bbang.FX;
using Bbang.UI;
using Bbang.World;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bbang {
    /// <summary>
    /// 장면 파일을 건드리지 않고 새 시스템을 끼워 넣는 진입점.
    /// 낮 장면이 열리면 넓은 탐험 월드를 짓고, 밤 장면이 열리면 환경음을 바꿉니다.
    /// </summary>
    public static class BbangBootstrap {
        private static bool _hooked;
        private static GameFlowSettingsSO _settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            if (_hooked) SceneManager.sceneLoaded -= HandleSceneLoaded;
            _hooked = false;
            _settings = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize() {
            if (!_hooked) {
                SceneManager.sceneLoaded += HandleSceneLoaded;
                _hooked = true;
            }
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (_settings == null) _settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            if (_settings == null || !scene.IsValid()) return;

            if (scene.name == _settings.dayScene) {
                var existing = BbangDayWorld.Instance;
                if (existing == null || existing.gameObject.scene != scene) BbangDayWorld.Create(scene);
                // 환경음은 월드가 낮/밤을 보고 직접 정합니다.
            }
            else if (scene.name == _settings.restaurantScene) {
                // 밤 식당을 2D 아이소메트릭으로 새로 짓습니다. 그림이 없으면 옛 장면을 그대로 씁니다.
                if (Bbang.Kitchen.BbangKitchen.Ensure(scene) == null) {
                    BbangSfx.Ambience("night", .22f);
                    StyleRestaurant(scene);
                }
            }
            else BbangSfx.Ambience(null);
        }

        /// <summary>밤 식당의 옛 UI를 새 잉크 스타일에 맞춥니다(장면 파일은 그대로).</summary>
        private static void StyleRestaurant(Scene scene) {
            foreach (var root in scene.GetRootGameObjects()) {
                // 레시피 목록 패널은 수첩(Tab)으로 옮겼습니다.
                if (root.name == "Canvas") {
                    var list = root.transform.Find("List");
                    if (list != null) list.gameObject.SetActive(false);
                }
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                    if (t.name != "Campaign Station Label") continue;
                    var plate = t.GetComponent<Image>();
                    if (plate != null) {
                        plate.sprite = BbangTheme.Chip;
                        plate.type = BbangTheme.TypeFor(plate.sprite);
                        plate.color = Color.white;
                    }
                    foreach (var label in t.GetComponentsInChildren<TMP_Text>(true)) {
                        label.font = BbangTheme.Bold;
                        label.color = BbangTheme.Paper;
                        label.fontStyle = FontStyles.Normal;
                    }
                }
            }
        }
    }
}
