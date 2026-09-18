using System;
using DG.Tweening;
using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;
using NightTeam._03_RealScripts.Weapon;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_ShellGameTroublemaker : MonoBehaviour
    {
        [Serializable]
        public class Settings
        {
            [Min(0f)] public float introductionDelay = 3.8f;
            [Min(0.2f)] public float showCoinDuration = 1.1f;
            [Range(4, 60)] public int shuffleCount = 18;
            [Min(0.02f)] public float firstSwapDuration = 0.55f;
            [Min(0.02f)] public float lastSwapDuration = 0.035f;
            [Min(0.2f)] public float cupRadius = 0.9f;
            [Min(0.4f)] public float cupHeight = 1.8f;
            [Min(0.5f)] public float cupSpacing = 3.4f;
            [Min(1f)] public float interactionDistance = 6f;
            [SerializeField, HideInInspector] private int presentationVersion;

            public void UpgradePresentation()
            {
                if (presentationVersion >= 1) return;
                // 저장된 이전 기본값도 갱신하되, 직접 조절한 값은 유지합니다.
                if (Mathf.Approximately(cupRadius, 0.5f)) cupRadius = 0.9f;
                if (Mathf.Approximately(cupHeight, 1f)) cupHeight = 1.8f;
                if (Mathf.Approximately(cupSpacing, 2f)) cupSpacing = 3.4f;
                if (Mathf.Approximately(introductionDelay, 2.6f)) introductionDelay = 3.8f;
                presentationVersion = 1;
            }
        }

        public enum GamePhase { Waiting, Introduction, ShowingCoin, Shuffling, Choosing, Result, Finished }
        private N_CustomerInteract _customer;
        private N_ModuleOwner _player;
        private N_InteractModule _interaction;
        private BoxCollider _table;
        private Settings _settings;
        private N_ImpactFeedback _feedback;
        private GameObject _stage;
        private Transform _coin;
        private readonly Transform[] _cups = new Transform[3];
        private readonly BoxCollider[] _cupColliders = new BoxCollider[3];
        private readonly Vector3[] _cupRestPositions = new Vector3[3];
        private Material _cupMaterial;
        private Material _coinMaterial;
        private Mesh _cupMesh;
        private Sequence _sequence;
        private float _radius;
        private float _phaseTime;
        private int _winningCup;
        private bool _started;
        private bool _suspended;

        public GamePhase Phase { get; private set; }
        public bool IsEncounterActive => isActiveAndEnabled && Phase != GamePhase.Waiting && Phase != GamePhase.Finished;
        public int HoveredCupIndex { get; private set; } = -1;
        public int SelectedCupIndex { get; private set; } = -1;
        public int CompletedShuffles { get; private set; }
        public float CurrentSwapDuration { get; private set; }
        public bool Won { get; private set; }
        public event Action<bool> OnResolved;

        public void Configure(N_CustomerInteract customer, N_ModuleOwner player, BoxCollider table, Settings settings)
        {
            _customer = customer;
            _player = player;
            _table = table;
            _settings = settings ?? new Settings();
            _settings.UpgradePresentation();
            _interaction = player != null ? player.GetModule<N_InteractModule>() : null;
        }

        public void BeginEncounter()
        {
            if (_started) return;
            _started = true;
            if (_table == null) _table = FindTable();
            if (_player == null || _interaction == null || _table == null || !CreateStage())
            {
                Debug.LogWarning("야바위 식탁을 찾지 못했습니다. N_CustomerManager의 Shell Game Table에 식탁 BoxCollider를 연결하세요.", this);
                Phase = GamePhase.Finished;
                _customer.FinishShellEncounter(false);
                return;
            }
            _feedback = GetComponent<N_ImpactFeedback>();
            if (_feedback == null) _feedback = gameObject.AddComponent<N_ImpactFeedback>();
            _player.GetModule<N_AttackHoldModule>()?.SelectEmptyHands();
            _interaction.SetShellGame(this);
            Phase = GamePhase.Introduction;
        }

        private BoxCollider FindTable()
        {
            BoxCollider best = null;
            float bestScore = float.MaxValue;
            foreach (var candidate in FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene != gameObject.scene || !candidate.enabled || candidate.isTrigger ||
                    Vector3.Dot(candidate.transform.up, Vector3.up) < 0.99f) continue;
                string label = candidate.name.ToLowerInvariant();
                if (!label.Contains("table") && !label.Contains("식탁")) continue;
                Vector3 size = Vector3.Scale(candidate.size, candidate.transform.lossyScale);
                if (Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z)) < 3f ||
                    Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.z)) < 0.8f) continue;
                float score = (candidate.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (label == "table") score -= 10000f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = candidate;
            }
            return best;
        }

        private bool CreateStage()
        {
            Vector3 size = Vector3.Scale(_table.size, _table.transform.lossyScale);
            float length = Mathf.Max(Mathf.Abs(size.x), Mathf.Abs(size.z));
            float depth = Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.z));
            if (length < 3f || depth < 0.8f || Vector3.Dot(_table.transform.up, Vector3.up) < 0.99f) return false;
            _radius = Mathf.Min(Mathf.Max(0.2f, _settings.cupRadius), depth * 0.65f, length / 12f);
            float spacing = Mathf.Clamp(_settings.cupSpacing, _radius * 3f, length * 0.5f - _radius - 0.1f);
            Quaternion rotation = _table.transform.rotation *
                (Mathf.Abs(size.x) >= Mathf.Abs(size.z) ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f));
            Vector3 top = _table.transform.TransformPoint(_table.center + Vector3.up * (_table.size.y * 0.5f));
            Vector3 along = rotation * Vector3.right;
            float margin = length * 0.5f - spacing - _radius - 0.05f;
            Vector3 meetingPoint = (_player.transform.position + transform.position) * 0.5f;
            top += along * Mathf.Clamp(Vector3.Dot(meetingPoint - top, along), -margin, margin);
            _stage = new GameObject("Shell game on table");
            _stage.transform.SetPositionAndRotation(top + Vector3.up * 0.02f, rotation);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _cupMaterial = new Material(shader) { color = new Color(0.17f, 0.12f, 0.09f) };
            _coinMaterial = new Material(shader) { color = new Color(0.95f, 0.7f, 0.18f) };
            _coinMaterial.SetFloat("_Metallic", 0.65f);
            _coinMaterial.SetFloat("_Smoothness", 0.65f);
            _cupMesh = CreateCupMesh(_radius, Mathf.Max(0.4f, _settings.cupHeight));
            for (int i = 0; i < 3; i++)
            {
                var cup = new GameObject("Shell cup " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                _cups[i] = cup.transform;
                cup.transform.SetParent(_stage.transform, false);
                cup.transform.localPosition = Vector3.right * ((i - 1) * spacing);
                _cupRestPositions[i] = cup.transform.localPosition;
                cup.GetComponent<MeshFilter>().sharedMesh = _cupMesh;
                cup.GetComponent<MeshRenderer>().sharedMaterial = _cupMaterial;
                _cupColliders[i] = cup.GetComponent<BoxCollider>();
                _cupColliders[i].isTrigger = true;
                _cupColliders[i].center = Vector3.up * (_settings.cupHeight * 0.5f);
                _cupColliders[i].size = new Vector3(_radius * 2f, _settings.cupHeight, _radius * 2f);
            }
            // 컵의 정체와 동전은 끝까지 같습니다. 선택 뒤에 정답을 다시 뽑지 않습니다.
            _winningCup = Random.Range(0, 3);
            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "Hidden coin";
            _coin = coin.transform;
            _coin.SetParent(_stage.transform, false);
            _coin.localScale = new Vector3(_radius * 1.2f, 0.035f, _radius * 1.2f);
            coin.GetComponent<Renderer>().sharedMaterial = _coinMaterial;
            coin.GetComponent<Collider>().enabled = false;
            Destroy(coin.GetComponent<Collider>());
            coin.SetActive(false);
            return true;
        }

        private void Update()
        {
            if (!IsEncounterActive) return;
            _phaseTime += Time.deltaTime;
            if (Phase == GamePhase.Introduction && _phaseTime >= Mathf.Max(0f, _settings.introductionDelay) && !_customer.IsSpeaking)
                StartShuffle();
            if (Phase != GamePhase.Choosing) return;
            HoveredCupIndex = CanReachTable(_player) ? FindPointedCup() : -1;
            for (int i = 0; i < 3; i++)
            {
                Vector3 target = _cupRestPositions[i] + Vector3.up * (i == HoveredCupIndex ? 0.12f : 0f);
                _cups[i].localPosition = Vector3.MoveTowards(_cups[i].localPosition, target, Time.deltaTime * 3f);
            }
        }

        private void StartShuffle()
        {
            Phase = GamePhase.ShowingCoin;
            _customer.BubbleChatDestroy();
            Vector3 winningPosition = _cupRestPositions[_winningCup];
            float lift = Mathf.Max(1.2f, _settings.cupHeight * 1.1f);
            _sequence = DOTween.Sequence().SetLink(gameObject);
            _sequence.Append(_cups[_winningCup].DOLocalMoveY(lift, 0.25f).SetEase(Ease.OutQuad));
            _sequence.AppendCallback(() =>
            {
                _coin.localPosition = winningPosition + Vector3.right * (_radius * 1.8f) + Vector3.up * 0.055f;
                _coin.gameObject.SetActive(true);
            });
            _sequence.Append(_coin.DOLocalMove(winningPosition + Vector3.up * 0.055f, 0.4f).SetEase(Ease.OutQuad));
            _sequence.AppendInterval(Mathf.Max(0.2f, _settings.showCoinDuration));
            _sequence.Append(_cups[_winningCup].DOLocalMoveY(0f, 0.25f).SetEase(Ease.InQuad));
            _sequence.AppendCallback(() =>
            {
                _coin.SetParent(_cups[_winningCup], true);
                Phase = GamePhase.Shuffling;
            });
            int[] slots = { 0, 1, 2 };
            int count = Mathf.Clamp(_settings.shuffleCount, 4, 60);
            float last = Mathf.Max(0.02f, _settings.lastSwapDuration);
            float first = Mathf.Max(last, _settings.firstSwapDuration);
            for (int turn = 0; turn < count; turn++)
            {
                // 이웃한 자리만 교환해서 세 번째 컵을 관통하지 않습니다.
                int left = Random.Range(0, 2);
                int a = Array.IndexOf(slots, left);
                int b = Array.IndexOf(slots, left + 1);
                Vector3 startA = _cupRestPositions[slots[a]];
                Vector3 startB = _cupRestPositions[slots[b]];
                float duration = Mathf.Lerp(first, last, Mathf.SmoothStep(0f, 1f, (float)turn / (count - 1)));
                _sequence.AppendCallback(() => CurrentSwapDuration = duration);
                _sequence.Append(DOVirtual.Float(0f, 1f, duration, t =>
                {
                    Vector3 arc = Vector3.forward * (Mathf.Sin(t * Mathf.PI) * _radius * 1.05f);
                    _cups[a].localPosition = Vector3.Lerp(startA, startB, t) + arc;
                    _cups[b].localPosition = Vector3.Lerp(startB, startA, t) - arc;
                }).SetEase(Ease.Linear));
                _sequence.AppendCallback(() => CompletedShuffles++);
                (slots[a], slots[b]) = (slots[b], slots[a]);
            }
            _sequence.OnComplete(() =>
            {
                for (int i = 0; i < 3; i++) _cupRestPositions[i] = _cups[i].localPosition;
                // 선택할 때 컵이 살짝 떠도 정답이 미리 보이지 않도록 동전은 식탁에 둡니다.
                _coin.SetParent(_stage.transform, true);
                _coin.gameObject.SetActive(false);
                Phase = GamePhase.Choosing;
                _customer.SayTroublemakerLine("동전이 든 컵에 마우스를 올리고\nE키로 골라. 기회는 한 번이야.");
            });
        }

        private bool CanReachTable(N_ModuleOwner player)
        {
            if (player == null || player != _player || _table == null ||
                !(player.GetComponent<N_PlayerCombat>()?.CanAct ?? true)) return false;
            Vector3 distance = Vector3.ProjectOnPlane(_table.ClosestPoint(player.transform.position) - player.transform.position, Vector3.up);
            return distance.sqrMagnitude <= Mathf.Pow(Mathf.Max(1f, _settings.interactionDistance), 2f);
        }

        private int FindPointedCup()
        {
            Camera camera = Camera.main;
            if (camera == null || Mouse.current == null) return -1;
            Vector2 pointer = Mouse.current.position.ReadValue();
            Ray ray = camera.ScreenPointToRay(pointer);
            int nearest = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (!_cupColliders[i].Raycast(ray, out var hit, 2000f) || hit.distance >= distance) continue;
                nearest = i;
                distance = hit.distance;
            }
            if (nearest >= 0) return nearest;
            // 멀리 있는 작은 컵도 고르기 쉽도록 화면상 약간의 여유를 둡니다.
            float closestPixels = 22f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 screen = camera.WorldToScreenPoint(_cupColliders[i].bounds.center);
                float pixels = Vector2.Distance(pointer, screen);
                if (screen.z <= 0f || pixels >= closestPixels) continue;
                closestPixels = pixels;
                nearest = i;
            }
            return nearest;
        }

        public bool TryInteract(N_ModuleOwner player) => TrySelectCup(FindPointedCup(), player);

        public bool TrySelectCup(int index, N_ModuleOwner player)
        {
            if (!IsEncounterActive || Phase != GamePhase.Choosing || index < 0 || index >= 3 || !CanReachTable(player)) return false;
            Phase = GamePhase.Result;
            _customer.BubbleChatDestroy();
            SelectedCupIndex = index;
            Won = index == _winningCup;
            HoveredCupIndex = -1;
            for (int i = 0; i < 3; i++) _cups[i].localPosition = _cupRestPositions[i];
            _coin.gameObject.SetActive(true);
            _sequence = DOTween.Sequence().SetLink(gameObject);
            float lift = Mathf.Max(1.2f, _settings.cupHeight * 1.1f);
            _sequence.Append(_cups[index].DOLocalMoveY(lift + 0.35f, 0.3f).SetEase(Ease.OutQuad));
            _sequence.Join(_cups[index].DOLocalRotate(new Vector3(0f, 0f, -15f), 0.3f).SetEase(Ease.OutQuad));
            _sequence.AppendCallback(() =>
            {
                _feedback.Play(_coin.position, Won ? 0.2f : 0.1f, 0.12f, 0.25f, showEffects: false);
            });
            _sequence.AppendInterval(0.45f);
            float revealOthersAt = _sequence.Duration();
            for (int i = 0; i < 3; i++)
                if (i != index) _sequence.Insert(revealOthersAt, _cups[i].DOLocalMoveY(lift, 0.3f).SetEase(Ease.OutQuad));
            _sequence.AppendInterval(2.2f);
            _sequence.OnComplete(Finish);
            OnResolved?.Invoke(Won);
            return true;
        }

        private void Finish()
        {
            if (Phase == GamePhase.Finished) return;
            Phase = GamePhase.Finished;
            Cleanup();
            _customer.FinishShellEncounter(Won);
            if (Won) Destroy(gameObject);
        }

        private static Mesh CreateCupMesh(float radius, float height)
        {
            const int sides = 32;
            var vertices = new Vector3[sides * 4 + 2];
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i] = radial * radius;
                vertices[sides + i] = radial * radius * 0.72f + Vector3.up * height;
                vertices[sides * 2 + i] = radial * radius * 0.85f;
                vertices[sides * 3 + i] = radial * radius * 0.6f + Vector3.up * (height - 0.1f);
                int n = (i + 1) % sides;
                triangles.AddRange(new[] { i, sides + i, n, n, sides + i, sides + n,
                    sides + i, sides * 4, sides + n,
                    sides * 2 + i, sides * 2 + n, sides * 3 + i,
                    sides * 2 + n, sides * 3 + n, sides * 3 + i,
                    sides * 4 + 1, sides * 3 + i, sides * 3 + n,
                    sides * 2 + i, i, n, sides * 2 + i, n, sides * 2 + n });
            }
            vertices[sides * 4] = Vector3.up * height;
            vertices[sides * 4 + 1] = Vector3.up * (height - 0.1f);
            var mesh = new Mesh { name = "Inverted shell game cup", vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Cleanup()
        {
            if (_interaction != null) _interaction.ClearShellGame(this);
            _sequence?.Kill();
            _sequence = null;
            if (_stage != null) Destroy(_stage);
            _stage = null;
        }

        private void OnDisable()
        {
            _suspended = Phase != GamePhase.Waiting && Phase != GamePhase.Finished;
            _sequence?.Pause();
            if (_interaction != null) _interaction.ClearShellGame(this);
            if (_stage != null) _stage.SetActive(false);
        }

        private void OnEnable()
        {
            if (!_suspended) return;
            _suspended = false;
            if (_stage != null) _stage.SetActive(true);
            _interaction?.SetShellGame(this);
            _sequence?.Play();
        }

        private void OnDestroy()
        {
            Cleanup();
            if (_cupMaterial != null) Destroy(_cupMaterial);
            if (_coinMaterial != null) Destroy(_coinMaterial);
            if (_cupMesh != null) Destroy(_cupMesh);
        }
    }
}
