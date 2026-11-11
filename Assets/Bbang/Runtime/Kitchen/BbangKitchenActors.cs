using System.Collections.Generic;
using Bbang.FX;
using GameContent.Customers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Bbang.Kitchen {
    public enum OvenPhase { Idle, Baking, Ready, Burnt }
    /// <summary>14차: Rampage = 난동 중(요리사를 쫓아와 때리거나 물건을 던짐), Launched = 배트에 맞아 날아가는 중.</summary>
    public enum GuestState { Entering, Reading, Waiting, Eating, Leaving, Rampage, Launched }

    /// <summary>접시 + 음식 그림 한 벌.</summary>
    public static class BbangDishView {
        public static Transform Create(Transform parent, BbangDish dish, Sprite plate, int order, float scale = 1f) {
            var root = new GameObject("Dish").transform;
            root.SetParent(parent, false);
            // 음료는 접시 대신 잔에 담습니다. 잔 모양은 음료마다 다릅니다(긴잔 · 머그 · 와인잔 · 찻잔 · 병 · 칵테일잔 · 사발).
            if (dish != null && dish.Menu != null && dish.Menu.Station == KitchenStation.음료대) {
                var art = BbangCooking.Glass(dish.Menu.Glass);
                var g = new GameObject("Glass").AddComponent<SpriteRenderer>();
                g.transform.SetParent(root, false);
                g.sprite = art.Full;
                g.sortingOrder = order + 1;
                float gh = art.Full.rect.height / art.Full.pixelsPerUnit;
                float gs = .46f * scale / Mathf.Max(.01f, gh);
                g.transform.localScale = Vector3.one * gs;
                g.transform.localPosition = new Vector3(0f, -.14f * scale, 0f);
                if (dish.Burnt) g.color = new Color(.45f, .45f, .45f, 1f);
                if (dish.Menu.sprite != null) {
                    // 잔 옆에 붙인 작은 이름표(무슨 음료인지)
                    var tag = new GameObject("Tag").AddComponent<SpriteRenderer>();
                    tag.transform.SetParent(root, false);
                    tag.sprite = dish.Menu.sprite;
                    tag.sortingOrder = order + 2;
                    var ts = dish.Menu.sprite.bounds.size;
                    tag.transform.localScale = Vector3.one * (.17f * scale / Mathf.Max(.01f, Mathf.Max(ts.x, ts.y)));
                    tag.transform.localPosition = new Vector3(.2f * scale, -.08f * scale, 0f);
                }
                return root;
            }
            if (plate != null) {
                var p = new GameObject("Plate").AddComponent<SpriteRenderer>();
                p.transform.SetParent(root, false);
                p.sprite = plate;
                p.sortingOrder = order;
                p.transform.localScale = Vector3.one * .72f * scale;
            }
            if (dish != null && dish.Menu != null && dish.Menu.sprite != null) {
                var f = new GameObject("Food").AddComponent<SpriteRenderer>();
                f.transform.SetParent(root, false);
                f.sprite = dish.Menu.sprite;
                f.sortingOrder = order + 1;
                var size = dish.Menu.sprite.bounds.size;
                float s = .34f * scale / Mathf.Max(.01f, Mathf.Max(size.x, size.y));
                f.transform.localScale = Vector3.one * s;
                f.transform.localPosition = new Vector3(0f, .1f * scale, 0f);
                if (dish.Burnt) f.color = new Color(.3f, .3f, .3f, 1f);
            }
            return root;
        }
    }

    // ── 조리대 · 배식대 ───────────────────────────────────────────────
    public sealed class BbangStation : MonoBehaviour {
        public StationKind Kind { get; private set; }
        public string Label { get; private set; }
        public int Number { get; set; }
        public Vector2 UseGrid { get; private set; }
        public Vector3 TopWorld { get; private set; }
        public BbangDish Dish { get; private set; }
        public MenuSO Cooking { get; private set; }
        public OvenPhase Oven { get; private set; }
        public float BakeRemaining => Mathf.Max(0f, _bakeTotal - _bakeT);
        public float Bake01 => _bakeTotal > 0f ? Mathf.Clamp01(_bakeT / _bakeTotal) : 0f;
        public float Burn01 => Oven == OvenPhase.Ready ? Mathf.Clamp01(_readyT / BurnAfter) : Oven == OvenPhase.Burnt ? 1f : 0f;
        public const float BurnAfter = 8f;

        private BbangKitchen _kitchen;
        private Transform _dishView;
        private SpriteRenderer _tool;
        private Vector3 _toolBase;
        private BbangGlowLight _glow;
        private float _bakeT, _bakeTotal, _readyT, _fxAt;
        private int _bakeStars;
        private MenuSO _bakeMenu;

        public void Init(BbangKitchen kitchen, StationKind kind, string label, Vector2 useGrid, Vector3 center, float top, SpriteRenderer tool) {
            _kitchen = kitchen;
            Kind = kind;
            Label = label;
            UseGrid = useGrid;
            TopWorld = center + new Vector3(0f, top, 0f);
            _tool = tool;
            if (tool != null) _toolBase = tool.transform.localPosition;
            if (kind == StationKind.Oven)
                _glow = BbangLight.Create(transform, "Oven Glow", center + new Vector3(-.22f, .12f, 0f), 0f, 1.3f);
            if (kind == StationKind.Stove)
                _glow = BbangLight.Create(transform, "Stove Glow", TopWorld + new Vector3(0f, .1f, 0f), 0f, 1.2f);
        }

        public void SetDish(BbangDish dish) {
            Dish = dish;
            RefreshDish();
        }

        public void BeginCooking(MenuSO menu) => Cooking = menu;
        public void CancelCooking() => Cooking = null;

        public void StartBake(MenuSO menu, int stars, float seconds) {
            Cooking = menu;
            _bakeMenu = menu;
            _bakeStars = stars;
            _bakeT = 0f;
            _bakeTotal = seconds;
            _readyT = 0f;
            Oven = OvenPhase.Baking;
        }

        public BbangDish TakeFromOven() {
            var dish = Dish;
            Dish = null;
            Oven = OvenPhase.Idle;
            RefreshDish();
            return dish;
        }

        public void ClearAll() {
            Dish = null;
            Cooking = null;
            Oven = OvenPhase.Idle;
            _bakeMenu = null;
            RefreshDish();
        }

        private void RefreshDish() {
            if (_dishView != null) Destroy(_dishView.gameObject);
            _dishView = null;
            if (Dish == null || _kitchen == null) return;
            _dishView = BbangDishView.Create(transform, Dish, _kitchen.PlateSprite, 20, 1f);
            _dishView.position = TopWorld + new Vector3(Kind == StationKind.Oven ? -.05f : 0f, .02f, 0f);
        }

        private void Update() {
            float dt = Time.deltaTime;
            float t = Time.time;
            if (Kind == StationKind.Oven) UpdateOven(dt, t);
            bool busy = Cooking != null && Kind != StationKind.Oven;
            if (_tool != null) {
                float shake = busy ? Mathf.Sin(t * 30f) * .012f : 0f;
                _tool.transform.localPosition = _toolBase + new Vector3(shake, Mathf.Abs(shake) * .6f, 0f);
            }
            if (Kind == StationKind.Stove && _glow != null)
                _glow.intensity = Mathf.MoveTowards(_glow.intensity, busy ? .85f + Mathf.Sin(t * 17f) * .12f : 0f, dt * 3f);
            if (busy && t >= _fxAt) {
                _fxAt = t + (Kind == StationKind.Stove ? .16f : .35f);
                if (Kind == StationKind.Stove) {
                    BbangWorldFx.Dust(TopWorld + new Vector3(Random.Range(-.15f, .15f), .1f, 0f), .2f);
                    if (Random.value < .25f) BbangSfx.Play("sizzle", .35f, Random.Range(.9f, 1.1f));
                }
                else if (Kind == StationKind.Board && Random.value < .6f) BbangSfx.Play("chop", .35f, Random.Range(.9f, 1.15f));
            }
            if (_dishView != null) _dishView.position = TopWorld + new Vector3(0f, .02f + Mathf.Sin(t * 2.4f + Number) * .008f, 0f);
        }

        private void UpdateOven(float dt, float t) {
            switch (Oven) {
                case OvenPhase.Baking:
                    _bakeT += dt;
                    if (_glow != null) _glow.intensity = .55f + Mathf.Sin(t * 5f) * .12f;
                    if (_bakeT >= _bakeTotal) {
                        Oven = OvenPhase.Ready;
                        Cooking = null;
                        _readyT = 0f;
                        SetDish(new BbangDish(_bakeMenu, _bakeStars));
                        BbangSfx.Play("ding");
                        BbangWorldFx.FloatText(TopWorld + new Vector3(0f, .5f, 0f), "다 구워졌다!", true);
                        BbangWorldFx.Burst(TopWorld + new Vector3(0f, .2f, 0f), 8, .18f);
                    }
                    break;
                case OvenPhase.Ready:
                    _readyT += dt;
                    if (_glow != null) _glow.intensity = .9f + Mathf.Sin(t * 9f) * .25f;
                    if (_readyT >= BurnAfter && Dish != null) {
                        Oven = OvenPhase.Burnt;
                        Dish.Stars = 1;
                        Dish.Burnt = true;
                        RefreshDish();
                        BbangSfx.Play("fail", .7f);
                        BbangKitchen.Toast($"{Bbang.UI.BbangKo.IGa(Dish.Menu.DisplayName)} 타 버렸어요!", "flame", true);
                    }
                    break;
                case OvenPhase.Burnt:
                    if (_glow != null) _glow.intensity = .25f;
                    if (t >= _fxAt) {
                        _fxAt = t + .22f;
                        BbangWorldFx.Dust(TopWorld + new Vector3(Random.Range(-.2f, .2f), .15f, 0f), .3f);
                    }
                    break;
                default:
                    if (_glow != null) _glow.intensity = Mathf.MoveTowards(_glow.intensity, 0f, dt * 2f);
                    break;
            }
        }
    }

    // ── 요리사(플레이어) ──────────────────────────────────────────────
    public sealed partial class BbangChef : MonoBehaviour {
        private BbangKitchen _kitchen;
        private SpriteRenderer _body;
        private Vector2 _grid;
        private Transform _carry;
        private BbangDish _shown;
        private const float Radius = .27f, WalkSpeed = 2.7f, RunSpeed = 3.8f;

        public Vector2 Grid => _grid;
        public bool FacingLeft => _body != null && _body.flipX;

        /// <summary>식당을 넓힌 뒤처럼 바닥이 새로 깔렸을 때 요리사를 곧장 옮깁니다.</summary>
        public void Teleport(Vector2 grid) {
            _grid = grid;
            transform.position = BbangIso.World(_grid);
        }

        public void Init(BbangKitchen kitchen, Sprite sprite, Vector2 grid) {
            _kitchen = kitchen;
            _grid = grid;
            gameObject.AddComponent<SortingGroup>();
            _body = new GameObject("Body").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = sprite;
            transform.position = BbangIso.World(_grid);
            var juice = gameObject.AddComponent<BbangCharacterJuice>();
            juice.Configure(true);
            juice.RunningOverride = () => Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        }

        private void Update() {
            var kb = Keyboard.current;
            UpdateBrawlBody(Time.deltaTime);
            bool control = _kitchen != null && _kitchen.CanControl && kb != null;
            if (control) {
                Vector2 input = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (input.sqrMagnitude > 0f) {
                    input.Normalize();
                    bool run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                    float speed = run ? RunSpeed : WalkSpeed;
                    var world = new Vector3(input.x, input.y * .62f, 0f) * speed * Time.deltaTime;
                    Move(BbangIso.ToGrid(world));
                }
                if (kb.eKey.wasPressedThisFrame) _kitchen.Interact();
                if (kb.qKey.wasPressedThisFrame) _kitchen.DiscardHeld();
            }
            transform.position = BbangIso.World(_grid);
            UpdateCarry();
        }

        private void Move(Vector2 delta) {
            var next = _grid + delta;
            if (Free(next)) { _grid = next; return; }
            var alongX = new Vector2(_grid.x + delta.x, _grid.y);
            if (Mathf.Abs(delta.x) > 1e-5f && Free(alongX)) { _grid = alongX; return; }
            var alongY = new Vector2(_grid.x, _grid.y + delta.y);
            if (Mathf.Abs(delta.y) > 1e-5f && Free(alongY)) _grid = alongY;
        }

        private bool Free(Vector2 g) {
            int W = _kitchen.W, D = _kitchen.D;
            if (g.x < -.5f + Radius || g.y < -.5f + Radius || g.x > W - .5f - Radius || g.y > D - .5f - Radius) return false;
            int x0 = Mathf.FloorToInt(g.x - Radius + .5f), x1 = Mathf.FloorToInt(g.x + Radius + .5f);
            int y0 = Mathf.FloorToInt(g.y - Radius + .5f), y1 = Mathf.FloorToInt(g.y + Radius + .5f);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++) {
                    if (!_kitchen.IsBlocked(x, y)) continue;
                    var closest = new Vector2(Mathf.Clamp(g.x, x - .5f, x + .5f), Mathf.Clamp(g.y, y - .5f, y + .5f));
                    if ((g - closest).sqrMagnitude < Radius * Radius) return false;
                }
            return true;
        }

        private void UpdateCarry() {
            var held = _kitchen != null ? _kitchen.Held : null;
            if (held != _shown) {
                if (_carry != null) Destroy(_carry.gameObject);
                _carry = null;
                _shown = held;
                if (held != null) _carry = BbangDishView.Create(transform, held, _kitchen.PlateSprite, 30, .9f);
            }
            if (_carry != null)
                _carry.localPosition = new Vector3(FacingLeft ? -.24f : .24f, .43f + Mathf.Sin(Time.time * 8f) * .01f, 0f);
        }
    }

    // ── 손님 ─────────────────────────────────────────────────────────
    public sealed partial class BbangGuest : MonoBehaviour {
        public GuestState State { get; private set; }
        public KitchenTable Table { get; private set; }
        public BbangOrder Order { get; private set; }
        public CustomerDefinitionSO Definition { get; private set; }
        public CustomerSpecies Species => Definition != null ? Definition.species : CustomerSpecies.Pixel;
        public string DisplayName { get; private set; }
        public int Variant { get; private set; }
        public float PatienceMax { get; private set; }
        public float Patience { get; private set; }
        public float Patience01 => PatienceMax > 0f ? Mathf.Clamp01(Patience / PatienceMax) : 0f;
        public string Say { get; private set; } = "";
        public float SayUntil { get; private set; }
        public bool GaveUp { get; private set; }
        public BbangDish Meal { get; private set; }
        public string OrderLine { get; private set; }
        public float Meal01 => _mealTotal > 0f ? Mathf.Clamp01(_timer / _mealTotal) : 0f;
        public float ShakeAmount { get; private set; }
        public GuestTrait Trait { get; private set; }
        public Vector2 Grid => _grid;
        /// <summary>먹튀 중(식당 밖으로 뛰는 중).</summary>
        public bool Dashing { get; private set; }
        public bool Caught { get; private set; }
        /// <summary>수상한 손님이 나중에 낼(또는 떼먹을) 밥값.</summary>
        public int PendingPay { get; set; }
        public bool WillDash { get; set; }
        private bool _changedOrder;
        private float _grumbleAt;

        private BbangKitchen _kitchen;
        private SpriteRenderer _body;
        private BbangCharacterJuice _juice;
        private List<Vector2> _path = new();
        private int _pathIndex;
        private Vector2 _grid;
        private float _timer, _mealTotal, _alpha;
        private int _mood;
        private Transform _mealView;
        private const float Speed = 1.9f;

        /// <summary>머리 꼭대기 높이(발 기준, 월드). 10차: 몬스터 손님은 키가 제각각이라 말풍선 · 표시를 머리 위에 맞춥니다.</summary>
        public float HeadHeight {
            get {
                float top = 1.1f;
                if (_body != null && _body.sprite != null) {
                    var sp = _body.sprite;
                    top = (sp.rect.height - sp.pivot.y) / sp.pixelsPerUnit * _body.transform.localScale.y;
                }
                return top + (_juice != null ? _juice.Lift : 0f) + .08f;
            }
        }

        private Sprite _face, _happyFace;

        /// <summary>10차: 맛있게 먹을 때 · 기분 좋게 나갈 때는 웃는 얼굴.</summary>
        private void Smile(bool on) {
            if (_body == null) return;
            var want = on && _happyFace != null ? _happyFace : _face;
            if (want != null && _body.sprite != want) _body.sprite = want;
        }

        public void Init(BbangKitchen kitchen, Sprite sprite, Sprite happy, string displayName, int variant, CustomerDefinitionSO definition,
            KitchenTable table, BbangOrder order, float patience, List<Vector2> path, GuestTrait trait = GuestTrait.None) {
            _kitchen = kitchen;
            _face = sprite;
            _happyFace = happy;
            Trait = trait;
            DisplayName = displayName;
            Variant = variant;
            Definition = definition;
            Table = table;
            Order = order;
            PatienceMax = Patience = Mathf.Max(15f, patience);
            _path = path ?? new List<Vector2>();
            _grid = _kitchen.DoorCell;
            gameObject.AddComponent<SortingGroup>();
            _body = new GameObject("Body").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sprite = sprite;
            _body.color = new Color(1f, 1f, 1f, 0f);
            float size = Species == CustomerSpecies.Immuno ? 1.04f : Species == CustomerSpecies.Piker ? .94f : 1f;
            _body.transform.localScale = Vector3.one * size;
            _juice = gameObject.AddComponent<BbangCharacterJuice>();
            _juice.Configure(false);
            transform.position = BbangIso.World(_grid);
            var menu = order != null ? order.Menu : null;
            string[] lines = menu != null && menu.enemyChat != null && menu.enemyChat.Length > 0 ? menu.enemyChat
                : definition != null ? definition.orderDialogue : null;
            OrderLine = CustomerDefinitionSO.PickLine(lines, "{menu} 주세요.", menu);
            State = GuestState.Entering;
        }

        public void Speak(string line, float seconds = 2.6f) {
            if (string.IsNullOrEmpty(line)) return;
            Say = line;
            SayUntil = Time.time + seconds;
        }

        public void Nudge() => ShakeAmount = 1f;

        private void Update() {
            float dt = Time.deltaTime;
            ShakeAmount = Mathf.MoveTowards(ShakeAmount, 0f, dt * 3f);
            float targetAlpha = State == GuestState.Leaving && _pathIndex >= _path.Count ? 0f : 1f;
            _alpha = Mathf.MoveTowards(_alpha, targetAlpha, dt * 2.5f);
            if (_body != null) {
                _body.color = new Color(1f, 1f, 1f, _alpha);
                _body.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 40f) * ShakeAmount * .03f, 0f, 0f);
            }
            switch (State) {
                case GuestState.Entering:
                    if (FollowPath(dt)) Sit();
                    break;
                case GuestState.Reading:
                    _timer -= dt;
                    if (_timer <= 0f) {
                        State = GuestState.Waiting;
                        Patience = PatienceMax;
                        _kitchen.OnGuestOrdered(this);
                        Speak(OrderLine, 3.2f);
                    }
                    break;
                case GuestState.Waiting:
                    Patience -= dt;
                    int mood = Patience01 < .25f ? 2 : Patience01 < .5f ? 1 : 0;
                    if (mood > _mood) {
                        _mood = mood;
                        Speak(mood == 2 ? (Trait == GuestTrait.Impatient ? "지금 장난해요?!" : "아직인가요…?") : "음…", 2f);
                        if (mood == 2) BbangSfx.Play("warn", .45f);
                        Nudge();
                    }
                    // 재촉쟁이는 틈틈이 식탁을 두드립니다.
                    if (Trait == GuestTrait.Impatient && Time.time >= _grumbleAt) {
                        _grumbleAt = Time.time + Random.Range(5f, 8f);
                        if (Time.time >= SayUntil) Speak(Random.value < .5f ? "빨리 좀요!" : "배고파요!", 1.6f);
                        BbangSfx.Play("tick", .6f, .7f);
                        Nudge();
                    }
                    // 변덕쟁이는 아직 조리를 시작하지 않았으면 한 번 주문을 바꿉니다.
                    if (Trait == GuestTrait.Fickle && !_changedOrder && Patience01 < .62f && _kitchen.StatusOf(Order) == 0) {
                        _changedOrder = true;
                        if (_kitchen.TryChangeOrder(this)) {
                            Patience = Mathf.Min(PatienceMax, Patience + PatienceMax * .25f);
                            Nudge();
                        }
                    }
                    // 14차: 난동꾼은 주문하고 조금만 지나도(인내심 70%) 자리를 박차고 일어나 난동을 부립니다.
                    if (Trait == GuestTrait.Brawler && Patience01 < .7f) {
                        _kitchen.BeginRampage(this, null);
                        break;
                    }
                    if (Patience <= 0f) GiveUp();
                    break;
                case GuestState.Eating:
                    _timer -= dt;
                    if (_mealView != null) {
                        var food = _mealView.Find("Food");
                        if (food != null) food.localScale = Vector3.one * Mathf.Lerp(.25f, 1f, Meal01) * _foodScale;
                    }
                    if (_timer <= 0f) {
                        if (WillDash) {
                            // 수상한 손님: 계산하지 않고 문으로 내달립니다. 요리사가 E로 붙잡을 수 있어요.
                            Dashing = true;
                            Smile(false);
                            Speak("(후다닥!)", 1.6f);
                            Leave();
                            _kitchen.OnGuestDash(this);
                            break;
                        }
                        Speak(CustomerDefinitionSO.PickLine(Definition != null ? Definition.satisfiedDialogue : null, "잘 먹었습니다!"), 2f);
                        Leave();
                    }
                    break;
                case GuestState.Leaving:
                    if (FollowPath(dt * (Dashing && !Caught ? 2.4f : 1f)) && _alpha <= .01f) {
                        _kitchen.OnGuestLeft(this);
                        Destroy(gameObject);
                    }
                    break;
                case GuestState.Rampage:
                    UpdateRampage(dt);
                    break;
                case GuestState.Launched:
                    UpdateLaunched(dt);
                    return;
            }
            transform.position = BbangIso.World(_grid);
        }

        private float _foodScale = 1f;

        /// <summary>경로를 따라 걷습니다. 끝에 닿으면 true.</summary>
        private bool FollowPath(float dt) {
            if (_pathIndex >= _path.Count) return true;
            var target = _path[_pathIndex];
            var before = BbangIso.World(_grid);
            _grid = Vector2.MoveTowards(_grid, target, Speed * dt);
            var after = BbangIso.World(_grid);
            if (Mathf.Abs(after.x - before.x) > .0005f && _body != null) _body.flipX = after.x < before.x;
            if ((_grid - target).sqrMagnitude < .0001f) _pathIndex++;
            return _pathIndex >= _path.Count;
        }

        private void Sit() {
            _grid = Table.Seat;
            if (_body != null) _body.flipX = Table.FaceLeft;
            if (_juice != null) { _juice.Lift = .14f; _juice.ShadowScale = .8f; }
            State = GuestState.Reading;
            _timer = 1.8f;
            Speak("음… 뭘 먹을까", 1.6f);
        }

        private void GiveUp() {
            GaveUp = true;
            Smile(false);
            Speak(CustomerDefinitionSO.PickLine(Definition != null ? Definition.leavingDialogue : null, "다음에 올게요…"), 2.4f);
            _kitchen.OnGuestGaveUp(this);
            Leave();
        }

        /// <summary>먹튀하다 붙잡혔습니다. 이제 천천히 걸어 나갑니다.</summary>
        public void Catch() {
            Caught = true;
            Nudge();
            Speak("죄, 죄송해요… 여기 밥값이요.", 2.4f);
        }

        /// <summary>변덕쟁이가 주문을 바꿨을 때 말풍선 문구도 새 요리로.</summary>
        public void ChangeOrderLine(string line) {
            OrderLine = line;
            Speak(line, 3f);
        }

        /// <summary>주문을 받지 못하고(사과를 듣고) 조용히 떠납니다.</summary>
        public void SendAway(string line) {
            Speak(line, 2.4f);
            Leave();
        }

        public void ReceiveDish(BbangDish dish) {
            Meal = dish;
            State = GuestState.Eating;
            _mealTotal = _timer = Random.Range(5f, 7f);
            _mealView = BbangDishView.Create(Table.Top, dish, _kitchen.PlateSprite, 20, 1f);
            var food = _mealView.Find("Food");
            if (food != null) _foodScale = food.localScale.x;
            Speak(dish.Stars == 3 ? "우와, 맛있겠다!" : dish.Stars == 2 ? "괜찮네요." : dish.Burnt ? "좀 탔는데요…" : "음… 그럭저럭.", 2.2f);
            Smile(dish.Stars >= 2 && !dish.Burnt);
        }

        private void Leave() {
            State = GuestState.Leaving;
            if (_juice != null) { _juice.Lift = 0f; _juice.ShadowScale = 1f; }
            if (_mealView != null) Destroy(_mealView.gameObject, .4f);
            if (Table != null && Table.Guest == this) Table.Guest = null;
            _path = _kitchen.FindPath(new Vector2Int(Mathf.RoundToInt(_grid.x), Mathf.RoundToInt(_grid.y)), _kitchen.DoorCell);
            _pathIndex = 0;
        }
    }
}
