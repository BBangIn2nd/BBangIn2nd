using UnityEngine;

using DG.Tweening;
using TMPro;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        protected MiniGameDataSO data;
        
        protected GameObject prefab;
        protected string gameName;
        protected string description;
        protected MinigameType minigameType;
        protected float timeLimit;
        protected float currentTime;
        protected bool isPlaying;
        protected Player.Player player;

        [SerializeField, Min(0f)] private float fadeOutDuration = 0.3f;

        private Player.PlayerInventory _inventory;
        protected Item.AbstractInteractable _interactable;
        private CanvasGroup _canvasGroup;
        private SpriteRenderer[] _spriteRenderers;
        private Color[] _spriteColors;
        private TextMeshPro[] _texts;
        private Color[] _textColors;
        private Sequence _fadeSequence;

        protected virtual void Awake() {
            player = FindFirstObjectByType<Player.Player>();
            if (player == null)
                throw new MissingReferenceException($"{name}: Player가 씬에 없습니다.");

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _spriteColors = new Color[_spriteRenderers.Length];
            for (int i = 0; i < _spriteRenderers.Length; i++) {
                _spriteColors[i] = _spriteRenderers[i].color;
            }

            _texts = GetComponentsInChildren<TextMeshPro>(true);
            _textColors = new Color[_texts.Length];
            for (int i = 0; i < _texts.Length; i++) {
                _textColors[i] = _texts[i].color;
            }
        }

        protected virtual void OnEnable() {
            ResetFade();
            Init();
            currentTime = timeLimit;
            isPlaying = true;
        }

        protected virtual void Update() {
            if (!isPlaying) return;

            if (player == null || player.HealthCompo.IsDead || _interactable == null
                || !_interactable.gameObject.activeInHierarchy
                || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) {
                StopGame();
                return;
            }

            if (timeLimit <= 0f) return;

            currentTime -= Time.deltaTime;
            if (currentTime > 0) return;

            currentTime = 0;
            GameManager.Instance?.Notify("채집 시간이 끝났어요. E로 다시 도전할 수 있어요.");
            StopGame();
        }

        protected virtual void Init() {
            prefab = data.prefab;
            gameName = data.gameName;
            description = data.description;
            minigameType = data.minigameType;
            timeLimit = data.timeLimit;
        }

        public void StartGame(MiniGameDataSO data, Player.PlayerInventory inventory,
            Item.AbstractInteractable interactable) {
            this.data = data;
            _inventory = inventory;
            _interactable = interactable;
            gameObject.SetActive(true);
        }

        protected bool CompleteGame() {
            if (!isPlaying || _interactable == null || _inventory == null) return false;
            isPlaying = false;
            bool isCollected = _interactable.Collect(_inventory);
            if (isCollected) player.SkillLevelCompo.LevelUp(_interactable.ItemData);
            return isCollected;
        }

        public virtual void StopGame() {
            isPlaying = false;
            MinigameManager.Instance?.RestoreCamera();
            if (_fadeSequence != null && _fadeSequence.IsActive()) return;

            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;
            _fadeSequence = DOTween.Sequence().SetUpdate(true);
            _fadeSequence.Append(_canvasGroup.DOFade(0f, fadeOutDuration));

            foreach (SpriteRenderer spriteRenderer in _spriteRenderers) {
                _fadeSequence.Join(spriteRenderer.DOFade(0f, fadeOutDuration));
            }

            foreach (TextMeshPro text in _texts) {
                _fadeSequence.Join(text.DOFade(0f, fadeOutDuration));
            }

            _fadeSequence.OnComplete(() => {
                _fadeSequence = null;
                OnFadeOutComplete();
            });
        }

        protected virtual void OnFadeOutComplete() {
            gameObject.SetActive(false);
        }

        protected virtual void OnDisable() {
            isPlaying = false;
            MinigameManager.Instance?.RestoreCamera();
            _fadeSequence?.Kill();
            _fadeSequence = null;
            data = null;
            _inventory = null;
            _interactable = null;
        }

        private void ResetFade() {
            _fadeSequence?.Kill();
            _fadeSequence = null;
            _canvasGroup.alpha = 1f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;

            for (int i = 0; i < _spriteRenderers.Length; i++) {
                _spriteRenderers[i].color = _spriteColors[i];
            }

            for (int i = 0; i < _texts.Length; i++) {
                _texts[i].color = _textColors[i];
            }
        }
    }
}
