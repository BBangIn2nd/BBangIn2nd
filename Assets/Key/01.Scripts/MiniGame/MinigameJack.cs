using DG.Tweening;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Key._01.Scripts.MiniGame {
    public class MinigameJack : AbstractMinigame {
        [SerializeField] private float max = 100f;
        public float current {
            get { return _current; }
            private set {
                if (value < 0) value = 0;
                _current = value;
            }
        }
        [SerializeField] private float perClick = 5f;
        [SerializeField] private float minusPerFrame = 3f;
        [SerializeField, Min(0f)] private float perClickIncreasePerLevel = 1f;
        [SerializeField, Min(0f)] private float minusPerFrameDecreasePerLevel = 0.25f;

        [SerializeField] private TextMeshProUGUI _currentText;
        private PlayerInputHandler _inputHandler;
        
        private bool _isCleared;
        private float _current;
        private bool _isStarted = false;
        private float _currentPerClick;
        private float _currentMinusPerFrame;

        protected override void Awake() {
            base.Awake();

            if (_currentText == null)
                throw new MissingReferenceException($"{name}: Current Text가 연결되지 않았습니다.");
            _inputHandler = player.GetComponent<PlayerInputHandler>();
            var settings = Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            if (settings != null && settings.font != null) _currentText.font = settings.font;
            _currentText.color = Color.white;
            _currentText.alignment = TextAlignmentOptions.Center;
            _currentText.fontSize = 44f;
            _currentText.enableAutoSizing = true;
            _currentText.fontSizeMin = 28f;
            _currentText.fontSizeMax = 44f;
            _currentText.raycastTarget = false;
            _currentText.rectTransform.anchoredPosition = Vector2.zero;
            _currentText.rectTransform.sizeDelta = new Vector2(600f, 300f);
            Image background = _currentText.transform.parent != null
                ? _currentText.transform.parent.GetComponent<Image>() : null;
            if (background != null) {
                background.color = new Color(0.06f, 0.10f, 0.14f, 0.97f);
                foreach (Button button in background.GetComponentsInChildren<Button>(true)) {
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.color = Color.black;
                }
            }
        }

        protected override void OnEnable() {
            base.OnEnable();

            int skillLevel = player.SkillLevelCompo.GetSkillLevel(_interactable.ItemData);
            _currentPerClick = perClick + perClickIncreasePerLevel * skillLevel;
            if (player.SkillLevelCompo.IsMastered(_interactable.ItemData)) _currentPerClick = max;
            _currentMinusPerFrame = Mathf.Max(0f, minusPerFrame - minusPerFrameDecreasePerLevel * skillLevel);
            _isCleared = false;
            _isStarted = false;

            RefreshPrompt();
            _inputHandler.Space += OnSpaceKeyPressed;
        }
        
        protected override void Update() {
            base.Update();
            if (!isPlaying || _isCleared) return;

            current -= _currentMinusPerFrame * Time.deltaTime;

            if (_isStarted && current <= 0) {
                GameManager.Instance?.Notify("채집이 멈췄어요. E로 다시 도전할 수 있어요.");
                StopGame();
            }
            RefreshPrompt();
        }

        private void RefreshPrompt() {
            string remaining = timeLimit > 0f ? $" · {Mathf.CeilToInt(currentTime)}초 남음" : string.Empty;
            _currentText.text = $"{_interactable.ItemData.DisplayName} 채집\nSPACE 연타\n{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}{remaining}\n<size=70%>ESC 취소</size>";
        }

        private void OnSpaceKeyPressed() {
            if (!isPlaying || _isCleared || Time.timeScale == 0f) return;
            if (!_isStarted) _isStarted = true;

            current += _currentPerClick;
            if (current >= max) {
                current = Mathf.Clamp(current, 0, max);
                _isCleared = CompleteGame();
                if (!_isCleared) {
                    StopGame();
                    return;
                }

                _currentText.text = "채집 완료";
                StopGame();
            }
        }

        protected override void OnDisable() {
            _isCleared = false;
            current = 0;
            _inputHandler.Space -= OnSpaceKeyPressed;
            base.OnDisable();
        }

        public override void StopGame() {
            base.StopGame();

            current = 0;
        }
    }
}
