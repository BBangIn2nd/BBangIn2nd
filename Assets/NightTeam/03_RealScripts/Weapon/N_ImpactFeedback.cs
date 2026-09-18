using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine;
using NightTeam._03_RealScripts.Enemy;

namespace NightTeam._03_RealScripts.Weapon
{
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class N_ImpactFeedback : MonoBehaviour
    {
        private const int ImpactChannel = 1 << 15;
        private CinemachineImpulseSource _source;
        private AudioSource _audio;
        private AudioClip _thump;
        private Material _effectMaterial;
        private Tween _revealEcho;

        private void Awake()
        {
            _source = GetComponent<CinemachineImpulseSource>();
            _source.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = ImpactChannel,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Explosion,
                ImpulseDuration = 0.25f
            };
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
            foreach (var camera in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            {
                if (camera.gameObject.scene != gameObject.scene) continue;
                bool hasListener = false;
                foreach (var listener in camera.GetComponents<CinemachineImpulseListener>())
                    if (listener.ChannelMask == ImpactChannel) hasListener = true;
                if (hasListener) continue;
                var added = camera.gameObject.AddComponent<CinemachineImpulseListener>();
                added.ChannelMask = ImpactChannel;
                added.Gain = 1f;
                added.UseCameraSpace = true;
                added.ApplyAfter = CinemachineCore.Stage.Noise;
                added.ReactionSettings = default;
            }
        }

        public void Play(Vector3 position, float strength, float duration, float volume,
            AudioClip sound = null, bool showEffects = true, Vector3? direction = null,
            CinemachineImpulseDefinition.ImpulseShapes shape = CinemachineImpulseDefinition.ImpulseShapes.Explosion)
        {
            _source.ImpulseDefinition.ImpulseDuration = Mathf.Max(0.01f, duration);
            _source.ImpulseDefinition.ImpulseShape = shape;
            _source.GenerateImpulseAtPositionWithVelocity(position, (direction ?? Vector3.down).normalized * strength);
            if (volume > 0f)
            {
                if (sound == null && _thump == null) _thump = CreateThump();
                _audio.PlayOneShot(sound != null ? sound : _thump, volume);
            }
            if (showEffects) SpawnEffects(position, strength);
        }

        public void PlayReveal(TroublemakerKind kind, Vector3 position, float strength, float duration, float volume, AudioClip sound)
        {
            _revealEcho?.Kill();
            switch (kind)
            {
                case TroublemakerKind.Hammer:
                    Play(position, strength, duration * 1.2f, volume, sound, false,
                        Vector3.down, CinemachineImpulseDefinition.ImpulseShapes.Explosion);
                    break;
                case TroublemakerKind.Bat:
                    Play(position, strength * 0.8f, duration * 0.65f, volume, sound, false,
                        Vector3.right, CinemachineImpulseDefinition.ImpulseShapes.Bump);
                    break;
                case TroublemakerKind.ShellGame:
                    Play(position, strength * 0.35f, duration * 0.5f, volume, sound, false,
                        Vector3.down, CinemachineImpulseDefinition.ImpulseShapes.Bump);
                    break;
                default:
                    Play(position, strength * 0.65f, duration * 0.45f, volume, sound, false,
                        new Vector3(-1f, -0.4f, 0f), CinemachineImpulseDefinition.ImpulseShapes.Recoil);
                    _revealEcho = DOVirtual.DelayedCall(0.14f, () =>
                        Play(position, strength * 0.45f, duration * 0.55f, volume * 0.6f, sound, false,
                            new Vector3(1f, -0.4f, 0f), CinemachineImpulseDefinition.ImpulseShapes.Recoil)).SetLink(gameObject);
                    break;
            }
        }

        private void SpawnEffects(Vector3 position, float strength)
        {
            if (_effectMaterial == null)
                _effectMaterial = new Material(Shader.Find("Sprites/Default"));

            var ringObject = new GameObject("Hammer shockwave");
            ringObject.transform.position = position + Vector3.up * 0.08f;
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.sharedMaterial = _effectMaterial;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = 40;
            ring.widthMultiplier = 0.16f;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
            }
            ringObject.transform.localScale = Vector3.one * 0.15f;
            ringObject.transform.DOScale(2.2f + strength * 1.2f, 0.24f).SetEase(Ease.OutCubic).SetLink(ringObject);
            DOTween.To(() => 1f, alpha =>
            {
                // 흑백 후처리가 적용된 NightScene의 밝은 바닥에서도 보이는 충격선입니다.
                var color = new Color(0.18f, 0.12f, 0.045f, alpha);
                ring.startColor = ring.endColor = color;
                ring.widthMultiplier = 0.22f * alpha;
            }, 0f, 0.3f).SetLink(ringObject).OnComplete(() => Destroy(ringObject));

            var dustObject = new GameObject("Hammer impact sparks");
            dustObject.transform.position = position + Vector3.up * 0.2f;
            dustObject.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var dust = dustObject.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = dust.main;
            main.loop = false;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f + strength);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.15f, 0.1f, 0.05f), new Color(1f, 0.85f, 0.45f));
            main.gravityModifier = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            var emission = dust.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 65f;
            shape.radius = 0.4f;
            var fade = dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.gray, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = _effectMaterial;
            dust.Play();
            Destroy(dustObject, 1f);
        }

        private static AudioClip CreateThump()
        {
            const int rate = 22050;
            var samples = new float[rate / 3];
            var noise = new System.Random(73);
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(145f, 45f, Mathf.Clamp01(t * 7f)) / rate;
                float attack = Mathf.Min(1f, t / 0.002f);
                samples[i] = attack * (Mathf.Sin(phase) * Mathf.Exp(-19f * t) * 0.75f +
                    ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-100f * t) * 0.25f);
            }
            var clip = AudioClip.Create("Hammer thump", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            _revealEcho?.Kill();
            if (_thump != null) Destroy(_thump);
            if (_effectMaterial != null) Destroy(_effectMaterial, 1f);
        }

        private void OnDisable() => _revealEcho?.Kill();
    }
}
