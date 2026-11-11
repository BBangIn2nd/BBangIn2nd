using System.Collections.Generic;
using Bbang.FX;
using UnityEngine;

namespace Bbang.World {
    /// <summary>화산 지대 증기 구멍. 회색 김이 천천히 올라가다 흩어지고, 가끔 한꺼번에 뿜어 올립니다.</summary>
    public sealed class BbangSteam : MonoBehaviour {
        private sealed class Puff {
            public SpriteRenderer Renderer;
            public float Age, Life, Drift, Size;
        }

        private readonly List<Puff> _puffs = new();
        private float _next, _burst;
        private float _seed;

        private void Start() {
            _seed = transform.position.x * 1.37f + transform.position.y * .71f;
            _next = Mathf.Repeat(_seed, 1f) * .6f;
            _burst = 3f + Mathf.Repeat(_seed * 3.1f, 1f) * 5f;
        }

        private void Update() {
            float dt = Time.deltaTime;
            _next -= dt;
            _burst -= dt;
            if (_next <= 0f) {
                Emit(1f);
                _next = .35f + Random.value * .35f;
            }
            if (_burst <= 0f) {
                for (int i = 0; i < 5; i++) Emit(1.4f);
                _burst = 5f + Random.value * 6f;
            }
            for (int i = _puffs.Count - 1; i >= 0; i--) {
                var p = _puffs[i];
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f || p.Renderer == null) {
                    if (p.Renderer != null) Destroy(p.Renderer.gameObject);
                    _puffs.RemoveAt(i);
                    continue;
                }
                var tr = p.Renderer.transform;
                tr.localPosition += new Vector3(p.Drift * dt, (.7f - t * .35f) * dt / Mathf.Max(.01f, transform.lossyScale.y), 0f);
                float s = p.Size * (.4f + t * 1.1f) / Mathf.Max(.01f, transform.lossyScale.x);
                tr.localScale = new Vector3(s, s * .85f, 1f);
                float a = Mathf.Sin(t * Mathf.PI) * .42f;
                p.Renderer.color = new Color(.86f, .84f, .8f, a);
            }
        }

        private void Emit(float strength) {
            if (_puffs.Count > 24) return;
            var go = new GameObject("Steam");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3((Random.value - .5f) * .1f, .08f, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = BbangPixelArt.Glow;
            r.sortingOrder = 30;
            r.color = new Color(1f, 1f, 1f, 0f);
            _puffs.Add(new Puff {
                Renderer = r,
                Life = (1.6f + Random.value * .8f) * strength,
                Drift = (Random.value - .5f) * .25f,
                Size = (.35f + Random.value * .2f) * strength
            });
        }
    }
}
