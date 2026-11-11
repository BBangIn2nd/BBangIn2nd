using Bbang.Minigames;
using Bbang.World;
using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Key._01.Scripts.MiniGame {
    /// <summary>
    /// 낮 채집 · 포획 미니게임 진입점. 기존 API(OpenMinigame / IsPlaying / InstructionText)는 그대로 두고,
    /// 화면은 새 잉크 카드 미니게임(Bbang.Minigames)으로 그립니다.
    /// </summary>
    public class MinigameManager : MonoBehaviour {
        public static MinigameManager Instance { get; private set; }

        [Tooltip("이전 UGUI 미니게임 패널의 부모. 새 미니게임은 HUD 캔버스를 사용하므로 호환용으로만 남겨 둡니다.")]
        [SerializeField] private Transform panelRoot;
        [SerializeField, Range(0.5f, 1f)] private float gatheringZoom = 0.88f;
        [Tooltip("호환용 값입니다.")]
        [SerializeField, Min(0.1f)] private float worldMinigameWidth = 2.4f;

        private BbangMinigame _active;
        private CinemachineCamera _camera;
        private float _normalSize, _zoomTarget = 1f, _zoom = 1f;
        private bool _hasNormalSize;

        public bool IsPlaying => _active != null && _active.IsRunning;
        public string InstructionText => _active != null && _active.IsRunning ? _active.Instruction + " · ESC 그만두기" : string.Empty;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start() {
            if (GameManager.Instance != null) GameManager.Instance.OnNightStage1Start += StopCurrentMinigame;
            _camera = FindFirstObjectByType<CinemachineCamera>();
        }

        private void OnDestroy() {
            if (Instance != this) return;
            RestoreCamera();
            if (GameManager.Instance != null) GameManager.Instance.OnNightStage1Start -= StopCurrentMinigame;
            Instance = null;
        }

        private bool CanOpen => GameManager.Instance != null && GameManager.Instance.CanFarm && !IsPlaying
                                && !GameManager.Instance.IsGamePaused;

        private static int SkillOf(PlayerInventory inventory, ItemSO item, out bool mastered) {
            int level = PlayerSkillLevel.LevelOf(item);
            mastered = item != null && level >= BbangGather.MaxLevel;
            return level;
        }

        private static Transform PlayerAnchor(PlayerInventory inventory) {
            var world = BbangDayWorld.Instance;
            if (world != null && world.Player != null) return world.Player;
            var player = FindFirstObjectByType<Player.Player>();
            return player != null ? player.transform : inventory != null ? inventory.transform : null;
        }

        public void OpenMinigame(MiniGameDataSO data, PlayerInventory inventory, AbstractInteractable interactable) {
            if (!CanOpen || inventory == null || interactable == null) return;
            var item = interactable.ItemData;
            int level = SkillOf(inventory, item, out bool mastered);
            void Collected() {
                if (interactable == null) return;
                bool collected = interactable.Collect(inventory);
                if (collected) {
                    Gain(item);
                }
            }
            // 숙련도 10: 미니게임 없이 바로 채집합니다.
            if (BbangGather.Instant(level)) { InstantHarvest(inventory, item); Collected(); return; }
            var style = BbangGather.StyleOf(item);
            var setup = new MinigameSetup {
                Title = (item != null ? item.DisplayName : "재료") + " 채집",
                Subtitle = BbangGather.Subtitle(level),
                Badge = BbangGather.Badge(level),
                Icon = item != null ? item.Icon : null,
                Anchor = PlayerAnchor(inventory),
                TimeLimit = data != null && data.timeLimit > 0f ? Mathf.Max(5f, data.timeLimit) : BbangGather.TimeLimit(style, 0f),
                OnSuccess = Collected,
                OnFail = () => GameManager.Instance?.Notify("채집에 실패했어요. 다시 E를 눌러 도전할 수 있어요."),
            };
            Begin(BbangGather.Open(style, setup, level, mastered));
        }

        /// <summary>숙련도 10 재료: 손이 척척 가서 미니게임 없이 바로 챙깁니다.</summary>
        private static void InstantHarvest(PlayerInventory inventory, ItemSO item) {
            var anchor = PlayerAnchor(inventory);
            if (anchor != null) Bbang.FX.BbangWorldFx.FloatText(anchor.position + Vector3.up * 1.3f, "숙련! 척척", true);
            Bbang.FX.BbangSfx.Play("pop", .9f, 1.2f);
        }

        public void OpenCatch(IBbangCatchTarget animal, PlayerInventory inventory) {
            if (!CanOpen || animal == null || inventory == null) return;
            var drop = animal.CatchDrop;
            int level = SkillOf(inventory, drop, out bool mastered);
            animal.SetHeld(true);
            Sprite icon = animal.CatchIcon;
            var anchor = PlayerAnchor(inventory);
            var setup = new MinigameSetup {
                Title = animal.HintName + " 포획",
                Subtitle = drop != null ? $"성공하면 {drop.DisplayName} ×{animal.CatchCount} · 숙련도 {level}" : $"숙련도 {level}",
                Badge = BbangGather.Badge(level),
                Icon = icon != null ? icon : drop != null ? drop.Icon : null,
                Anchor = anchor,
                TimeLimit = 12f,
                Difficulty = animal.Difficulty,
                OnSuccess = () => { if (Alive(animal)) animal.Capture(inventory); },
                OnFail = () => {
                    if (Alive(animal)) animal.Escape(anchor);
                    GameManager.Instance?.Notify("놓쳤어요! 잠시 뒤 다시 살금살금 다가가세요.");
                },
                OnCancel = () => { if (Alive(animal)) animal.Escape(anchor); },
            };
            var game = BbangMinigame.Open<LassoMinigame>(setup, level, mastered);
            game.Difficulty = animal.Difficulty;
            Begin(game);
        }

        /// <summary>숙련도를 올리고, 10이 되면 알려 줍니다.</summary>
        public static void Gain(ItemSO item) {
            if (item == null) return;
            int before = PlayerSkillLevel.LevelOf(item);
            int level = PlayerSkillLevel.Gain(item);
            if (level > before && level >= BbangGather.MaxLevel)
                GameManager.Instance?.Notify($"{item.DisplayName} 숙련도 최고! 이제 미니게임 없이 바로 채집해요.");
        }

        /// <summary>유니티 가짜 null까지 확인합니다(미니게임 도중 사라진 짐승).</summary>
        private static bool Alive(IBbangCatchTarget target) => target is Object o ? o != null : target != null;

        public void OpenLockpick(BbangCache cache, PlayerInventory inventory) {
            if (IsPlaying || cache == null || inventory == null || GameManager.Instance == null || GameManager.Instance.IsGamePaused) return;
            var setup = new MinigameSetup {
                Title = "보급 상자",
                Subtitle = "낡은 자물쇠를 따 보자",
                Icon = Bbang.UI.BbangTheme.Icon("chest"),
                Anchor = PlayerAnchor(inventory),
                TimeLimit = 10f,
                OnSuccess = () => { if (cache != null) cache.Open(inventory); },
                OnFail = () => GameManager.Instance?.Notify("자물쇠가 걸렸어요. 다시 시도할 수 있어요."),
            };
            var game = BbangMinigame.Open<TimingMinigame>(setup, 0, false);
            game.Lockpick = true;
            game.Required = 3;
            game.MissesAllowed = 1;
            game.ArcDegrees = 40f;
            game.Speed = 240f;
            Begin(game);
        }

        /// <summary>
        /// 덤불 뒤지기처럼 결과를 미리 알리지 않는 채집. skillItem의 숙련도로 난이도를 정합니다.
        /// </summary>
        public bool OpenGather(string title, string subtitle, Sprite icon, ItemSO skillItem, MinigameType type,
            PlayerInventory inventory, System.Action onSuccess, System.Action onFail = null, string failNotice = null, float difficulty = 0f) {
            if (!CanOpen || inventory == null) return false;
            int level = SkillOf(inventory, skillItem, out bool mastered);
            if (BbangGather.Instant(level)) {
                // 숙련도 10: 미니게임 없이 바로 채집(숙련은 이미 최고라 더 오르지 않습니다).
                InstantHarvest(inventory, skillItem);
                onSuccess?.Invoke();
                return true;
            }
            var style = BbangGather.StyleOf(skillItem);
            var setup = new MinigameSetup {
                Title = title,
                Subtitle = string.IsNullOrEmpty(subtitle) ? BbangGather.Subtitle(level) : subtitle + " · " + BbangGather.Subtitle(level),
                Badge = BbangGather.Badge(level),
                Icon = icon,
                Anchor = PlayerAnchor(inventory),
                TimeLimit = BbangGather.TimeLimit(style, difficulty),
                Difficulty = difficulty,
                OnSuccess = () => {
                    onSuccess?.Invoke();
                    if (skillItem != null) Gain(skillItem);
                },
                OnFail = () => { onFail?.Invoke(); GameManager.Instance?.Notify(failNotice ?? "덤불이 흔들리기만 했어요. 다시 E를 눌러 도전하세요."); },
            };
            Begin(BbangGather.Open(style, setup, level, mastered));
            return true;
        }

        private void Begin(BbangMinigame game) {
            _active = game;
            // 8차: 미니게임 중 카메라가 스르륵 당겨지는 연출은 뺐습니다(화면이 가만히 있게).
            _zoomTarget = 1f;
        }

        private void LateUpdate() {
            if (_active == null || !_active.IsRunning) _zoomTarget = 1f;
            if (_camera == null) return;
            if (!_hasNormalSize) {
                if (Mathf.Approximately(_zoomTarget, 1f)) return;
                _normalSize = _camera.Lens.OrthographicSize;
                _hasNormalSize = true;
            }
            _zoom = Mathf.MoveTowards(_zoom, _zoomTarget, Time.unscaledDeltaTime * .9f);
            var lens = _camera.Lens;
            lens.OrthographicSize = _normalSize * Mathf.SmoothStep(0f, 1f, 1f) * _zoom;
            _camera.Lens = lens;
            if (Mathf.Approximately(_zoom, 1f) && Mathf.Approximately(_zoomTarget, 1f)) _hasNormalSize = false;
        }

        public void RestoreCamera() {
            _zoomTarget = 1f;
        }

        public void StopCurrentMinigame() {
            if (_active != null && _active.IsRunning) _active.Cancel();
            RestoreCamera();
        }
    }
}
