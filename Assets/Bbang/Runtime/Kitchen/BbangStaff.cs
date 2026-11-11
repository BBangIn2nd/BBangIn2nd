using System;
using System.Collections.Generic;
using Bbang.FX;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Bbang.Kitchen {
    public enum StaffRole { Server, Cook }

    /// <summary>
    /// 10차: 알바 한 명. 구인 공고를 붙이면 세 명이 찾아오고, 사람마다 능력치가 달라요.
    /// - 걸음(pace): 걷는 빠르기(서빙 · 주방 모두).
    /// - 손맛(taste): 주방 알바의 요리 별 · 조리 시간.
    /// - 싹싹함(charm): 서빙 알바가 내준 손님의 팁 · 평판.
    /// 능력치는 1~5. 일당은 능력치 합에 따라 정해져요.
    /// </summary>
    [Serializable]
    public sealed class StaffMember {
        public int id;
        public string name;
        public int role;
        public int pace = 3, taste = 3, charm = 3;
        /// <summary>얼굴(구인 공고 카드 · 알바 목록 그림 번호).</summary>
        public int look;

        public StaffRole Role { get => (StaffRole)Mathf.Clamp(role, 0, 1); set => role = (int)value; }
        public int Wage => BbangStaff.WageFor(this);
        public int Total => pace + taste + charm;
        /// <summary>걷는 빠르기(칸/초). 걸음 3이 예전 알바와 같아요.</summary>
        public float Speed => 2.2f + Mathf.Clamp(pace, 1, 5) * .2f;
        /// <summary>조리 시간 배수(손맛 3 = 1).</summary>
        public float CookTime => 1.24f - Mathf.Clamp(taste, 1, 5) * .08f;
        /// <summary>팁 배수(싹싹함 3 = 1).</summary>
        public float Tip => .7f + Mathf.Clamp(charm, 1, 5) * .1f;

        /// <summary>주방 알바가 만든 요리의 별(손맛 1: 별 둘 55% · 손맛 3: 75% · 손맛 5: 별 셋 24%).</summary>
        public int RollStars() {
            int t = Mathf.Clamp(taste, 1, 5);
            float three = Mathf.Max(0f, (t - 3) * .12f);
            float two = Mathf.Min(1f - three, .45f + t * .1f);
            float r = Random.value;
            return r < three ? 3 : r < three + two ? 2 : 1;
        }

        public StaffMember Clone() => (StaffMember)MemberwiseClone();
    }

    /// <summary>
    /// 8차: 알바. 부동산에서 식당을 넓히면 혼자 감당하기 어려워서, 영업 준비에서 알바를 구할 수 있어요.
    /// 10차: 뽑기로 바뀌었어요. 돈을 내고 구인 공고를 붙이면 능력치가 다른 세 명이 찾아오고, 한 명을 골라 서빙이나 주방에 둬요.
    /// - 서빙 알바: 배식대 · 오븐에 놓인 완성 요리를 주문한 손님에게 날라요.
    /// - 주방 알바: 비어 있는 조리대에서 가장 오래된 주문을 미니게임 없이 만들어 배식대에 올려요.
    /// 일당은 영업을 마칠 때 지갑에서 나가고, 알바 목록과 찾아온 사람들은 캠페인 저장에 남아요.
    /// </summary>
    public static class BbangStaff {
        public static readonly string[] RoleNames = { "서빙", "주방" };
        public static readonly string[] Icons = { "bowl", "pot" };
        public const int MaxPerRole = 3;
        /// <summary>12차: 구인 공고 첫 값(300 → 500원). 같은 날 다시 붙일 때마다 두 배(500 → 1,000 → 2,000 …), 다음 날이면 처음 값으로.</summary>
        public const int BasePostCost = 500;
        private static int _postsToday, _postDay = -1;
        private static int Today => GameManager.Instance != null ? GameManager.Instance.Date : 1;
        /// <summary>오늘 붙인 공고 수(날이 바뀌면 0).</summary>
        public static int PostsToday => _postDay == Today ? _postsToday : 0;
        public static int PostCost => BasePostCost << Mathf.Clamp(PostsToday, 0, 12);
        public const int ApplicantCount = 3;
        public static readonly List<StaffMember> Crew = new();
        public static readonly List<StaffMember> Applicants = new();
        public static event Action Changed;
        private static int _nextId = 1;

        /// <summary>찾아오는 사람 이름(가게 알바 느낌의 짧은 애칭).</summary>
        private static readonly string[] Pool = {
            "두리", "콩이", "보리", "모찌", "도토리", "밤톨", "솔이", "찹쌀", "누룽지", "감자", "만두", "호떡",
            "율무", "쑥떡", "깨순", "알밤", "호박", "달래", "꿀떡", "옥수", "땅콩", "살구", "앵두", "자두",
            "오디", "머루", "다래", "수수", "기장", "귀리", "매실", "유자"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            Crew.Clear();
            Applicants.Clear();
            _nextId = 1;
            _postsToday = 0;
            _postDay = -1;
            Changed = null;
        }

        public static int Count(StaffRole role) {
            int n = 0;
            foreach (var m in Crew) if (m.Role == role) n++;
            return n;
        }
        public static int HiredCount => Crew.Count;
        /// <summary>식당 크기만큼 둘 수 있어요: 기본 2명, 넓힐 때마다 1명 더.</summary>
        public static int MaxStaff => 2 + BbangUpgrades.Level(UpgradeKind.Room);
        public static int DailyWages {
            get {
                int sum = 0;
                foreach (var m in Crew) sum += m.Wage;
                return sum;
            }
        }
        public static string RoleName(StaffRole role) => RoleNames[(int)role];
        public static string Icon(StaffRole role) => Icons[(int)role];
        public static bool HasRoom => HiredCount < MaxStaff;
        public static bool CanHire(StaffRole role) => HasRoom && Count(role) < MaxPerRole;
        public static bool CanSwitch(StaffMember m) => m != null && Count(m.Role == StaffRole.Cook ? StaffRole.Server : StaffRole.Cook) < MaxPerRole;

        /// <summary>일당: 능력치 합 3 → 250원, 9 → 670원, 15 → 1,090원.</summary>
        public static int WageFor(StaffMember m) => m == null ? 0 : 250 + (Mathf.Clamp(m.Total, 3, 15) - 3) * 70;

        /// <summary>능력치 하나 뽑기(1 흔함 · 3 가장 흔함 · 5 드묾).</summary>
        private static int RollStat() {
            float r = Random.value;
            return r < .14f ? 1 : r < .42f ? 2 : r < .74f ? 3 : r < .93f ? 4 : 5;
        }

        /// <summary>공고를 붙여 세 명을 새로 부릅니다(돈은 부르는 쪽에서). 전에 찾아온 사람들은 돌아가요.</summary>
        public static void Post() {
            if (_postDay != Today) { _postDay = Today; _postsToday = 0; }
            _postsToday++;
            Applicants.Clear();
            var used = new HashSet<string>();
            foreach (var m in Crew) used.Add(m.name);
            for (int i = 0; i < ApplicantCount; i++) {
                string name = null;
                for (int k = 0; k < 20 && (name == null || used.Contains(name)); k++) name = Pool[Random.Range(0, Pool.Length)];
                used.Add(name);
                var m = new StaffMember { id = _nextId++, name = name, pace = RollStat(), taste = RollStat(), charm = RollStat(), look = Random.Range(0, 64) };
                // 셋 중 하나는 꼭 쓸 만한 사람이 오게(능력치 합 9 이상).
                if (i == ApplicantCount - 1 && Applicants.TrueForAll(a => a.Total < 9)) {
                    while (m.Total < 9) {
                        if (m.pace <= m.taste && m.pace <= m.charm) m.pace++;
                        else if (m.taste <= m.charm) m.taste++;
                        else m.charm++;
                    }
                }
                Applicants.Add(m);
            }
            Changed?.Invoke();
        }

        /// <summary>찾아온 사람을 그 자리에 채용합니다. 나머지는 돌아가요.</summary>
        public static bool Hire(StaffMember applicant, StaffRole role) {
            if (applicant == null || !Applicants.Contains(applicant) || !CanHire(role)) return false;
            applicant.Role = role;
            Crew.Add(applicant);
            Applicants.Clear();
            Changed?.Invoke();
            return true;
        }

        public static bool Fire(StaffMember m) {
            if (m == null || !Crew.Remove(m)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>서빙 ↔ 주방 자리 바꾸기.</summary>
        public static bool Switch(StaffMember m) {
            if (m == null || !Crew.Contains(m) || !CanSwitch(m)) return false;
            m.Role = m.Role == StaffRole.Cook ? StaffRole.Server : StaffRole.Cook;
            Changed?.Invoke();
            return true;
        }

        public static void NewCampaign() {
            Crew.Clear();
            Applicants.Clear();
            _nextId = 1;
            _postsToday = 0;
            _postDay = -1;
            Changed?.Invoke();
        }

        /// <summary>저장용: 오늘 붙인 공고 수와 그 날짜(불러와도 값이 처음으로 돌아가지 않게).</summary>
        public static (int count, int day) SavePosts() => (_postsToday, _postDay);
        public static void RestorePosts(int count, int day) {
            _postsToday = Mathf.Max(0, count);
            _postDay = day > 0 ? day : -1;
        }

        public static StaffMember[] SaveCrew() => Crew.ConvertAll(m => m.Clone()).ToArray();
        public static StaffMember[] SaveApplicants() => Applicants.ConvertAll(m => m.Clone()).ToArray();

        /// <summary>
        /// 저장에서 되살립니다. 10차 전 저장(서빙 · 주방 인원 수만 있던 것)은 능력치 3 · 3 · 3인 알바로 옮겨요.
        /// </summary>
        public static void Restore(StaffMember[] crew, StaffMember[] applicants, int[] legacyCounts) {
            Crew.Clear();
            Applicants.Clear();
            _nextId = 1;
            if (crew != null && crew.Length > 0) {
                foreach (var m in crew) if (m != null) Crew.Add(Sanitize(m.Clone()));
            }
            else if (legacyCounts != null) {
                var names = new Queue<string>(Pool);
                for (int r = 0; r < 2 && r < legacyCounts.Length; r++)
                    for (int i = 0; i < Mathf.Clamp(legacyCounts[r], 0, MaxPerRole); i++)
                        Crew.Add(new StaffMember { name = names.Count > 0 ? names.Dequeue() : "알바", role = r, look = Crew.Count });
            }
            if (applicants != null) foreach (var m in applicants) if (m != null) Applicants.Add(Sanitize(m.Clone()));
            foreach (var m in Crew) m.id = _nextId++;
            foreach (var m in Applicants) m.id = _nextId++;
            Changed?.Invoke();
        }

        private static StaffMember Sanitize(StaffMember m) {
            m.pace = Mathf.Clamp(m.pace, 1, 5);
            m.taste = Mathf.Clamp(m.taste, 1, 5);
            m.charm = Mathf.Clamp(m.charm, 1, 5);
            m.role = Mathf.Clamp(m.role, 0, 1);
            if (string.IsNullOrEmpty(m.name)) m.name = "알바";
            return m;
        }

#if UNITY_EDITOR
        /// <summary>시험용: 서빙 s명 · 주방 c명(능력치 3 · 3 · 3)으로 맞춥니다.</summary>
        public static void TestSet(int servers, int cooks) => Restore(null, null, new[] { servers, cooks });
#endif
    }

    /// <summary>식당 안을 걸어 다니며 일하는 알바 한 명.</summary>
    public sealed class BbangHelper : MonoBehaviour {
        private enum Step { Idle, ToStation, Cooking, ToSource, ToGuest, ToPass }

        public StaffRole Role { get; private set; }
        public StaffMember Member { get; private set; }
        /// <summary>들고 있는 요리(주문이 이미 채워진 것으로 셉니다).</summary>
        public BbangDish Carrying { get; private set; }
        public BbangStation Station { get; private set; }
        public BbangGuest Guest { get; private set; }

        private BbangKitchen _kitchen;
        private SpriteRenderer _body;
        private Transform _carryView;
        private BbangDish _shown;
        private Vector2 _grid, _home, _goal;
        private List<Vector2> _path = new();
        private int _pathIndex;
        private float _reach, _timer, _thinkAt, _cookTotal;
        private MenuSO _menu;
        private Step _step;
        private float Speed => Member != null ? Member.Speed : 2.8f;

        public Vector2 Grid => _grid;
        /// <summary>시험용: 지금 단계 · 목표 · 경로.</summary>
        public string DebugState => $"{_step} goal={_goal.x:0.0},{_goal.y:0.0} path={_pathIndex}/{_path.Count}" +
            (_path.Count > 0 ? $" first={_path[0].x:0},{_path[0].y:0} end={_path[_path.Count - 1].x:0},{_path[_path.Count - 1].y:0}" : "");

        public void Init(BbangKitchen kitchen, StaffMember member, Sprite sprite, Vector2 home) {
            _kitchen = kitchen;
            Member = member;
            Role = member != null ? member.Role : StaffRole.Server;
            _home = _grid = _goal = home;
            _reach = .15f;
            gameObject.AddComponent<SortingGroup>();
            _body = new GameObject("Body").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = sprite;
            // 10차: 주방 알바는 머릿수건 + 앞치마, 서빙 알바는 조끼 + 나비넥타이 그림(요리사보다 조금 작게).
            _body.transform.localScale = Vector3.one * .86f;
            var juice = gameObject.AddComponent<BbangCharacterJuice>();
            juice.Configure(false);
            transform.position = BbangIso.World(_grid);
            _thinkAt = Time.time + Random.Range(.2f, .6f);
        }

        /// <summary>방을 새로 지었을 때 · 하루를 새로 시작할 때: 하던 일을 내려놓고 자리로.</summary>
        public void ResetTo(Vector2 home) {
            Drop();
            _home = _grid = _goal = home;
            _reach = .15f;
            _step = Step.Idle;
            _path.Clear();
            transform.position = BbangIso.World(_grid);
        }

        /// <summary>영업이 끝나면 들고 있던 것 · 맡은 조리대를 내려놓습니다.</summary>
        public void Drop() {
            if (Station != null && (_step == Step.ToStation || _step == Step.Cooking) && Station.Cooking == _menu) Station.CancelCooking();
            Carrying = null;
            Station = null;
            Guest = null;
            _menu = null;
            _step = Step.Idle;
            WalkTo(_home, .15f);
        }

        private void Update() {
            if (_kitchen == null) return;
            float dt = Time.deltaTime;
            switch (_step) {
                case Step.Idle:
                    FollowPath(dt);
                    if (Time.time >= _thinkAt) {
                        _thinkAt = Time.time + .35f;
                        if (_kitchen.Serving) {
                            if (Role == StaffRole.Cook) TryStartCooking();
                            else TryStartDelivery();
                        }
                    }
                    break;
                case Step.ToStation:
                    if (Station == null || Station.Cooking != _menu) { Drop(); break; }
                    if (FollowPath(dt)) { _step = Step.Cooking; _timer = 0f; }
                    break;
                case Step.Cooking:
                    if (Station == null || Station.Cooking != _menu) { Drop(); break; }
                    _timer += dt;
                    if (_body != null) _body.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 24f) * .015f, 0f, 0f);
                    if (_timer >= _cookTotal) FinishCooking();
                    break;
                case Step.ToPass:
                    if (FollowPath(dt)) PlaceOnPass();
                    break;
                case Step.ToSource:
                    if (FollowPath(dt)) PickUp();
                    break;
                case Step.ToGuest:
                    if (Guest == null || Guest.State != GuestState.Waiting || Guest.Order == null || Carrying == null || Guest.Order.Menu != Carrying.Menu) {
                        Retarget();
                        break;
                    }
                    if (FollowPath(dt)) {
                        var dish = Carrying;
                        var guest = Guest;
                        Carrying = null;
                        Guest = null;
                        _step = Step.Idle;
                        if (!_kitchen.ServeByHelper(guest, dish, this)) { Carrying = dish; Retarget(); break; }
                        WalkTo(_home, .15f);
                    }
                    break;
            }
            if (_step != Step.Cooking && _body != null) _body.transform.localPosition = Vector3.zero;
            transform.position = BbangIso.World(_grid);
            UpdateCarry();
        }

        // ── 주방 알바 ────────────────────────────────────────────────
        private void TryStartCooking() {
            if (Carrying != null) { GoToFreePass(); return; }
            var job = _kitchen.FindCookJob(this);
            if (job.station == null) return;
            if (!_kitchen.TakeForHelper(job.order.Menu)) return;
            Station = job.station;
            _menu = job.order.Menu;
            Station.BeginCooking(_menu);
            _cookTotal = (3.5f + Mathf.Clamp(_menu.tier, 1, 6) * .9f) * (Member != null ? Member.CookTime : 1f);
            _step = Step.ToStation;
            WalkTo(Station.UseGrid, .45f);
        }

        private void FinishCooking() {
            var s = Station;
            var menu = _menu;
            int stars = Member != null ? Member.RollStars() : Random.value < .7f ? 2 : 1;
            Station = null;
            _menu = null;
            if (s == null || menu == null) { _step = Step.Idle; return; }
            if (s.Kind == StationKind.Oven) {
                // 오븐 요리는 넣어 두고 손을 뗍니다(다 구워지면 서빙 알바나 요리사가 꺼냄).
                s.StartBake(menu, stars, Mathf.Max(5f, 10f - BbangRecipes.Mastery(menu) * .5f));
                _step = Step.Idle;
                WalkTo(_home, .15f);
                return;
            }
            s.CancelCooking();
            Carrying = new BbangDish(menu, stars);
            Vector3 at = s.TopWorld + new Vector3(0f, .3f, 0f);
            BbangWorldFx.Burst(at, 6, .16f);
            BbangWorldFx.FloatText(at + new Vector3(0f, .2f, 0f), Carrying.StarText);
            GoToFreePass();
        }

        private void GoToFreePass() {
            var pass = _kitchen.FreePass(this);
            if (pass == null) {
                // 배식대가 꽉 찼으면 직접 손님에게 가져다줍니다(없으면 들고 기다림).
                var guest = Carrying != null ? _kitchen.GuestFor(Carrying.Menu, this) : null;
                if (guest != null) { Guest = guest; _step = Step.ToGuest; WalkTo(guest.Table.Seat, 1.05f); return; }
                _step = Step.Idle;
                return;
            }
            Station = pass;
            _step = Step.ToPass;
            WalkTo(pass.UseGrid, .45f);
        }

        private void PlaceOnPass() {
            var pass = Station;
            Station = null;
            if (pass == null || pass.Dish != null || Carrying == null) { GoToFreePass(); return; }
            pass.SetDish(Carrying);
            Carrying = null;
            BbangSfx.Play("serve", .45f, .95f);
            _step = Step.Idle;
            WalkTo(_home, .15f);
        }

        // ── 서빙 알바 ────────────────────────────────────────────────
        private void TryStartDelivery() {
            if (Carrying != null) { Retarget(); return; }
            var job = _kitchen.FindDeliveryJob(this);
            if (job.source == null) return;
            Station = job.source;
            Guest = job.guest;
            _menu = job.source.Dish.Menu;
            _step = Step.ToSource;
            WalkTo(Station.UseGrid, .45f);
        }

        private void PickUp() {
            var s = Station;
            Station = null;
            if (s == null || s.Dish == null || s.Dish.Menu != _menu) { Guest = null; _step = Step.Idle; return; }
            if (s.Kind == StationKind.Oven) {
                if (s.Oven != OvenPhase.Ready && s.Oven != OvenPhase.Burnt) { Guest = null; _step = Step.Idle; return; }
                Carrying = s.TakeFromOven();
            }
            else {
                Carrying = s.Dish;
                s.SetDish(null);
            }
            BbangSfx.Play("pop", .5f);
            Retarget();
        }

        /// <summary>들고 있는 요리를 받을 손님을 (다시) 찾습니다. 없으면 배식대에 도로 올려 둡니다.</summary>
        private void Retarget() {
            if (Carrying == null) { Guest = null; _step = Step.Idle; WalkTo(_home, .15f); return; }
            var guest = Guest != null && Guest.State == GuestState.Waiting && Guest.Order != null && Guest.Order.Menu == Carrying.Menu
                ? Guest : _kitchen.GuestFor(Carrying.Menu, this);
            if (guest == null) {
                Guest = null;
                if (Role == StaffRole.Server) {
                    var pass = _kitchen.FreePass(this);
                    if (pass == null) { _step = Step.Idle; return; }
                    Station = pass;
                    _step = Step.ToPass;
                    WalkTo(pass.UseGrid, .45f);
                }
                else GoToFreePass();
                return;
            }
            Guest = guest;
            _step = Step.ToGuest;
            WalkTo(guest.Table.Seat, 1.05f);
        }

        // ── 걷기 ─────────────────────────────────────────────────────
        private void WalkTo(Vector2 goal, float reach) {
            _goal = goal;
            _reach = reach;
            var from = new Vector2Int(Mathf.RoundToInt(_grid.x), Mathf.RoundToInt(_grid.y));
            _path = _kitchen.FindPath(from, _kitchen.NearestFreeCell(goal));
            _pathIndex = 0;
        }

        /// <summary>경로를 따라 걷고, 마지막엔 목표 지점 가까이(reach)까지 곧장 다가갑니다. 닿으면 true.</summary>
        private bool FollowPath(float dt) {
            float step = Speed * dt;
            while (_pathIndex < _path.Count && step > 0f) {
                var target = _path[_pathIndex];
                if ((_goal - _grid).sqrMagnitude <= _reach * _reach) { _pathIndex = _path.Count; break; }
                Face(target);
                float d = Vector2.Distance(_grid, target);
                _grid = Vector2.MoveTowards(_grid, target, step);
                step -= d;
                if ((_grid - target).sqrMagnitude < .0001f) { _pathIndex++; continue; }
                return false;
            }
            if (_pathIndex < _path.Count) return false;
            step = Mathf.Max(step, 0f);
            float left = (_goal - _grid).magnitude;
            if (left <= _reach + .001f) return true;
            var to = _grid + (_goal - _grid).normalized * Mathf.Min(step, left - _reach);
            Face(to);
            _grid = to;
            return (_goal - _grid).magnitude <= _reach + .001f;
        }

        private void Face(Vector2 target) {
            float dx = BbangIso.World(target).x - BbangIso.World(_grid).x;
            if (Mathf.Abs(dx) > .0005f && _body != null) _body.flipX = dx < 0f;
        }

        private void UpdateCarry() {
            if (Carrying != _shown) {
                if (_carryView != null) Destroy(_carryView.gameObject);
                _carryView = null;
                _shown = Carrying;
                if (Carrying != null) _carryView = BbangDishView.Create(transform, Carrying, _kitchen.PlateSprite, 30, .8f);
            }
            if (_carryView != null)
                _carryView.localPosition = new Vector3(_body != null && _body.flipX ? -.22f : .22f, .38f, 0f);
        }
    }
}
