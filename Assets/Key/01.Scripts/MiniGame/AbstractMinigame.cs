using UnityEngine;
using DG.Tweening;
using TMPro;

namespace Key._01.Scripts.MiniGame {
    public abstract class AbstractMinigame : MonoBehaviour {
        [SerializeField] protected MiniGameDataSO data;
        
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
        private Item.AbstractInteractable _interactable;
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
            if (data == null)
                throw new MissingReferenceException($"{name}: MiniGameDataSO가 연결되지 않았습니다.");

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

            currentTime -= Time.deltaTime;
            if (currentTime > 0) return;

            currentTime = 0;
            StopGame();
        }

        protected virtual void Init() {
            prefab = data.prefab;
            gameName = data.gameName;
            description = data.description;
            minigameType = data.minigameType;
            timeLimit = data.timeLimit;
        }

        public void StartGame(Player.PlayerInventory inventory, Item.AbstractInteractable interactable) {
            _inventory = inventory;
            _interactable = interactable;
            gameObject.SetActive(true);
        }

        protected bool CompleteGame() {
            isPlaying = false;
            bool isCollected = _interactable.Collect(_inventory, data.ownerItem);
            if (isCollected) player.SkillLevelCompo.LevelUp(data.ownerItem);
            return isCollected;
        }

        public virtual void StopGame() {
            isPlaying = false;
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
            _fadeSequence?.Kill();
            _fadeSequence = null;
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
