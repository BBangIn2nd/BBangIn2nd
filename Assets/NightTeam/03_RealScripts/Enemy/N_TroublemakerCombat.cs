using DG.Tweening;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using NightTeam._03_RealScripts.Player.Module;
using TMPro;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_TroublemakerCombat : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float attackDamage = 12f;
        [SerializeField, Min(0.1f)] private float attackWindup = 0.45f;
        [SerializeField, Min(0.2f)] private float attackCooldown = 1.1f;
        [SerializeField, Min(0f)] private float attackKnockback = 7f;
        private N_CustomerInteract _customer;
        private N_CustomerNavigation _navigation;
        private Transform _player;
        private NavMeshAgent _agent;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private MaterialPropertyBlock[] _originalProperties;
        private SpriteRenderer[] _sprites;
        private Color[] _spriteColors;
        private Transform _healthBar;
        private RectTransform _healthFill;
        private Tween _flash;
        private Tween _vault;
        private Vector3 _vaultLanding;
        private float _nextVault;
        private Vector3 _knockback;
        private float _stunnedUntil;
        private float _nextRepath;
        private float _speed;
        private float _baseOffset;
        private bool _chasing;
        private bool _finishingDefeat;
        private N_TroublemakerLaunch _launch;
        private Vector3 _lastGroundPosition;
        private float _nextWrongWeaponMessage;
        private N_PlayerCombat _playerCombat;
        private TextMeshProUGUI _attackWarning;
        private float _attackAt;
        private float _nextAttack;
        private Vector3 _attackDirection;
        public bool IsAttackCharging { get; private set; }

        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0f;
        public bool CanTakeDamage => _chasing && !IsDead && isActiveAndEnabled;
        public bool IsVaulting => _vault != null && _vault.IsActive();
        public bool IsAirborne => _launch != null && _launch.IsFlying;
        public Vector3 BodyCenter => BodyBounds.center;

        private Bounds BodyBounds
        {
            get
            {
                var bounds = new Bounds(transform.position, Vector3.zero);
                foreach (var collider in _colliders)
                    if (collider != null && collider.enabled) bounds.Encapsulate(collider.bounds);
                return bounds;
            }
        }

        public void Configure(N_CustomerInteract customer, N_CustomerNavigation navigation, Transform player, float health, float speed)
        {
            _customer = customer;
            _navigation = navigation;
            _player = player;
            _playerCombat = player != null ? player.GetComponent<N_PlayerCombat>() : null;
            MaxHealth = CurrentHealth = Mathf.Max(1f, health);
            _speed = speed;
            _colliders = GetComponentsInChildren<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _originalProperties = new MaterialPropertyBlock[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalProperties[i] = new MaterialPropertyBlock();
                _renderers[i].GetPropertyBlock(_originalProperties[i]);
            }
            _sprites = GetComponentsInChildren<SpriteRenderer>();
            _spriteColors = new Color[_sprites.Length];
            for (int i = 0; i < _sprites.Length; i++) _spriteColors[i] = _sprites[i].color;
        }

        public void BeginChase()
        {
            if (_chasing || _customer == null) return;
            _chasing = true;
            CreateHealthBar();
            TryStartAgent();
        }

        private void TryStartAgent()
        {
            if (_navigation == null || !_navigation.IsReady) return;
            Bounds body = BodyBounds;
            _baseOffset = Mathf.Max(0.1f, transform.position.y - body.min.y);
            var filter = new NavMeshQueryFilter { agentTypeID = _navigation.AgentTypeId, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(transform.position - Vector3.up * _baseOffset, out var hit, 6f, filter)) return;
            _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();
            _agent.enabled = false;
            _agent.agentTypeID = _navigation.AgentTypeId;
            _agent.radius = Mathf.Clamp(Mathf.Max(body.extents.x, body.extents.z), 0.5f, 1.5f);
            _agent.height = Mathf.Max(1f, body.size.y);
            // 캐릭터 루트의 배율이 달라도 발이 바닥에 붙도록 보정합니다.
            _agent.baseOffset = _baseOffset / Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
            _agent.speed = _speed;
            _agent.acceleration = 28f;
            _agent.angularSpeed = 720f;
            _agent.stoppingDistance = _agent.radius + 1f;
            _agent.updateRotation = false;
            _agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            transform.position = hit.position + Vector3.up * _baseOffset;
            _lastGroundPosition = transform.position;
            _agent.enabled = true;
        }

        private void Update()
        {
            if (!_chasing || IsDead || _player == null || IsVaulting || IsAirborne) return;
            if (_playerCombat != null && _playerCombat.IsKnockedOut)
            {
                CancelAttack();
                if (_agent != null && _agent.isOnNavMesh) _agent.isStopped = true;
                return;
            }
            if (_agent == null || !_agent.isOnNavMesh)
            {
                if (Time.time >= _nextRepath)
                {
                    _nextRepath = Time.time + 0.5f;
                    TryStartAgent();
                }
                return;
            }
            if (Time.time < _stunnedUntil)
            {
                Vector3 from = transform.position - Vector3.up * _baseOffset;
                Vector3 move = _knockback * Time.deltaTime;
                var filter = new NavMeshQueryFilter { agentTypeID = _navigation.AgentTypeId, areaMask = _agent.areaMask };
                if (NavMesh.Raycast(from, from + move, out var hit, filter))
                    move = Vector3.ClampMagnitude(hit.position - from, Mathf.Max(0f, Vector3.Distance(from, hit.position) - 0.05f));
                _agent.Move(move);
                _knockback *= Mathf.Exp(-6f * Time.deltaTime);
                return;
            }
            if (IsAttackCharging)
            {
                if (Time.time >= _attackAt)
                {
                    CancelAttack();
                    Vector3 direction = Vector3.ProjectOnPlane(_player.position - transform.position, Vector3.up);
                    if (PlayerInAttackRange() && (direction.sqrMagnitude < 0.01f ||
                        Vector3.Dot(direction.normalized, _attackDirection) >= 0.35f))
                        _playerCombat.ReceiveHit(attackDamage, transform.position, attackKnockback);
                }
                return;
            }
            // 크기가 다른 손님도 플레이어 몸 안까지 파고들지 않도록 근거리에서 멈춥니다.
            Vector3 toPlayer = Vector3.ProjectOnPlane(_player.position - transform.position, Vector3.up);
            float spacing = AttackRange;
            if (toPlayer.sqrMagnitude <= spacing * spacing &&
                N_CustomerNavigation.HasClearHit(BodyCenter, _player.position))
            {
                _agent.isStopped = true;
                if (_playerCombat != null && Time.time >= _nextAttack && PlayerInAttackRange())
                {
                    IsAttackCharging = true;
                    _attackAt = Time.time + attackWindup;
                    _nextAttack = _attackAt + attackCooldown;
                    _attackDirection = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
                    _attackWarning.gameObject.SetActive(true);
                }
                return;
            }
            _agent.isStopped = false;
            if (Time.time < _nextRepath) return;
            _nextRepath = Time.time + 0.15f;
            var query = new NavMeshQueryFilter { agentTypeID = _navigation.AgentTypeId, areaMask = _agent.areaMask };
            if (NavMesh.SamplePosition(_player.position, out var destination, 6f, query))
            {
                // NightScene의 카운터 차단벽은 두 구역을 완전히 나눕니다.
                // 일반 경로가 없을 때만, 충돌 없는 도약 경로를 검사해 진입합니다.
                if (!_agent.pathPending && _agent.hasPath && _agent.pathStatus == NavMeshPathStatus.PathPartial &&
                    Time.time >= _nextVault && TryVault(destination.position, query)) return;
                _agent.SetDestination(destination.position);
            }
        }

        private float AttackRange => (_agent != null ? _agent.radius : 1f) +
            (_playerCombat != null ? Mathf.Max(_playerCombat.BodyBounds.extents.x, _playerCombat.BodyBounds.extents.z) : 0.5f) + 0.65f;

        private bool PlayerInAttackRange()
        {
            if (_playerCombat == null || _playerCombat.IsKnockedOut) return false;
            Bounds playerBody = _playerCombat.BodyBounds;
            Bounds ownBody = BodyBounds;
            return Vector3.ProjectOnPlane(_player.position - transform.position, Vector3.up).sqrMagnitude <= AttackRange * AttackRange &&
                   ownBody.min.y <= playerBody.max.y && ownBody.max.y >= playerBody.min.y &&
                   N_CustomerNavigation.HasClearHit(ownBody.center, playerBody.center);
        }

        private void CancelAttack()
        {
            IsAttackCharging = false;
            if (_attackWarning != null) _attackWarning.gameObject.SetActive(false);
        }

        private bool TryVault(Vector3 destination, NavMeshQueryFilter query)
        {
            _nextVault = Time.time + 1f;
            Vector3 start = transform.position;
            Vector3 away = Vector3.ProjectOnPlane(start - destination, Vector3.up);
            if (away.magnitude > 12f || away.sqrMagnitude < 0.1f) return false;
            NavMeshHit landing = default;
            var path = new NavMeshPath();
            bool foundLanding = false;
            // 벽에 바짝 붙은 곳이나 플레이어 몸 안에 착지하지 않습니다.
            foreach (float angle in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * away.normalized;
                Vector3 desired = destination + outward * 3.5f;
                if (!NavMesh.SamplePosition(desired, out landing, 1.5f, query)) continue;
                if (Vector3.ProjectOnPlane(landing.position - desired, Vector3.up).sqrMagnitude > 0.64f) continue;
                if (!NavMesh.CalculatePath(landing.position, destination, query, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                if (NavMesh.Raycast(landing.position, landing.position + outward * 1.2f, out _, query)) continue;
                foundLanding = true;
                break;
            }
            if (!foundLanding) return false;

            Vector3 end = landing.position + Vector3.up * _baseOffset;
            Bounds body = BodyBounds;
            Vector3 delta = end - start;
            float apex = Mathf.Max(start.y, end.y) + 2f;
            foreach (var hit in Physics.BoxCastAll(body.center, body.extents * 0.95f, delta.normalized,
                         Quaternion.identity, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (N_CustomerNavigation.IsEnvironment(hit.collider))
                    apex = Mathf.Max(apex, hit.collider.bounds.max.y + _baseOffset + 0.45f);

            // 상승/이동/착지 전체에 충분한 공간이 있어야 합니다. 벽을 뚫고 이동하지 않습니다.
            for (int step = 1; step <= 40; step++)
            {
                Vector3 point = VaultPosition(start, end, apex, step / 40f);
                foreach (var obstacle in Physics.OverlapBox(body.center + point - start, body.extents * 0.97f,
                             Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    if (N_CustomerNavigation.IsEnvironment(obstacle)) return false;
            }

            _agent.ResetPath();
            _agent.enabled = false;
            _vaultLanding = end;
            _vault = DOVirtual.Float(0f, 1f, 0.85f, progress =>
                transform.position = VaultPosition(start, end, apex, progress))
                .SetEase(Ease.Linear).SetLink(gameObject).OnComplete(() =>
                {
                    _vault = null;
                    if (IsDead) return;
                    TryStartAgent();
                    _nextRepath = 0f;
                    if (_knockback.sqrMagnitude > 0.01f) _stunnedUntil = Time.time + 0.2f;
                });
            return true;
        }

        private static Vector3 VaultPosition(Vector3 start, Vector3 end, float apex, float progress)
        {
            if (progress < 0.25f)
            {
                float rise = progress * 4f;
                return Vector3.Lerp(start, new Vector3(start.x, apex, start.z), 1f - (1f - rise) * (1f - rise));
            }
            if (progress > 0.75f)
            {
                float fall = (progress - 0.75f) * 4f;
                return Vector3.Lerp(new Vector3(end.x, apex, end.z), end, fall * fall);
            }
            float across = (progress - 0.25f) * 2f;
            Vector3 point = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, across));
            point.y = apex + Mathf.Sin(across * Mathf.PI) * 0.7f;
            return point;
        }

        private bool AcceptWeapon(TroublemakerKind weapon)
        {
            if (!CanTakeDamage) return false;
            if (_customer.Kind == weapon) return true;
            if (Time.time >= _nextWrongWeaponMessage)
            {
                _nextWrongWeaponMessage = Time.time + 1.5f;
                _customer.SayTroublemakerLine(_customer.Kind == TroublemakerKind.Hammer
                    ? "배트는 안 통해! 망치 들고 와!\n<size=65%>1키 망치 · 좌클릭</size>"
                    : "망치는 안 통해! 배트 들고 와!\n<size=65%>2키 배트 · 좌클릭</size>");
            }
            return false;
        }

        public bool TakeDamage(float amount, Vector3 direction, float force)
        {
            if (amount <= 0f || !AcceptWeapon(TroublemakerKind.Hammer)) return false;
            CancelAttack();
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _healthFill.anchorMax = new Vector2(CurrentHealth / MaxHealth, 1f);
            Flash();
            if (IsDead)
            {
                _customer.BeginDefeat();
                _healthBar.gameObject.SetActive(false);
                // 마지막 망치 타격도 몸이 튕겨 나간 뒤 퇴장합니다.
                LaunchBody(direction, force * 0.85f, 4.5f);
                return true;
            }
            if (IsAirborne)
            {
                _launch.Push(Vector3.ProjectOnPlane(direction, Vector3.up).normalized * force);
                return true;
            }
            _stunnedUntil = Time.time + 0.45f;
            _knockback = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * force;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }
            return true;
        }

        public bool TakeLaunchDamage(float amount, Vector3 direction, float forwardSpeed, float upSpeed)
        {
            if (amount <= 0f || !AcceptWeapon(TroublemakerKind.Bat)) return false;
            CancelAttack();
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _healthFill.anchorMax = new Vector2(CurrentHealth / MaxHealth, 1f);
            Flash();
            if (IsDead)
            {
                _customer.BeginDefeat();
                _healthBar.gameObject.SetActive(false);
            }
            LaunchBody(direction, forwardSpeed, upSpeed);
            return true;
        }

        private void LaunchBody(Vector3 direction, float forwardSpeed, float upSpeed)
        {
            if (_agent != null && _agent.isOnNavMesh) _lastGroundPosition = transform.position;
            _vault?.Kill();
            _vault = null;
            if (_agent != null) _agent.enabled = false;
            _knockback = Vector3.zero;
            _launch = GetComponent<N_TroublemakerLaunch>();
            if (_launch == null) _launch = gameObject.AddComponent<N_TroublemakerLaunch>();
            Vector3 velocity = Vector3.ProjectOnPlane(direction, Vector3.up).normalized * forwardSpeed +
                               Vector3.up * upSpeed;
            _launch.Launch(this, velocity, _lastGroundPosition);
        }

        public void ResumeAfterLaunch(Vector3 landing, Vector3 fallback, bool landed)
        {
            if (IsDead)
            {
                FinishDefeat();
                return;
            }
            var query = new NavMeshQueryFilter { agentTypeID = _navigation.AgentTypeId, areaMask = NavMesh.AllAreas };
            if (landed && NavMesh.SamplePosition(landing, out var hit, 6f, query))
                transform.position = hit.position + Vector3.up * _baseOffset;
            else
                transform.position = fallback;
            Physics.SyncTransforms();
            _stunnedUntil = 0f;
            _nextRepath = 0f;
            TryStartAgent();
        }

        private void FinishDefeat()
        {
            if (_finishingDefeat) return;
            _finishingDefeat = true;
            foreach (var collider in _colliders) if (collider != null) collider.enabled = false;
            transform.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack).SetLink(gameObject)
                .OnComplete(() => { _customer.CompleteDefeat(); Destroy(gameObject); });
        }

        private void CreateHealthBar()
        {
            var root = new GameObject("Troublemaker health", typeof(RectTransform), typeof(Canvas));
            _healthBar = root.transform;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            ((RectTransform)_healthBar).sizeDelta = new Vector2(220f, 22f);
            _healthBar.localScale = Vector3.one * 0.012f;
            CreateImage("Background", _healthBar, new Color(0.06f, 0.04f, 0.04f, 0.95f));
            _healthFill = CreateImage("Health", _healthBar, new Color(0.95f, 0.25f, 0.1f));
            _healthFill.offsetMin = new Vector2(3f, 3f);
            _healthFill.offsetMax = new Vector2(-3f, -3f);
            var warning = new GameObject("Attack warning", typeof(RectTransform), typeof(TextMeshProUGUI));
            warning.transform.SetParent(_healthBar, false);
            _attackWarning = warning.GetComponent<TextMeshProUGUI>();
            _attackWarning.text = "!";
            _attackWarning.fontSize = 52f;
            _attackWarning.color = new Color(0.95f, 0.2f, 0.05f);
            _attackWarning.alignment = TextAlignmentOptions.Center;
            _attackWarning.raycastTarget = false;
            _attackWarning.rectTransform.sizeDelta = new Vector2(100f, 60f);
            _attackWarning.rectTransform.anchoredPosition = new Vector2(0f, 42f);
            warning.SetActive(false);
        }

        private static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private void LateUpdate()
        {
            if (_healthBar == null || IsDead) return;
            Bounds body = BodyBounds;
            _healthBar.position = new Vector3(body.center.x, body.max.y + 0.65f, body.center.z);
            if (Camera.main != null) _healthBar.rotation = Camera.main.transform.rotation;
        }

        private void Flash()
        {
            _flash?.Kill();
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.white * 3f);
                block.SetColor("_Color", Color.white * 3f);
                _renderers[i].SetPropertyBlock(block);
            }
            foreach (var sprite in _sprites) sprite.color = Color.white;
            _flash = DOVirtual.DelayedCall(0.1f, RestoreColors).SetLink(gameObject);
        }

        private void RestoreColors()
        {
            for (int i = 0; i < _renderers.Length; i++)
                if (_renderers[i] != null) _renderers[i].SetPropertyBlock(_originalProperties[i]);
            for (int i = 0; i < _sprites.Length; i++)
                if (_sprites[i] != null) _sprites[i].color = _spriteColors[i];
        }

        private void OnDisable()
        {
            CancelAttack();
            if (IsVaulting)
            {
                _vault.Kill();
                _vault = null;
                transform.position = _vaultLanding;
            }
            if (_agent != null) _agent.enabled = false;
            if (_healthBar != null) _healthBar.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (!_chasing || IsDead) return;
            if (_healthBar != null) _healthBar.gameObject.SetActive(true);
            TryStartAgent();
        }

        private void OnDestroy()
        {
            _flash?.Kill();
            if (_healthBar != null) Destroy(_healthBar.gameObject);
        }
    }
}
