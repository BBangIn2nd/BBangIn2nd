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

        private PlayerSkillLevel _skillLevel;

        private TextMeshProUGUI _currentText;
        private PlayerInputHandler _inputHandler;
        private Image[] _images;
        private Color[] _imageColors;
        private Sequence _fadeSequence;
        
        private bool _isCleared;
        private float _current;
        private bool _isStarted = false;        

        protected override void Awake() {
            base.Awake();

            _currentText = GetComponentInChildren<TextMeshProUGUI>(true);
            _inputHandler = player.GetComponent<PlayerInputHandler>();
            _images = GetComponentsInChildren<Image>(true);
            _imageColors = new Color[_images.Length];

            for (int i = 0; i < _images.Length; i++) {
                _imageColors[i] = _images[i].color;
            }
        }

        protected override void OnEnable() {
            base.OnEnable();

            _isCleared = false;
            _isStarted = false;
            for (int i = 0; i < _images.Length; i++) {
                _images[i].gameObject.SetActive(true);
                _images[i].color = _imageColors[i];
            }

            _currentText.text = current.ToString("000.00");
            _inputHandler.Space += OnSpaceKeyPressed;
        }
        
        protected override void Update() {
            base.Update();
            if (!isPlaying || _isCleared) return;

            current -= minusPerFrame * Time.deltaTime;

            if (_isStarted && current <= 0) {
                StopGame();
            }
            _currentText.text = current.ToString("000.00");
        }

        private void OnSpaceKeyPressed() {
            if (!isPlaying || _isCleared) return;
            if (!_isStarted) _isStarted = true;

            current += perClick;
            if (current >= max) {
                current = Mathf.Clamp(current, 0, max);
                _isCleared = CompleteGame();
                if (!_isCleared) {
                    StopGame();
                    return;
                }

                Debug.Log("Clear!");
                _currentText.text = "Clear!!!";
                FadeOut();
            }
            else {
                Debug.Log(_current);
            }
        }

        private void FadeOut() {
            _fadeSequence?.Kill();
            _fadeSequence = DOTween.Sequence();

            foreach (Image image in _images) {
                _fadeSequence.Join(image.DOFade(0, 0.7f));
            }

            _fadeSequence.OnComplete(StopGame);
        }

        protected override void OnDisable() {
            _fadeSequence?.Kill();
            _fadeSequence = null;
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
