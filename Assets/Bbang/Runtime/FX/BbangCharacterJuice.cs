using UnityEngine;

namespace Bbang.FX {
    /// <summary>
    /// 한 장짜리 캐릭터 그림에 생동감을 줍니다: 걸을 때 통통 튀는 걸음 · 찌그러짐 · 좌우 뒤집기 · 발밑 그림자 · 달리기 먼지.
    /// </summary>
    public sealed class BbangCharacterJuice : MonoBehaviour {
        private bool _isPlayer;
        private SpriteRenderer _sprite;
        private Transform _visual;
        private Vector3 _baseLocal, _baseScale;
        private Vector3 _last;
        private float _speed, _phase, _dustAt, _stepAt;
        private SpriteRenderer _shadow;
        private float _shadowWidth = .8f;
        private bool _ready;
        public float Speed => _speed;
        /// <summary>그림만 위로 띄우는 높이(앉기 등). 정렬 기준점은 그대로입니다.</summary>
        public float Lift { get; set; }
        /// <summary>그림만 옆으로 흔드는 양(웅크림 · 떨림 연출). 월드 단위.</summary>
        public Vector2 Offset { get; set; }
        /// <summary>그림자 크기 배율.</summary>
        public float ShadowScale { get; set; } = 1f;
        /// <summary>걷기 통통 튐 · 찌그러짐 배율(걷기 프레임이 따로 있는 캐릭터는 작게).</summary>
        public float BobScale { get; set; } = 1f;
        /// <summary>
        /// 실제 달리기 여부를 아는 쪽(플레이어 이동 · 요리사)이 알려 줍니다. 속도로만 짐작하면
        /// 걷는 속도가 빠른 캐릭터는 걸어도 "달린다"로 잘못 판단됩니다(돼지가 걸어도 놀라던 문제).
        /// </summary>
        public System.Func<bool> RunningOverride;
        public bool IsRunning => RunningOverride != null ? RunningOverride() && _speed > .25f : _speed > 3.9f;

        public void Configure(bool isPlayer) => _isPlayer = isPlayer;

        private Vector2 _lunge;
        /// <summary>공격할 때 그림만 앞으로 살짝 내밀었다가 돌아옵니다(월드 단위).</summary>
        public void Lunge(Vector2 offset) => _lunge = offset;

        private void Start() => Setup();

        private void Setup() {
            if (_ready) return;
            float best = 0f;
            foreach (var candidate in GetComponentsInChildren<SpriteRenderer>(true)) {
                string n = candidate.name;
                if (n.Contains("Minimap") || n.Contains("AttackRange") || n.Contains("Weapon") || n == "Shadow") continue;
                if (candidate.sprite == null) continue;
                float area = candidate.bounds.size.x * candidate.bounds.size.y;
                if (area > best) { best = area; _sprite = candidate; }
            }
            if (_sprite == null) return;
            _visual = _sprite.transform;
            _baseLocal = _visual.localPosition;
            _baseScale = _visual.localScale;
            _shadowWidth = Mathf.Clamp(_sprite.bounds.size.x * .75f, .45f, 1.6f);
            var shadowGo = new GameObject(name + " Shadow");
            if (gameObject.scene.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shadowGo, gameObject.scene);
            _shadow = shadowGo.AddComponent<SpriteRenderer>();
            _shadow.sprite = BbangPixelArt.Shadow;
            _shadow.sortingOrder = -60;
            _last = transform.position;
            _ready = true;
        }

        private void OnEnable() {
            _last = transform.position;
            if (_shadow != null) _shadow.gameObject.SetActive(true);
        }

        private void OnDisable() {
            if (_shadow != null) _shadow.gameObject.SetActive(false);
            if (_visual != null) {
                _visual.localPosition = _baseLocal;
                _visual.localScale = _baseScale;
            }
        }

        private void OnDestroy() {
            if (_shadow != null) Destroy(_shadow.gameObject);
        }

        private void LateUpdate() {
            if (!_ready) { Setup(); if (!_ready) return; }
            float dt = Mathf.Max(Time.deltaTime, .0001f);
            Vector3 pos = transform.position;
            Vector3 delta = pos - _last;
            _last = pos;
            float instant = Time.deltaTime > 0f ? ((Vector2)delta).magnitude / dt : 0f;
            _speed = Mathf.Lerp(_speed, Mathf.Min(instant, 12f), 1f - Mathf.Exp(-dt * 14f));
            bool moving = _speed > .25f && Time.deltaTime > 0f;
            float bob, squash;
            if (moving) {
                _phase += dt * (IsRunning ? 17f : 12f);
                bob = Mathf.Abs(Mathf.Sin(_phase)) * (IsRunning ? .085f : .06f) * BobScale;
                squash = Mathf.Sin(_phase * 2f) * .04f * BobScale;
            }
            else {
                _phase += dt * 2.4f;
                bob = 0f;
                squash = Mathf.Sin(_phase) * .018f;
            }
            float sy = Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.y)), sx = Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x));
            _lunge = Vector2.MoveTowards(_lunge, Vector2.zero, dt * 1.2f);
            _visual.localPosition = _baseLocal + new Vector3((Offset.x + _lunge.x) / sx, (bob + Lift + Offset.y + _lunge.y) / sy, 0f);
            _visual.localScale = new Vector3(_baseScale.x * (1f + squash), _baseScale.y * (1f - squash), _baseScale.z);
            if (_isPlayer && _sprite != null && Mathf.Abs(delta.x) > .0005f) _sprite.flipX = delta.x < 0f;
            if (_shadow != null) {
                _shadow.transform.position = pos + new Vector3(0f, .02f, 0f);
                float s = _shadowWidth * ShadowScale * (1f - bob * 1.4f);
                _shadow.transform.localScale = new Vector3(s, s, 1f);
            }
            if (_isPlayer && moving) {
                if (IsRunning && Time.time >= _dustAt) {
                    _dustAt = Time.time + .09f;
                    BbangWorldFx.Dust(pos + new Vector3(Random.Range(-.12f, .12f), .03f, 0f));
                }
                if (Time.time >= _stepAt) {
                    _stepAt = Time.time + (IsRunning ? .22f : .32f);
                    BbangSfx.Play("step", .6f, IsRunning ? 1.1f : .95f);
                }
            }
        }
    }
}
