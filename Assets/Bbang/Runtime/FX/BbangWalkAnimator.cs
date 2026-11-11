using UnityEngine;

namespace Bbang.FX {
    /// <summary>
    /// 걷기 그림 넘기기. 움직이는 동안에는 걷기 프레임(다리를 번갈아 내딛는 4장)을 속도에 맞춰 넘기고,
    /// 멈추면 원래 그림(대기 애니메이션)으로 돌아갑니다. 대기 그림을 그리는 Animator가 있어도 그 뒤(LateUpdate)에 덮어씁니다.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class BbangWalkAnimator : MonoBehaviour {
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private Sprite _idle;
        private Vector3 _last;
        private float _speed, _phase;
        private bool _overriding;
        /// <summary>한 걸음(프레임 둘)에 몇 월드 단위를 가는지. 작을수록 종종걸음.</summary>
        public float StrideLength = .95f;

        public static BbangWalkAnimator Attach(GameObject owner, SpriteRenderer renderer, string resourcePrefix, int count = 4) {
            if (owner == null || renderer == null) return null;
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) {
                frames[i] = Resources.Load<Sprite>(resourcePrefix + i);
                if (frames[i] == null) return null;
            }
            var walker = owner.GetComponent<BbangWalkAnimator>();
            if (walker == null) walker = owner.AddComponent<BbangWalkAnimator>();
            walker._renderer = renderer;
            walker._frames = frames;
            walker._last = owner.transform.position;
            return walker;
        }

        private void OnEnable() => _last = transform.position;

        private void OnDisable() {
            if (_overriding && _renderer != null && _idle != null) _renderer.sprite = _idle;
            _overriding = false;
        }

        private void LateUpdate() {
            if (_renderer == null || _frames == null || _frames.Length == 0) return;
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            float instant = dt > 0f ? ((Vector2)(pos - _last)).magnitude / dt : 0f;
            _last = pos;
            _speed = Mathf.Lerp(_speed, Mathf.Min(instant, 12f), 1f - Mathf.Exp(-Mathf.Max(dt, .0001f) * 16f));
            bool moving = _speed > .3f && dt > 0f;
            if (!moving) {
                if (_overriding) {
                    _overriding = false;
                    if (_idle != null) _renderer.sprite = _idle;
                    _phase = 0f;
                }
                return;
            }
            // 대기 그림(Animator가 이번 프레임에 넣은 그림)을 기억해 두었다가 멈출 때 돌려놓습니다.
            if (!_overriding || System.Array.IndexOf(_frames, _renderer.sprite) < 0) _idle = _renderer.sprite;
            _overriding = true;
            // 걸음 폭만큼 갈 때마다 두 프레임(한 걸음)씩 넘어갑니다: 빨리 걸으면 발도 빨리.
            _phase += _speed * dt / Mathf.Max(.1f, StrideLength) * 2f;
            int frame = Mathf.FloorToInt(_phase) % _frames.Length;
            if (frame < 0) frame += _frames.Length;
            _renderer.sprite = _frames[frame];
        }
    }
}
