using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_CustomerManager : MonoBehaviour
    {
        [SerializeField] private InsikEnemyManagement enemyManagement;
        [SerializeField] private MakeFood makeFood;
        
        private List<MenuSO> _menuList = new();

        [Header("진상 손님")]
        [SerializeField, Range(0f, 1f)] private float troublemakerChance = 0.25f;
        [SerializeField, Min(0.01f)] private float impactDuration = 0.4f;
        [SerializeField, Min(0f)] private float impactStrength = 0.65f;
        [SerializeField, Range(0f, 1f)] private float impactVolume = 0.35f;
        [Tooltip("비워 두면 기본 쿵 소리를 사용합니다.")]
        [SerializeField] private AudioClip impactSound;

        private const int ImpactChannel = 1 << 15;
        private readonly HashSet<N_CustomerInteract> _customers = new();
        private readonly List<CinemachineImpulseListener> _impactListeners = new();
        private CinemachineImpulseDefinition _impact;
        private AudioSource _impactAudio;
        private AudioClip _defaultImpactSound;

        private void Start()
        {
            foreach (var menu in makeFood.allMenus)
            {
                _menuList.Add(menu);
            }
            
            SetupImpact();

            // NightScene의 대기 손님들은 매니저의 자식이 아니라 Enemys 목록에 있습니다.
            foreach (GameObject customer in enemyManagement.Enemys)
                if (customer != null) RegisterCustomer(customer.GetComponent<N_CustomerInteract>());
        }

        public void RegisterCustomer(N_CustomerInteract customer)
        {
            if (customer == null || !_customers.Add(customer)) return;

            customer.SetMenu(GetMenu());
            customer.SetTroublemaker(Random.value < troublemakerChance);
            customer.OnChecked += OnHandleCheck;
            customer.OnTroublemakerImpact += PlayImpact;
        }

        private void OnHandleCheck(N_CustomerInteract customer)
        {
            UnregisterCustomer(customer);
            enemyManagement.SetEnemy();
        }

        private void UnregisterCustomer(N_CustomerInteract customer)
        {
            customer.OnChecked -= OnHandleCheck;
            customer.OnTroublemakerImpact -= PlayImpact;
            _customers.Remove(customer);
        }

        private void SetupImpact()
        {
            _impact = new CinemachineImpulseDefinition
            {
                ImpulseChannel = ImpactChannel,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump
            };

            // 카메라 Transform을 직접 움직이지 않아 Cinemachine의 추적과 충돌하지 않습니다.
            foreach (var camera in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            {
                if (camera.gameObject.scene != gameObject.scene) continue;
                var listener = camera.gameObject.AddComponent<CinemachineImpulseListener>();
                listener.ChannelMask = ImpactChannel;
                listener.Gain = 1f;
                listener.UseCameraSpace = true;
                listener.ApplyAfter = CinemachineCore.Stage.Noise;
                listener.ReactionSettings = default;
                _impactListeners.Add(listener);
            }

            _impactAudio = gameObject.AddComponent<AudioSource>();
            _impactAudio.playOnAwake = false;
            _impactAudio.spatialBlend = 0f;
        }

        private void PlayImpact()
        {
            _impact.ImpulseDuration = Mathf.Max(0.01f, impactDuration);
            _impact.CreateEvent(transform.position, Vector3.down * impactStrength);

            if (impactVolume <= 0f) return;
            if (impactSound == null && _defaultImpactSound == null)
                _defaultImpactSound = CreateDefaultImpactSound();
            _impactAudio.PlayOneShot(impactSound != null ? impactSound : _defaultImpactSound, impactVolume);
        }

        private static AudioClip CreateDefaultImpactSound()
        {
            const int sampleRate = 22050;
            var samples = new float[sampleRate / 4];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                phase += 2f * Mathf.PI * Mathf.Lerp(110f, 45f, t * 4f) / sampleRate;
                float envelope = Mathf.Min(t / 0.004f, 1f) * Mathf.Exp(-22f * t) * (1f - t * 4f);
                samples[i] = Mathf.Sin(phase) * envelope;
            }

            var clip = AudioClip.Create("Customer impact", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (N_CustomerInteract customer in _customers)
            {
                if (customer == null) continue;
                customer.OnChecked -= OnHandleCheck;
                customer.OnTroublemakerImpact -= PlayImpact;
            }
            foreach (var listener in _impactListeners)
                if (listener != null) Destroy(listener);
            if (_impactAudio != null) Destroy(_impactAudio);
            if (_defaultImpactSound != null) Destroy(_defaultImpactSound);
        }

        public MenuSO GetMenu() => _menuList[Random.Range(0, _menuList.Count)];
    }
}
