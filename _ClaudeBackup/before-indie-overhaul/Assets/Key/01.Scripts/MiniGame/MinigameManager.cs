using System.Collections.Generic;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;
using Unity.Cinemachine;

namespace Key._01.Scripts.MiniGame {
    public class MinigameManager : MonoBehaviour {
        public static MinigameManager Instance { get; private set; }

        [SerializeField] private Transform panelRoot;
        [SerializeField, Range(0.5f, 1f)] private float gatheringZoom = 0.92f;
        [SerializeField, Min(0.1f)] private float worldMinigameWidth = 2.4f;

        public bool IsPlaying => _currentMinigame != null && _currentMinigame.gameObject.activeSelf;
        public string InstructionText => !IsPlaying ? string.Empty : _currentMinigame switch {
            MinigameJack => "SPACE를 연타해 게이지를 채우세요 · ESC 취소",
            MinigameWasd => "화면에 표시된 W / A / S / D를 누르세요 · ESC 취소",
            MinigameDredge => "바늘이 표시 구간에 들어오면 SPACE · ESC 취소",
            _ => "채집 도전을 완료하세요 · ESC 취소"
        };

        private readonly Dictionary<MiniGameDataSO, AbstractMinigame> _minigames = new Dictionary<MiniGameDataSO, AbstractMinigame>();
        private AbstractMinigame _currentMinigame;
        private Transform _inactiveRoot;
        private CinemachineCamera _camera;
        private float _normalCameraSize;
        private bool _cameraZoomed;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            GameObject inactiveRootObject = new GameObject("Inactive Minigame Root");
            _inactiveRoot = inactiveRootObject.transform;
            _inactiveRoot.SetParent(transform, false);
            inactiveRootObject.SetActive(false);
        }

        private void Start() {
            if (GameManager.Instance != null)
                GameManager.Instance.OnNightStage1Start += StopCurrentMinigame;
            _camera = FindFirstObjectByType<CinemachineCamera>();
        }

        private void OnDestroy() {
            if (Instance != this) return;
            RestoreCamera();

            if (GameManager.Instance != null)
                GameManager.Instance.OnNightStage1Start -= StopCurrentMinigame;
            Instance = null;
        }

        public void OpenMinigame(MiniGameDataSO data, PlayerInventory inventory,
            AbstractInteractable interactable) {
            if (GameManager.Instance == null || !GameManager.Instance.CanFarm
                || inventory == null || interactable == null) return;
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf) return;

            if (data == null)
                throw new MissingReferenceException($"{interactable.name}: MiniGameDataSO가 연결되지 않았습니다.");
            if (data.prefab == null && data.minigameType != MinigameType.Wasd)
                throw new MissingReferenceException($"{data.name}: Prefab이 연결되지 않았습니다.");

            if (!_minigames.TryGetValue(data, out AbstractMinigame minigame) || minigame == null) {
                GameObject instance;
                if (data.prefab != null) instance = Instantiate(data.prefab, _inactiveRoot);
                else {
                    instance = new GameObject("WASD Gathering");
                    instance.SetActive(false);
                    instance.transform.SetParent(_inactiveRoot, false);
                    instance.AddComponent<MinigameWasd>();
                }
                instance.SetActive(false);
                // Sprite/physics minigames must stay in world coordinates; UGUI panels use the canvas.
                instance.transform.SetParent(instance.transform is RectTransform ? panelRoot : transform, false);
                minigame = instance.GetComponent<AbstractMinigame>();
                if (minigame == null)
                    throw new MissingComponentException($"{data.prefab.name}: AbstractMinigame가 없습니다.");

                _minigames[data] = minigame;
            }

            _currentMinigame = minigame;
            _currentMinigame.StartGame(data, inventory, interactable);
            PositionMinigame(inventory.transform);
            if (_camera != null && !_cameraZoomed) {
                _normalCameraSize = _camera.Lens.OrthographicSize;
                _camera.Lens.OrthographicSize = _normalCameraSize * gatheringZoom;
                _cameraZoomed = true;
            }
        }

        private void PositionMinigame(Transform playerTransform) {
            if (_currentMinigame == null || Camera.main == null) return;
            Canvas canvas = _currentMinigame.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace) {
                RectTransform rect = _currentMinigame.transform as RectTransform;
                if (rect == null) return;
                RectTransform content = rect.childCount > 0 ? rect.GetChild(0) as RectTransform : null;
                float width = Mathf.Clamp(Screen.width * 0.25f, 220f, 420f);
                if (content != null && content.rect.width > 0f) {
                    float scale = width / (content.rect.width * Mathf.Max(0.01f, canvas.scaleFactor));
                    rect.localScale = Vector3.one * scale;
                    var overlay = rect.GetComponent<UnityEngine.UI.Image>();
                    if (overlay != null) overlay.enabled = false;
                }
                Vector2 screenPoint = Camera.main.WorldToScreenPoint(playerTransform.position);
                screenPoint.x = Mathf.Clamp(screenPoint.x + width * 0.5f + 45f, width * 0.5f, Screen.width - width * 0.5f);
                if (rect.parent is RectTransform parent
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint,
                        canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
                        out Vector2 localPoint)) rect.localPosition = localPoint;
            }
            else {
                SpriteRenderer sprite = _currentMinigame.GetComponent<SpriteRenderer>();
                if (sprite != null && sprite.sprite != null) {
                    float width = sprite.sprite.bounds.size.x * Mathf.Abs(sprite.transform.lossyScale.x);
                    if (width > 0.001f) _currentMinigame.transform.localScale *= worldMinigameWidth / width;
                }
                _currentMinigame.transform.position = playerTransform.position + Vector3.right * (worldMinigameWidth * 0.5f + 0.6f);
            }
        }

        public void RestoreCamera() {
            if (_cameraZoomed && _camera != null) _camera.Lens.OrthographicSize = _normalCameraSize;
            _cameraZoomed = false;
        }

        public void StopCurrentMinigame() {
            if (_currentMinigame != null && _currentMinigame.gameObject.activeSelf)
                _currentMinigame.StopGame();
            RestoreCamera();
        }
    }
}
