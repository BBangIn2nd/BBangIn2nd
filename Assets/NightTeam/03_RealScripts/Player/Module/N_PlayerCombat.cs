using System.Linq;
using NightTeam._03_RealScripts.Enemy;
using NightTeam._03_RealScripts.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_PlayerCombat : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float hitInvulnerability = 0.65f;
        [SerializeField, Min(0.1f)] private float knockoutDuration = 2.5f;
        [SerializeField, Min(0f)] private float recoveryInvulnerability = 1.5f;
        private N_Player _player;
        private CharacterController _body;
        private N_ImpactFeedback _feedback;
        private Transform _healthBar;
        private RectTransform _healthFill;
        private TextMeshProUGUI _label;
        private Renderer[] _renderers;
        private MaterialPropertyBlock[] _originalColors;
        private Vector3 _knockback;
        private float _invulnerableUntil;
        private float _staggerUntil;
        private float _recoverAt;
        private float _flashUntil;
        private bool _flashing;

        public float MaxHealth => Mathf.Max(1f, maxHealth);
        public float CurrentHealth { get; private set; }
        public bool IsKnockedOut { get; private set; }
        public bool CanAct => isActiveAndEnabled && !IsKnockedOut && Time.time >= _staggerUntil;
        public bool IsInvulnerable => IsKnockedOut || Time.time < _invulnerableUntil;
        public Bounds BodyBounds => _body.bounds;

        private void Awake()
        {
            _player = GetComponent<N_Player>();
            _body = GetComponent<CharacterController>();
            CurrentHealth = MaxHealth;
            _renderers = GetComponentsInChildren<Renderer>()
                .Where(r => r.GetComponentInParent<IWeapon>() == null).ToArray();
            _originalColors = new MaterialPropertyBlock[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalColors[i] = new MaterialPropertyBlock();
                _renderers[i].GetPropertyBlock(_originalColors[i]);
            }
            _feedback = GetComponent<N_ImpactFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<N_ImpactFeedback>();
            CreateHealthBar();
        }

        public bool ReceiveHit(float damage, Vector3 attackerPosition, float force = 7f)
        {
            if (!isActiveAndEnabled || IsInvulnerable || damage <= 0f) return false;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            Vector3 away = Vector3.ProjectOnPlane(transform.position - attackerPosition, Vector3.up);
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            _knockback = away.normalized * Mathf.Max(0f, force);
            _invulnerableUntil = Time.time + hitInvulnerability;
            _staggerUntil = Time.time + 0.15f;
            Flash();
            _feedback.Play(BodyBounds.center, 0.5f, 0.16f, 0.45f, showEffects: false,
                direction: new Vector3(Mathf.Sign(away.x), -0.35f, 0f));
            if (CurrentHealth <= 0f)
            {
                IsKnockedOut = true;
                _recoverAt = Time.time + knockoutDuration;
                _player.GetModule<N_AttackHoldModule>()?.SelectEmptyHands();
            }
            RefreshHealthBar();
            return true;
        }

        private void Update()
        {
            // CharacterController가 벽 충돌을 처리하므로 밀려날 때 벽을 관통하지 않습니다.
            if (_body != null && _body.enabled && _knockback.sqrMagnitude > 0.001f)
            {
                _body.Move(_knockback * Time.deltaTime);
                _knockback *= Mathf.Exp(-9f * Time.deltaTime);
            }
            if (_flashing && Time.time >= _flashUntil) RestoreColors();
            if (!IsKnockedOut) return;
            if (Time.time >= _recoverAt)
            {
                IsKnockedOut = false;
                CurrentHealth = MaxHealth;
                _staggerUntil = 0f;
                _knockback = Vector3.zero;
                _invulnerableUntil = Time.time + recoveryInvulnerability;
            }
            RefreshHealthBar();
        }

        private void CreateHealthBar()
        {
            var root = new GameObject("Player health", typeof(RectTransform), typeof(Canvas));
            _healthBar = root.transform;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 110;
            ((RectTransform)_healthBar).sizeDelta = new Vector2(220f, 24f);
            _healthBar.localScale = Vector3.one * 0.012f;
            CreateImage("Background", _healthBar, new Color(0.04f, 0.04f, 0.04f, 0.95f));
            _healthFill = CreateImage("Health", _healthBar, new Color(0.3f, 0.9f, 0.5f));
            _healthFill.offsetMin = new Vector2(3f, 3f);
            _healthFill.offsetMax = new Vector2(-3f, -3f);
            var label = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(_healthBar, false);
            _label = label.GetComponent<TextMeshProUGUI>();
            var customer = FindFirstObjectByType<N_CustomerInteract>();
            _label.font = customer != null && customer.DialogueFont != null ? customer.DialogueFont : TMP_Settings.defaultFontAsset;
            _label.fontSize = 25f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = Color.black;
            _label.raycastTarget = false;
            _label.rectTransform.sizeDelta = new Vector2(240f, 40f);
            _label.rectTransform.anchoredPosition = new Vector2(0f, 32f);
            RefreshHealthBar();
        }

        private static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            obj.GetComponent<Image>().color = color;
            obj.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        private void RefreshHealthBar()
        {
            if (_healthFill == null) return;
            _healthFill.gameObject.SetActive(CurrentHealth > 0f);
            _healthFill.anchorMax = new Vector2(CurrentHealth / MaxHealth, 1f);
            _label.text = IsKnockedOut ? $"기절 {Mathf.Max(0f, _recoverAt - Time.time):0.0}초" : $"HP {CurrentHealth:0} / {MaxHealth:0}";
        }

        private void LateUpdate()
        {
            if (_healthBar == null || _body == null) return;
            Bounds bounds = BodyBounds;
            _healthBar.position = new Vector3(bounds.center.x, bounds.max.y + 0.6f, bounds.center.z);
            if (Camera.main != null) _healthBar.rotation = Camera.main.transform.rotation;
        }

        private void Flash()
        {
            _flashing = true;
            _flashUntil = Time.time + 0.12f;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in _renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.white * 3f);
                block.SetColor("_Color", Color.white * 3f);
                renderer.SetPropertyBlock(block);
            }
        }

        private void RestoreColors()
        {
            _flashing = false;
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_originalColors[i]);
        }

        private void OnDisable()
        {
            _knockback = Vector3.zero;
            RestoreColors();
            if (_healthBar != null) _healthBar.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_healthBar != null) _healthBar.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_healthBar != null) Destroy(_healthBar.gameObject);
        }
    }
}
