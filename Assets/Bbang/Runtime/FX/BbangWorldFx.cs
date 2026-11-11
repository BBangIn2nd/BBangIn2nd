using System.Collections.Generic;
using Bbang.UI;
using TMPro;
using UnityEngine;

namespace Bbang.FX {
    /// <summary>월드 연출: 먼지 · 수집 폭죽 · 떠오르는 글자. 오브젝트는 풀링해서 재사용합니다.</summary>
    public sealed class BbangWorldFx : MonoBehaviour {
        private sealed class Puff {
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Age, Life, Size;
            public Color Color;
        }

        private sealed class Floater {
            public TextMeshPro Text;
            public float Age;
            public Vector3 Start;
        }

        private static BbangWorldFx _instance;
        private readonly List<Puff> _puffs = new();
        private readonly Stack<SpriteRenderer> _freePuffs = new();
        private readonly List<Floater> _floaters = new();

        private static BbangWorldFx Instance {
            get {
                if (_instance != null) return _instance;
                _instance = new GameObject("Bbang World Fx").AddComponent<BbangWorldFx>();
                return _instance;
            }
        }

        private void OnDestroy() { if (_instance == this) _instance = null; }

        public static void Dust(Vector3 position, float size = .28f) =>
            Instance.Spawn(position, new Vector3(Random.Range(-.4f, .4f), Random.Range(.15f, .4f), 0f), size, .45f,
                new Color(.92f, .9f, .85f, .55f));

        public static void Burst(Vector3 position, int count = 8, float size = .22f) {
            for (int i = 0; i < count; i++) {
                float a = i / (float)count * Mathf.PI * 2f + Random.value * .4f;
                var v = new Vector3(Mathf.Cos(a) * 1.8f, Mathf.Sin(a) * 1.1f + 1f, 0f) * Random.Range(.6f, 1.1f);
                Instance.Spawn(position, v, size * Random.Range(.7f, 1.2f), .55f, new Color(.97f, .96f, .92f, .95f));
            }
        }

        public static void FloatText(Vector3 position, string text, bool accent = false) {
            var self = Instance;
            var go = new GameObject("Float " + text);
            go.transform.SetParent(self.transform, false);
            go.transform.position = position;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = BbangTheme.Bold;
            tmp.text = text;
            tmp.fontSize = 3.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = accent ? BbangTheme.Stamp : BbangTheme.Paper;
            tmp.outlineColor = BbangTheme.Ink;
            tmp.outlineWidth = .28f;
            tmp.rectTransform.sizeDelta = new Vector2(8f, 1f);
            tmp.GetComponent<MeshRenderer>().sortingOrder = 4100;
            self._floaters.Add(new Floater { Text = tmp, Start = position });
        }

        private void Spawn(Vector3 position, Vector3 velocity, float size, float life, Color color) {
            SpriteRenderer renderer = _freePuffs.Count > 0 ? _freePuffs.Pop() : null;
            if (renderer == null) {
                renderer = new GameObject("Puff").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(transform, false);
                renderer.sprite = BbangTheme.SoftCircle;
                renderer.sortingOrder = 3950;
            }
            renderer.gameObject.SetActive(true);
            renderer.transform.position = position;
            _puffs.Add(new Puff { Renderer = renderer, Velocity = velocity, Life = life, Size = size, Color = color });
        }

        private void Update() {
            float dt = Time.deltaTime;
            for (int i = _puffs.Count - 1; i >= 0; i--) {
                var p = _puffs[i];
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f) {
                    p.Renderer.gameObject.SetActive(false);
                    _freePuffs.Push(p.Renderer);
                    _puffs.RemoveAt(i);
                    continue;
                }
                p.Velocity *= 1f - dt * 3.5f;
                p.Renderer.transform.position += p.Velocity * dt;
                float s = p.Size * (1f + t * .8f) / .64f;
                p.Renderer.transform.localScale = new Vector3(s, s, 1f);
                p.Renderer.color = new Color(p.Color.r, p.Color.g, p.Color.b, p.Color.a * (1f - t));
            }
            for (int i = _floaters.Count - 1; i >= 0; i--) {
                var f = _floaters[i];
                f.Age += dt;
                if (f.Text == null || f.Age > 1.2f) {
                    if (f.Text != null) Destroy(f.Text.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }
                float t = f.Age / 1.2f;
                float pop = t < .15f ? Mathf.Lerp(.6f, 1.15f, t / .15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - .15f) / .2f));
                f.Text.transform.position = f.Start + new Vector3(0f, .9f + Mathf.Sqrt(t) * .9f, 0f);
                f.Text.transform.localScale = Vector3.one * pop;
                f.Text.alpha = t > .7f ? 1f - (t - .7f) / .3f : 1f;
            }
        }
    }
}
