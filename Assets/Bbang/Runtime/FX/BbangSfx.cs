using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bbang.FX {
    /// <summary>
    /// 외부 음원 없이 코드로 합성하는 효과음 · 환경음. 모든 소리는 여기서 한 번만 만들어 재사용합니다.
    /// </summary>
    public sealed class BbangSfx : MonoBehaviour {
        private const int Rate = 44100;
        private static BbangSfx _instance;
        private static readonly Dictionary<string, AudioClip> Clips = new();
        private readonly List<AudioSource> _voices = new();
        private AudioSource _ambience;
        private float _ambienceTarget;
        private int _next;
        public static float Volume = .7f;
        /// <summary>바람 · 숲 소리 같은 배경 소리 크기(설정 창).</summary>
        public static float AmbienceVolume = .7f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; Clips.Clear(); }

        private static BbangSfx Instance {
            get {
                if (_instance != null) return _instance;
                var go = new GameObject("Bbang Sfx");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<BbangSfx>();
                return _instance;
            }
        }

        private void Awake() {
            for (int i = 0; i < 8; i++) {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _voices.Add(source);
            }
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true;
            _ambience.playOnAwake = false;
            _ambience.volume = 0f;
        }

        private void Update() {
            if (_ambience == null) return;
            _ambience.volume = Mathf.MoveTowards(_ambience.volume, _ambienceTarget * AmbienceVolume, Time.unscaledDeltaTime * .25f);
            if (_ambience.volume <= 0f && _ambienceTarget <= 0f && _ambience.isPlaying) _ambience.Stop();
        }

        public static void Play(string name, float volume = 1f, float pitch = 1f) {
            if (Volume <= 0f) return;
            var clip = Get(name);
            if (clip == null) return;
            var self = Instance;
            var voice = self._voices[self._next];
            self._next = (self._next + 1) % self._voices.Count;
            voice.pitch = pitch * UnityEngine.Random.Range(.97f, 1.03f);
            voice.PlayOneShot(clip, volume * Volume);
        }

        /// <summary>환경음: "wind"(낮 들판), "night"(밤), null이면 서서히 끔.</summary>
        public static void Ambience(string name, float volume = .35f) {
            var self = Instance;
            if (string.IsNullOrEmpty(name)) { self._ambienceTarget = 0f; return; }
            var clip = Get(name);
            if (self._ambience.clip != clip) {
                self._ambience.clip = clip;
                self._ambience.Play();
            }
            else if (!self._ambience.isPlaying) self._ambience.Play();
            self._ambienceTarget = volume;
        }

        private static AudioClip Get(string name) {
            if (Clips.TryGetValue(name, out var clip) && clip != null) return clip;
            float[] data = name switch {
                "click" => Tone(.045f, t => Sine(t, 1250f) * Env(t, .002f, .04f) * .5f),
                "hover" => Tone(.03f, t => Sine(t, 1850f) * Env(t, .001f, .025f) * .25f),
                "pop" => Tone(.12f, t => Sine(t, Mathf.Lerp(520f, 980f, t / .12f)) * Env(t, .004f, .11f) * .6f),
                "coin" => Tone(.26f, t => (t < .07f ? Square(t, 1568f) : Square(t, 2093f)) * Env(t < .07f ? t : t - .07f, .002f, .16f) * .22f),
                "success" => Tone(.42f, t => {
                    float step = Mathf.Floor(t / .09f);
                    float f = step < 1 ? 523.25f : step < 2 ? 659.25f : step < 3 ? 783.99f : 1046.5f;
                    return Triangle(t, f) * Env(t - step * .09f, .003f, .2f) * .45f;
                }),
                "discover" => Tone(.6f, t => {
                    float step = Mathf.Floor(t / .11f);
                    float[] notes = { 587.33f, 739.99f, 880f, 1174.66f, 1174.66f };
                    return (Triangle(t, notes[Mathf.Min(4, (int)step)]) * .5f + Sine(t, notes[Mathf.Min(4, (int)step)] * 2f) * .15f)
                        * Env(t - step * .11f, .003f, .3f) * .5f;
                }),
                "fail" => Tone(.32f, t => Square(t, Mathf.Lerp(230f, 120f, t / .32f)) * Env(t, .005f, .3f) * .2f),
                "hit" => Tone(.09f, t => (Sine(t, 1320f) + Sine(t, 1980f) * .4f) * Env(t, .001f, .08f) * .45f),
                "miss" => Tone(.14f, t => Noise() * Env(t, .001f, .12f) * .35f + Square(t, 160f) * Env(t, .001f, .1f) * .15f),
                "tick" => Tone(.03f, t => Sine(t, 2400f) * Env(t, .001f, .02f) * .3f),
                "page" => Tone(.18f, t => Noise() * Env(t, .01f, .16f) * Band(t) * .4f),
                "stamp" => Tone(.28f, t => (Sine(t, Mathf.Lerp(140f, 60f, t / .28f)) * .9f + Noise() * .4f) * Env(t, .002f, .22f) * .8f),
                "whoosh" => Tone(.5f, t => Noise() * Mathf.Sin(Mathf.PI * t / .5f) * .28f),
                "step" => Tone(.06f, t => Noise() * Env(t, .002f, .05f) * .12f),
                "mash" => Tone(.06f, t => Sine(t, Mathf.Lerp(700f, 420f, t / .06f)) * Env(t, .001f, .05f) * .4f),
                "warn" => Tone(.5f, t => Triangle(t, t < .25f ? 440f : 330f) * Env(t % .25f, .005f, .22f) * .35f),
                // 밤 식당
                "bell" => Tone(1.1f, t => (Sine(t, 1318.5f) * Env(t, .002f, .7f) + Sine(t, 1760f) * Env(t - .16f, .002f, .8f) * .8f
                    + Sine(t, 3520f) * Env(t, .001f, .2f) * .15f) * .32f),
                "ding" => Tone(.9f, t => (Sine(t, 2093f) + Sine(t, 4186f) * .25f) * Env(t, .001f, .6f) * .32f),
                "sizzle" => Tone(.7f, t => Noise() * (.55f + .45f * Mathf.Sin(t * 90f)) * Env(t, .03f, .55f) * .22f),
                "pour" => Tone(.5f, t => Noise() * Sine(t, 6f + t * 30f) * Env(t, .02f, .4f) * .25f + Sine(t, Mathf.Lerp(380f, 620f, t / .5f)) * .05f * Env(t, .02f, .4f)),
                "chop" => Tone(.08f, t => (Noise() * .6f + Sine(t, 240f)) * Env(t, .001f, .06f) * .45f),
                "serve" => Tone(.35f, t => (Sine(t, 2637f) * Env(t, .001f, .22f) + Sine(t, 3136f) * Env(t - .07f, .001f, .25f)) * .28f),
                // 가방이 가득: 둔탁한 두 번 "퉁퉁" + 지퍼가 걸리는 소리
                "bagfull" => Tone(.42f, t => (Sine(t, Mathf.Lerp(180f, 120f, t / .42f)) * (Env(t, .002f, .09f) + Env(t - .13f, .002f, .1f))
                    + Square(t, 90f) * .25f * (Env(t, .002f, .06f) + Env(t - .13f, .002f, .07f))
                    + Noise() * .35f * (t > .26f ? Env(t - .26f, .002f, .1f) * Band(t * 3f) : 0f)) * .75f),
                // 16차 노름판: 사발 속에서 주사위 구르는 소리 · 바닥에 탁 내려놓는 소리
                "rattle" => Tone(.9f, t => {
                    float k = Mathf.Repeat(t * 15f + Mathf.Sin(t * 21f) * .7f, 1f);
                    return (Noise() * .55f + Sine(t, 1700f + 500f * Mathf.Sin(t * 13f)) * .45f) * Mathf.Exp(-k * 16f) * Mathf.Clamp01((.9f - t) * 5f) * .4f;
                }),
                "clack" => Tone(.26f, t => ((Sine(t, 1900f) + Noise() * .5f) * (Env(t, .001f, .035f) + Env(t - .07f, .001f, .03f) * .8f)
                    + Sine(t, Mathf.Lerp(150f, 80f, t / .26f)) * Env(t, .002f, .2f) * .6f) * .5f),
                // 밤 짐승의 으르렁
                "growl" => Tone(.55f, t => (Noise() * .6f + Square(t, 70f + Mathf.Sin(t * 40f) * 12f) * .5f)
                    * (.5f + .5f * Mathf.Sin(t * 55f)) * Env(t, .04f, .45f) * .45f),
                // 14차 난동꾼: 배트 "딱!"(나무 소리) · 접시 깨짐 · 주먹에 맞는 둔탁한 소리
                "bat" => Tone(.32f, t => (Noise() * Env(t, .0005f, .025f) * .9f + Sine(t, 1750f) * Env(t, .001f, .045f) * .55f
                    + Sine(t, 980f) * Env(t, .001f, .07f) * .35f + Sine(t, Mathf.Lerp(210f, 90f, t / .32f)) * Env(t, .001f, .18f) * .7f) * .6f),
                "crash" => Tone(.5f, t => (Noise() * Env(t, .001f, .28f) * .45f
                    + (Sine(t, 3150f) + Sine(t, 4410f) * .7f) * (Env(t, .001f, .07f) + Env(t - .06f, .001f, .09f) * .7f + Env(t - .15f, .001f, .07f) * .45f) * .22f) * .7f),
                "thud" => Tone(.24f, t => (Sine(t, Mathf.Lerp(150f, 65f, t / .24f)) + Noise() * .35f) * Env(t, .001f, .16f) * .8f),
                // 택시 경적
                "horn" => Tone(.5f, t => (Square(t, 392f) * .5f + Square(t, 494f) * .5f) * (t < .18f ? Env(t, .005f, .5f) : Env(t - .24f, .005f, .3f)) * .18f),
                // 이야기 쪽지(부드러운 종)
                "story" => Tone(.8f, t => (Sine(t, 880f) * Env(t, .004f, .5f) + Sine(t, 1320f) * Env(t - .12f, .004f, .45f) * .6f) * .3f),
                "type" => Tone(.03f, t => Sine(t, 1600f) * Env(t, .001f, .02f) * .12f),
                "wind" => Loop(6f, WindSample),
                "night" => Loop(6f, NightSample),
                _ => null
            };
            if (data == null) return null;
            clip = AudioClip.Create("Bbang " + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            Clips[name] = clip;
            return clip;
        }

        private static readonly System.Random Rng = new(1234);
        private static float Noise() => (float)Rng.NextDouble() * 2f - 1f;
        private static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        private static float Square(float t, float f) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));
        private static float Triangle(float t, float f) { float p = t * f % 1f; return 4f * Mathf.Abs(p - .5f) - 1f; }
        private static float Env(float t, float attack, float release) {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / Mathf.Max(.001f, release) * 3f);
        }
        private static float Band(float t) => .6f + .4f * Mathf.Sin(t * 180f);

        private static float[] Tone(float seconds, Func<float, float> sample) {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            return data;
        }

        private static float _lp1, _lp2;
        private static float WindSample(float t) {
            // 저역 통과한 잡음을 천천히 흔들어 바람 소리를 만듭니다. 새소리를 가끔 섞습니다.
            float n = Noise();
            _lp1 += (n - _lp1) * .02f;
            _lp2 += (_lp1 - _lp2) * .05f;
            float gust = .55f + .45f * Mathf.Sin(t * .9f) * Mathf.Sin(t * .37f + 1f);
            float bird = 0f;
            float local = t % 3f;
            if (t > 1f && local > 1.9f && local < 2.05f) bird = Sine(t, 2800f + 900f * Mathf.Sin(local * 60f)) * .06f;
            return _lp2 * 2.2f * gust + bird;
        }

        private static float NightSample(float t) {
            float n = Noise();
            _lp1 += (n - _lp1) * .01f;
            float cricket = (t * 4.5f % 1f) < .12f ? Sine(t, 4200f) * .04f * (0.5f + .5f * Mathf.Sin(t * 90f)) : 0f;
            return _lp1 * 1.5f + cricket;
        }

        private static float[] Loop(float seconds, Func<float, float> sample) {
            var data = Tone(seconds, sample);
            // 이음새가 튀지 않도록 앞뒤를 교차 페이드합니다.
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++) {
                float k = i / (float)fade;
                data[i] = data[i] * k + data[data.Length - fade + i] * (1f - k);
            }
            Array.Resize(ref data, data.Length - fade);
            return data;
        }
    }
}
