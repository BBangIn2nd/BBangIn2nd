using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Bbang.UI {
    /// <summary>
    /// 6차 피드백: UI 흑백화. 월드는 볼륨이 흑백으로 만들고, 화면 UI는 여기서 흑백으로 맞춥니다.
    /// - 그림(Image · RawImage): 흑백 셰이더(Bbang/UI Monochrome) 재질을 씌웁니다. 재료 · 요리 그림처럼 색이 있는 스프라이트도 밝기만 남습니다.
    /// - 글자(TextMeshPro): 글자 메쉬가 새로 만들어질 때마다 정점 색을 밝기로 바꿉니다(리치 텍스트 색 태그까지).
    /// 캔버스를 새로 만들어도 자동으로 따라가므로 UI 코드에서 따로 신경 쓸 필요가 없습니다.
    /// 8차: 흑백이 가끔 풀리던 문제 → 씬마다 다른 볼륨에 기대지 않고, 여기서 씬을 넘어 살아 있는 전역 흑백 볼륨을 직접 들고
    /// 모든 게임 카메라의 후처리를 켭니다. UI는 캔버스 아래 개수가 바뀐 그 프레임에 바로 검사하고, 월드 글자(TextMeshPro)도 흑백으로 바꿉니다.
    /// 9차: 설정 창 +/-처럼 "같은 모양의 창을 다시 그리면" 캔버스 아래 개수가 그대로라 검사를 건너뛰어, 직접 붙인 그림이
    /// 다음 정기 검사(0.5초)까지 노랗게 보이던 문제 → BbangUI로 UI를 만들 때마다 표시(MarkDirty)해서 그 프레임에 꼭 검사하고,
    /// 검사는 다른 스크립트의 LateUpdate가 다 끝난 뒤(실행 순서 맨 뒤)에 합니다. 카메라 후처리는 카메라가 그리기 직전마다 확인합니다.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class BbangMonochrome : MonoBehaviour {
        public static bool Enabled = true;
        private static BbangMonochrome _instance;
        private static Material _material;
        private static bool _hooked, _dirty, _cameraHooked;
        private static readonly List<Graphic> Scratch = new();
        private static readonly Dictionary<int, int> CanvasCounts = new();
        private Camera[] _cameras = new Camera[8];
        private Volume _volume;
        private float _scanAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _instance = null;
            _material = null;
            Enabled = true;
            CanvasCounts.Clear();
            if (_hooked) TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            _hooked = false;
            _dirty = true;
            if (_cameraHooked) RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            _cameraHooked = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() {
            if (_instance != null) return;
            var go = new GameObject("Bbang Monochrome UI");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BbangMonochrome>();
            _instance.EnsureVolume();
            if (!_hooked) {
                TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
                _hooked = true;
            }
            if (!_cameraHooked) {
                RenderPipelineManager.beginCameraRendering += OnBeginCamera;
                _cameraHooked = true;
            }
        }

        /// <summary>새 UI가 생겼다고 알립니다(이번 프레임 끝에 캔버스를 바로 훑음).</summary>
        public static void MarkDirty() => _dirty = true;

        /// <summary>9차: 카메라가 그리기 직전마다 후처리 · 흑백 볼륨 층을 켜 둡니다(새 씬의 카메라가 0.5초 동안 컬러로 보이지 않게).</summary>
        private static void OnBeginCamera(ScriptableRenderContext context, Camera cam) {
            if (!Enabled) return;
            EnsureCamera(cam);
        }

        private static void EnsureCamera(Camera cam) {
            if (cam == null || cam.cameraType != CameraType.Game || cam.targetTexture != null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null || data.renderType != CameraRenderType.Base) return;
            if (!data.renderPostProcessing) data.renderPostProcessing = true;
            if ((data.volumeLayerMask.value & 1) == 0) data.volumeLayerMask = data.volumeLayerMask.value | 1;
        }

        /// <summary>UI 흑백 재질(없으면 null — 그때는 원래 색으로 그립니다).</summary>
        public static Material Material {
            get {
                if (_material != null) return _material;
                var shader = Resources.Load<Shader>("Bbang/Shaders/BbangUIMono");
                if (shader == null) shader = Shader.Find("Bbang/UI Monochrome");
                if (shader == null || !shader.isSupported) return null;
                _material = new Material(shader) { name = "Bbang UI Monochrome", hideFlags = HideFlags.DontSave };
                return _material;
            }
        }

        /// <summary>그림 하나를 바로 흑백으로(새로 만든 UI가 다음 검사 전에 한 프레임 색으로 보이지 않게).</summary>
        public static void Apply(Graphic graphic) {
            if (!Enabled || graphic == null || graphic is TMP_Text || graphic is TMP_SubMeshUI) return;
            var mat = Material;
            if (mat == null) return;
            var current = graphic.material;
            if (current == null || current == graphic.defaultMaterial) graphic.material = mat;
        }

        /// <summary>씬이 바뀌어도 남는 전역 흑백 볼륨(우선순위가 가장 높아 다른 볼륨이 채도를 되돌리지 못함).</summary>
        private void EnsureVolume() {
            if (_volume != null) return;
            var go = new GameObject("Bbang Monochrome Volume") { layer = 0 };
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 1000f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Bbang Monochrome";
            profile.hideFlags = HideFlags.DontSave;
            var color = profile.Add<ColorAdjustments>(false);
            color.saturation.Override(-100f);
            _volume.sharedProfile = profile;
        }

        /// <summary>화면에 그리는 게임 카메라는 모두 후처리를 켜고 흑백 볼륨 층을 봅니다.</summary>
        private void EnsureCameras() {
            int count = Camera.allCamerasCount;
            if (_cameras.Length < count) _cameras = new Camera[count + 4];
            count = Camera.GetAllCameras(_cameras);
            for (int i = 0; i < count; i++) {
                EnsureCamera(_cameras[i]);
                _cameras[i] = null;
            }
        }

        private void LateUpdate() {
            if (!Enabled) return;
            bool full = Time.unscaledTime >= _scanAt;
            if (full) {
                _scanAt = Time.unscaledTime + .5f;
                EnsureVolume();
                EnsureCameras();
            }
            if (_volume != null && !_volume.gameObject.activeSelf) _volume.gameObject.SetActive(true);
            var mat = Material;
            if (mat == null) return;
            bool dirty = _dirty;
            _dirty = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) {
                if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                // 새 창 · 새 칸이 생긴 캔버스는 그 프레임에 바로, 나머지는 0.5초마다 한 번 훑습니다.
                int id = canvas.GetInstanceID(), n = canvas.transform.hierarchyCount;
                if (!full && !dirty && CanvasCounts.TryGetValue(id, out int seen) && seen == n) continue;
                CanvasCounts[id] = n;
                canvas.GetComponentsInChildren(true, Scratch);
                for (int i = 0; i < Scratch.Count; i++) {
                    var g = Scratch[i];
                    if (g == null || g is TMP_Text || g is TMP_SubMeshUI) continue;
                    var current = g.material;
                    if (current == null || current == g.defaultMaterial) g.material = mat;
                }
                Scratch.Clear();
            }
        }

        private static void OnTextChanged(Object obj) {
            // 화면 글자(TextMeshProUGUI)와 월드에 뜨는 글자(TextMeshPro) 모두.
            if (!Enabled || !(obj is TMP_Text text) || text == null) return;
            var info = text.textInfo;
            if (info == null || info.meshInfo == null) return;
            bool changed = false;
            for (int m = 0; m < info.meshInfo.Length; m++) {
                var colors = info.meshInfo[m].colors32;
                if (colors == null) continue;
                for (int i = 0; i < colors.Length; i++) {
                    var c = colors[i];
                    if (c.r == c.g && c.g == c.b) continue;
                    byte l = (byte)((c.r * 77 + c.g * 150 + c.b * 29) >> 8);
                    colors[i] = new Color32(l, l, l, c.a);
                    changed = true;
                }
            }
            if (changed) text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
