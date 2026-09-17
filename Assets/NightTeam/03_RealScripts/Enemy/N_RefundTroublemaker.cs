using System;
using DG.Tweening;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using NightTeam._03_RealScripts.Weapon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_RefundTroublemaker : MonoBehaviour
    {
        [Serializable]
        public class Settings
        {
            [Min(1)] public int minimumReturns = 10;
            [Min(1)] public int maximumReturns = 15;
            [Tooltip("끄면 플레이어의 반격 성공 횟수, 켜면 진상이 되받아치는 횟수를 목표로 사용합니다.")]
            public bool countEnemyReturns = true;
            [Min(0)] public int refundAmount = 1000;
            [Min(0.1f)] public float initialSpeed = 8f;
            [Min(0.01f)] public float speedIncrease = 1.2f;
            [Min(0.1f)] public float maximumSpeed = 60f;
            [Min(0.01f)] public float returnWindow = 0.4f;
            [Min(0.1f)] public float returnDistance = 5.5f;
            [Min(0f)] public float impactGraceTime = 0.12f;
            [Min(1f)] public float projectileScale = 3f;
            [Min(0f)] public float enemyReturnDelay = 0.15f;
            [Min(0f)] public float introductionDelay = 2.6f;
            [SerializeField, HideInInspector] private int inputTuningVersion;

            public void UpgradeInputTuning()
            {
                if (inputTuningVersion >= 1) return;
                // 이미 열려 있는 씬에 남은 이전 판정값에도 이번 완화를 적용합니다.
                returnWindow = Mathf.Max(0.4f, returnWindow);
                returnDistance = Mathf.Max(5.5f, returnDistance);
                inputTuningVersion = 1;
            }
        }

        public enum DuelPhase { Waiting, Introduction, Incoming, Outgoing, EnemyReturn, Result, Finished }

        private N_CustomerInteract _customer;
        private N_ModuleOwner _player;
        private N_AttackModule _attack;
        private N_AttackHoldModule _holder;
        private CoinManager _wallet;
        private Settings _settings;
        private N_ImpactFeedback _feedback;
        private GameObject _projectile;
        private Material _cartonMaterial;
        private Material _capMaterial;
        private Material _trailMaterial;
        private GameObject _hud;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _prompt;
        private TextMeshProUGUI _detail;
        private Image _timingFill;
        private Vector3 _legStart;
        private float _legLength;
        private float _progress;
        private float _phaseTime;
        private float _nextSwing;
        private float _arrivalGraceElapsed;
        private bool _swungThisThrow;
        private bool _started;
        private bool _suspended;
        private bool _finishing;

        public DuelPhase Phase { get; private set; }
        public int TargetReturns { get; private set; }
        public int SuccessfulReturns { get; private set; }
        public int EnemyReturns { get; private set; }
        public int RequiredPlayerReturns => TargetReturns + (_settings != null && _settings.countEnemyReturns ? 1 : 0);
        public float CurrentSpeed { get; private set; }
        public bool Won { get; private set; }
        public int RefundPaid { get; private set; }
        public bool IsEncounterActive => isActiveAndEnabled && Phase != DuelPhase.Waiting && Phase != DuelPhase.Finished;
        public Vector3 ProjectilePosition => _projectile != null ? _projectile.transform.position : EnemyPoint;
        public bool HasSwungThisThrow => _swungThisThrow;
        public bool CanParry => Phase == DuelPhase.Incoming && !_swungThisThrow && _projectile != null &&
            (1f - _progress) * _legLength / CurrentSpeed <= Mathf.Max(0.01f, _settings.returnWindow) &&
            Vector3.Distance(ProjectilePosition, PlayerPoint) <= Mathf.Max(0.1f, _settings.returnDistance);
        public event Action<bool> OnResolved;

        private Vector3 PlayerPoint => _player.transform.position + Vector3.up * 0.65f;
        private Vector3 EnemyPoint
        {
            get
            {
                var body = GetComponent<Collider>();
                return body != null ? body.bounds.center + Vector3.up * 0.65f : transform.position + Vector3.up * 1.5f;
            }
        }

        public void Configure(N_CustomerInteract customer, N_ModuleOwner player, CoinManager wallet, Settings settings)
        {
            _customer = customer;
            _player = player;
            _wallet = wallet;
            _settings = settings ?? new Settings();
            _settings.UpgradeInputTuning();
            if (_player != null)
            {
                _attack = _player.GetModule<N_AttackModule>();
                _holder = _player.GetModule<N_AttackHoldModule>();
            }
        }

        public void BeginEncounter()
        {
            if (_started || _player == null || _attack == null || _holder == null) return;
            _started = true;
            int minimum = Mathf.Clamp(Mathf.Min(_settings.minimumReturns, _settings.maximumReturns), 1, 999);
            int maximum = Mathf.Clamp(Mathf.Max(_settings.minimumReturns, _settings.maximumReturns), minimum, 999);
            TargetReturns = Random.Range(minimum, maximum + 1);
            CurrentSpeed = Mathf.Max(0.1f, _settings.initialSpeed);
            _feedback = GetComponent<N_ImpactFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<N_ImpactFeedback>();
            SetPhase(DuelPhase.Introduction);
            _attack.SetRefundDuel(this);
            CreateHud();
        }

        private void SetPhase(DuelPhase phase)
        {
            Phase = phase;
            _phaseTime = 0f;
        }

        private void Update()
        {
            if (!IsEncounterActive || _player == null) return;
            _phaseTime += Time.deltaTime;
            switch (Phase)
            {
                case DuelPhase.Introduction:
                    if (_phaseTime >= Mathf.Max(0f, _settings.introductionDelay) && !_customer.IsSpeaking && !_holder.IsAttacking)
                    {
                        CreateProjectile();
                        StartFlight(DuelPhase.Incoming, EnemyPoint);
                    }
                    break;
                case DuelPhase.Incoming:
                case DuelPhase.Outgoing:
                    MoveProjectile();
                    break;
                case DuelPhase.EnemyReturn:
                    _projectile.transform.position = EnemyPoint;
                    if (_phaseTime >= Mathf.Max(0f, _settings.enemyReturnDelay))
                        StartFlight(DuelPhase.Incoming, EnemyPoint);
                    break;
                case DuelPhase.Result:
                    if (_phaseTime >= 1.3f) CompleteEncounter();
                    break;
            }
            UpdateHud();
        }

        public bool PlayerSwing()
        {
            if (!IsEncounterActive || Phase != DuelPhase.Incoming || _swungThisThrow ||
                Time.time < _nextSwing || _holder.IsAttacking) return false;
            var bat = _player.GetComponentInChildren<N_UppercutBat>();
            if (bat == null) return false;
            bool valid = CanParry;
            Vector3 direction = _holder.GetAimDirection();
            if (!bat.PlayReturnSwing(_player, direction)) return false;
            _swungThisThrow = true;
            _nextSwing = Time.time + 0.24f;
            if (!valid) return false;

            SuccessfulReturns++;
            IncreaseSpeed();
            _feedback.Play(ProjectilePosition, 0.5f, 0.15f, 0.45f);
            StartFlight(DuelPhase.Outgoing, ProjectilePosition);
            return true;
        }

        private void IncreaseSpeed() => CurrentSpeed = Mathf.Min(
            Mathf.Max(0.1f, Mathf.Max(_settings.maximumSpeed, _settings.initialSpeed)), CurrentSpeed + Mathf.Max(0.01f, _settings.speedIncrease));

        private void StartFlight(DuelPhase phase, Vector3 start)
        {
            SetPhase(phase);
            _legStart = start;
            _progress = 0f;
            _arrivalGraceElapsed = -1f;
            if (phase == DuelPhase.Incoming) _swungThisThrow = false;
            Vector3 target = phase == DuelPhase.Incoming ? PlayerPoint : EnemyPoint;
            _legLength = 0f;
            Vector3 previous = start;
            for (int i = 1; i <= 24; i++)
            {
                Vector3 point = FlightPoint(start, target, i / 24f);
                _legLength += Vector3.Distance(previous, point);
                previous = point;
            }
            _legLength = Mathf.Max(0.1f, _legLength);
            _projectile.transform.position = start;
        }

        private static Vector3 FlightPoint(Vector3 start, Vector3 end, float progress) =>
            Vector3.Lerp(start, end, progress) + Vector3.up * (4f * progress * (1f - progress) * 1.25f);

        private void MoveProjectile()
        {
            _progress = Mathf.Min(1f, _progress + CurrentSpeed * Time.deltaTime / _legLength);
            Vector3 target = Phase == DuelPhase.Incoming ? PlayerPoint : EnemyPoint;
            _projectile.transform.position = FlightPoint(_legStart, target, _progress);
            _projectile.transform.Rotate(new Vector3(230f, 150f, 110f) * Time.deltaTime);
            _cartonMaterial.color = CanParry ? new Color(0.12f, 0.4f, 0.16f) : new Color(0.04f, 0.1f, 0.18f);
            if (_progress < 1f) return;
            if (Phase == DuelPhase.Incoming)
            {
                // 도착 직후에도 잠깐 반격을 허용하여 프레임 경계의 아슬아슬한 입력을 살립니다.
                _arrivalGraceElapsed = _arrivalGraceElapsed < 0f ? 0f : _arrivalGraceElapsed + Time.deltaTime;
                if (_arrivalGraceElapsed >= Mathf.Max(0f, _settings.impactGraceTime)) Resolve(false);
                return;
            }
            if (SuccessfulReturns >= RequiredPlayerReturns)
            {
                Resolve(true);
                return;
            }
            EnemyReturns++;
            IncreaseSpeed();
            _feedback.Play(EnemyPoint, 0.2f, 0.12f, 0.3f);
            transform.DOPunchRotation(Vector3.up * 18f, 0.15f, 3, 0.3f).SetLink(gameObject);
            SetPhase(DuelPhase.EnemyReturn);
        }

        private void Resolve(bool won)
        {
            if (Phase == DuelPhase.Result || Phase == DuelPhase.Finished) return;
            Won = won;
            SetPhase(DuelPhase.Result);
            _customer.BubbleChatDestroy();
            _feedback.Play(won ? EnemyPoint : PlayerPoint, won ? 0.85f : 0.65f, 0.25f, 0.65f);
            if (!won)
            {
                RefundPaid = Mathf.Max(0, _settings.refundAmount);
                _wallet.LoseCoin(RefundPaid);
            }
            if (_projectile != null) Destroy(_projectile);
            _projectile = null;
            OnResolved?.Invoke(won);
        }

        private void CompleteEncounter()
        {
            if (_finishing) return;
            _finishing = true;
            if (Won)
                transform.DOScale(Vector3.zero, 0.3f).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(Finish);
            else
                Finish();
        }

        private void Finish()
        {
            SetPhase(DuelPhase.Finished);
            Cleanup();
            _customer.FinishRefundEncounter(Won);
            if (Won) Destroy(gameObject);
        }

        private void CreateProjectile()
        {
            if (_projectile != null) return;
            _projectile = new GameObject("Refund thrown carton");
            _projectile.transform.localScale = Vector3.one * Mathf.Max(1f, _settings.projectileScale);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_cartonMaterial == null) _cartonMaterial = new Material(lit);
            if (_capMaterial == null) _capMaterial = new Material(lit) { color = Color.white };
            ProjectilePart("Carton", new Vector3(0f, 0f, 0f), new Vector3(0.5f, 0.7f, 0.4f), _cartonMaterial);
            ProjectilePart("White label", Vector3.zero, new Vector3(0.52f, 0.24f, 0.42f), _capMaterial);
            ProjectilePart("Cap", new Vector3(0.1f, 0.4f, 0f), new Vector3(0.16f, 0.12f, 0.16f), _capMaterial);
            var trail = _projectile.AddComponent<TrailRenderer>();
            if (_trailMaterial == null) _trailMaterial = new Material(Shader.Find("Sprites/Default"));
            trail.sharedMaterial = _trailMaterial;
            trail.time = 0.2f;
            trail.startWidth = 0.5f;
            trail.endWidth = 0.01f;
            trail.startColor = new Color(0.1f, 0.2f, 0.35f, 0.8f);
            trail.endColor = new Color(0.1f, 0.2f, 0.35f, 0f);
        }

        private void ProjectilePart(string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(_projectile.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var body = part.GetComponent<Collider>();
            body.enabled = false;
            Destroy(body);
        }

        private void CreateHud()
        {
            if (_hud != null) return;
            _hud = new GameObject("Refund duel HUD", typeof(Canvas), typeof(CanvasScaler));
            var canvas = _hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = _hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var panel = ImageRect("Panel", _hud.transform, new Color(0.025f, 0.035f, 0.055f, 0.93f));
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            panel.rectTransform.pivot = new Vector2(0.5f, 0f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, 45f);
            panel.rectTransform.sizeDelta = new Vector2(690f, 190f);
            _title = Text("Counter", panel.transform, 27f, new Vector2(0f, 60f));
            _prompt = Text("Timing", panel.transform, 32f, new Vector2(0f, 14f));
            _detail = Text("Refund", panel.transform, 21f, new Vector2(0f, -34f));
            var track = ImageRect("Timing track", panel.transform, new Color(0.2f, 0.23f, 0.3f));
            track.rectTransform.sizeDelta = new Vector2(620f, 8f);
            track.rectTransform.anchoredPosition = new Vector2(0f, -75f);
            _timingFill = ImageRect("Timing fill", track.transform, new Color(0.3f, 0.65f, 1f));
            _timingFill.rectTransform.anchorMin = Vector2.zero;
            _timingFill.rectTransform.anchorMax = Vector2.one;
            _timingFill.rectTransform.offsetMin = _timingFill.rectTransform.offsetMax = Vector2.zero;
            UpdateHud();
        }

        private static Image ImageRect(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI Text(string name, Transform parent, float size, Vector2 position)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = _customer.DialogueFont != null ? _customer.DialogueFont : TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(650f, 44f);
            text.rectTransform.anchoredPosition = position;
            return text;
        }

        private void UpdateHud()
        {
            if (_hud == null) return;
            _title.text = $"환불 진상 · 반격 {SuccessfulReturns} / {RequiredPlayerReturns}";
            _detail.text = $"환불 요구액 {Mathf.Max(0, _settings.refundAmount):N0} · 물건당 스윙 1회";
            _prompt.color = CanParry ? new Color(0.35f, 1f, 0.65f) : Color.white;
            switch (Phase)
            {
                case DuelPhase.Introduction: _prompt.text = "가까워지면 한 번만 좌클릭!"; break;
                case DuelPhase.Incoming:
                    _prompt.text = _swungThisThrow ? "헛스윙! 반격 기회를 썼어요" :
                        CanParry ? "지금! 좌클릭!" : "가까워질 때까지 기다리세요";
                    break;
                case DuelPhase.Outgoing: _prompt.text = "반격 성공!"; break;
                case DuelPhase.EnemyReturn: _prompt.text = "진상이 다시 쳐냅니다!"; break;
                case DuelPhase.Result:
                    _title.text = Won ? "퇴치 성공!" : $"환불 처리: -{RefundPaid:N0}";
                    _prompt.text = Won ? "환불 진상을 쫓아냈습니다" : "물건에 맞아 환불했습니다";
                    _detail.text = "다음 손님이 옵니다";
                    break;
            }
            if (Phase != DuelPhase.Result && _player.GetComponentInChildren<N_UppercutBat>() == null)
                _prompt.text = "2키로 배트를 들고 반격하세요!";
            _timingFill.rectTransform.anchorMax = new Vector2(Phase == DuelPhase.Incoming ? _progress : 0f, 1f);
            _timingFill.color = CanParry ? new Color(0.35f, 1f, 0.65f) : new Color(0.3f, 0.65f, 1f);
        }

        private void Cleanup()
        {
            if (_attack != null) _attack.ClearRefundDuel(this);
            if (_projectile != null) Destroy(_projectile);
            if (_hud != null) Destroy(_hud);
            _projectile = null;
            _hud = null;
        }

        private void OnDisable()
        {
            _suspended = Phase != DuelPhase.Waiting && Phase != DuelPhase.Finished;
            Cleanup();
        }

        private void OnEnable()
        {
            if (!_suspended || _player == null) return;
            _suspended = false;
            _attack.SetRefundDuel(this);
            CreateHud();
            if (Phase == DuelPhase.Incoming || Phase == DuelPhase.Outgoing || Phase == DuelPhase.EnemyReturn)
            {
                CreateProjectile();
                _projectile.transform.position = Phase == DuelPhase.EnemyReturn ? EnemyPoint :
                    FlightPoint(_legStart, Phase == DuelPhase.Incoming ? PlayerPoint : EnemyPoint, _progress);
            }
        }

        private void OnDestroy()
        {
            Cleanup();
            if (_cartonMaterial != null) Destroy(_cartonMaterial);
            if (_capMaterial != null) Destroy(_capMaterial);
            if (_trailMaterial != null) Destroy(_trailMaterial);
        }
    }
}
