using Bbang.World;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Bbang.FX {
    /// <summary>
    /// 9차: 낮에 짐승 · 그림자에게 맞았을 때 "맞았다"는 느낌을 조금 더(과하지 않게).
    /// - 캐릭터 그림이 0.5초 동안 어둡게 깜빡(4번)
    /// - 아주 짧은 멈칫(0.06초) + 작은 화면 흔들림(설정의 "화면 흔들림"을 따름)
    /// - 화면 가장자리가 잠깐 어두워짐(GameFlowHUD.HurtFlash)
    /// 체력이 줄어든 순간(PlayerHealth.OnHealthChanged)을 보고 움직이므로, 때리는 쪽 코드는 건드리지 않습니다.
    /// </summary>
    public sealed class BbangHurtFlash : MonoBehaviour {
        private const float BlinkTime = .5f;
        private PlayerHealth _health;
        private SpriteRenderer _body;
        private int _last = -1;
        private float _hurtAt = -99f;
        private bool _tinted;

        public void Init(SpriteRenderer body) {
            _body = body;
            if (_health == null) {
                _health = GetComponent<PlayerHealth>();
                if (_health != null) _health.OnHealthChanged += OnHealthChanged;
            }
            _last = _health != null ? _health.CurrentHealth : -1;
        }

        private void OnDestroy() {
            if (_health != null) _health.OnHealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(int current, int max) {
            bool hurt = _last >= 0 && current < _last;
            _last = current;
            if (!hurt || !isActiveAndEnabled) return;
            _hurtAt = Time.unscaledTime;
            BbangHitStop.Trigger(.06f);
            BbangCameraShake.Kick(.12f);
            GameFlowHUD.Instance?.HurtFlash();
        }

        private void LateUpdate() {
            if (_body == null) return;
            float t = Time.unscaledTime - _hurtAt;
            if (t < BlinkTime) {
                // 0.0625초마다 어둡게/원래대로를 번갈아(흑백 화면에서도 잘 보이게 먹색 쪽으로).
                bool dark = ((int)(t / .0625f)) % 2 == 0;
                _body.color = dark ? new Color(.3f, .3f, .3f, 1f) : Color.white;
                _tinted = true;
            }
            else if (_tinted) {
                _body.color = Color.white;
                _tinted = false;
            }
        }

        private void OnDisable() {
            if (_body != null && _tinted) { _body.color = Color.white; _tinted = false; }
        }
    }
}
