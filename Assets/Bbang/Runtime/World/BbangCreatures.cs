using System.Collections.Generic;
using System.Linq;
using Bbang.FX;
using Key._01.Scripts;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.World {
    /// <summary>베기 공격에 맞을 수 있는 대상(짐승 · 밤 그림자).</summary>
    public interface IBbangHittable {
        bool CanBeHit { get; }
        Vector3 HitPoint { get; }
        void TakeHit(int damage, Vector3 from);
    }

    /// <summary>살금살금 다가가 올가미(A/D) 미니게임으로 붙잡을 수 있는 대상.</summary>
    public interface IBbangCatchTarget {
        string HintName { get; }
        float Difficulty { get; }
        Transform transform { get; }
        ItemSO CatchDrop { get; }
        int CatchCount { get; }
        Sprite CatchIcon { get; }
        void SetHeld(bool held);
        bool Capture(PlayerInventory inventory);
        void Escape(Transform from);
    }

    /// <summary>짐승 한 종류의 성질.</summary>
    public sealed class CreatureSpecies {
        public string Id, Name;
        public int MeatId, BonusId = -1;
        public Biome[] Biomes;
        public int Hp = 3;
        public float WalkSpeed = 1.3f, FleeSpeed = 5.5f, Difficulty = .5f, Size = .8f, Weight = 1f;
        public bool Aggressive, CanCapture = true, Hops;
        public int CaptureMeat = 2, SlayMeat = 1;
        public int FromDay = 1;
    }

    /// <summary>
    /// 낮 숲의 짐승들. 9차: 올가미 포획(E)은 없애고 **좌클릭(또는 J)으로 때려서만** 잡습니다.
    /// 쓰러뜨리면 고기(보통 짐승 2개 · 악어 2개)와 덤(산양 우유)이 떨어지고, 가까이 가면 E 대신 마우스(좌클릭) 안내가 뜹니다.
    /// 한 대 맞은 짐승은 다쳐서 느리게 도망가 끝까지 쫓아가 잡을 수 있어요.
    /// </summary>
    public static class BbangCreatures {
        public static readonly CreatureSpecies[] All = {
            new() { Id = "pig", Name = "돼지", MeatId = 101, Hp = 2, WalkSpeed = 1.2f, FleeSpeed = 4.4f, Difficulty = .45f, Size = 1.15f, Weight = 3f,
                Biomes = new[] { Biome.Meadow, Biome.Flowers, Biome.Orchard, Biome.FarmPath, Biome.Forest } },
            new() { Id = "rabbit", Name = "뿔토끼", MeatId = 201, Hp = 1, WalkSpeed = 1.3f, FleeSpeed = 4.6f, Difficulty = .3f, Size = .85f, Hops = true, Weight = 2f,
                Biomes = new[] { Biome.Meadow, Biome.Flowers, Biome.Farm, Biome.FarmPath } },
            new() { Id = "pheasant", Name = "숲꿩", MeatId = 202, Hp = 1, WalkSpeed = 1.2f, FleeSpeed = 6.8f, Difficulty = .65f, Size = .95f, Weight = 1.5f, FromDay = 2,
                Biomes = new[] { Biome.Forest, Biome.Orchard } },
            new() { Id = "goat", Name = "산양", MeatId = 203, BonusId = 122, Hp = 3, WalkSpeed = 1.1f, FleeSpeed = 5f, Difficulty = .5f, Size = 1.25f, Weight = 1.4f,
                Biomes = new[] { Biome.Meadow, Biome.Snow } },
            new() { Id = "lizard", Name = "용암 도마뱀", MeatId = 204, Hp = 2, WalkSpeed = 1.7f, FleeSpeed = 6f, Difficulty = .7f, Size = 1.35f, Weight = 2f,
                Biomes = new[] { Biome.Ash, Biome.Basalt } },
            new() { Id = "frog", Name = "늪 개구리", MeatId = 205, Hp = 1, WalkSpeed = 1.1f, FleeSpeed = 4.6f, Difficulty = .35f, Size = .8f, Hops = true, Weight = 2f,
                Biomes = new[] { Biome.Swamp, Biome.Jungle } },
            new() { Id = "croc", Name = "악어", MeatId = 206, Hp = 5, WalkSpeed = .9f, FleeSpeed = 3.4f, Difficulty = 1f, Size = 1.9f, Aggressive = true, CanCapture = false,
                SlayMeat = 2, Weight = .8f, Biomes = new[] { Biome.Swamp } },
            new() { Id = "deer", Name = "서리 사슴", MeatId = 207, Hp = 3, WalkSpeed = 1.4f, FleeSpeed = 7.2f, Difficulty = .9f, Size = 1.45f, Weight = 1.5f,
                Biomes = new[] { Biome.Snow, Biome.Ice } },
            new() { Id = "snail", Name = "수정 달팽이", MeatId = 208, Hp = 2, WalkSpeed = .55f, FleeSpeed = 1.5f, Difficulty = .25f, Size = 1.05f, Weight = 2f,
                Biomes = new[] { Biome.Crystal } },
        };

        public static CreatureSpecies Find(string id) => All.FirstOrDefault(s => s.Id == id);

        private static readonly Dictionary<int, ItemSO> ItemCache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ItemCache.Clear();

        public static ItemSO Item(int id) {
            if (id < 0) return null;
            if (ItemCache.TryGetValue(id, out var cached) && cached != null) return cached;
            var settings = GameManager.Instance != null ? GameManager.Instance.Settings : Resources.Load<GameFlowSettingsSO>("Bbang/GameFlowSettings");
            var item = settings != null && settings.items != null ? settings.items.FirstOrDefault(i => i != null && i.itemID == id) : null;
            if (item != null) ItemCache[id] = item;
            return item;
        }

        /// <summary>이 땅(지형)에 사는 짐승 가운데 하나를 무게대로 고릅니다(없으면 null).</summary>
        public static CreatureSpecies Pick(Biome biome, int date, System.Func<float> random) {
            float total = 0f;
            foreach (var s in All) if (date >= s.FromDay && System.Array.IndexOf(s.Biomes, biome) >= 0) total += s.Weight;
            if (total <= 0f) return null;
            float roll = random() * total;
            foreach (var s in All) {
                if (date < s.FromDay || System.Array.IndexOf(s.Biomes, biome) < 0) continue;
                roll -= s.Weight;
                if (roll <= 0f) return s;
            }
            return null;
        }

        private static readonly Dictionary<string, Sprite[]> Frames = new();

        public static Sprite[] FramesOf(CreatureSpecies species) {
            if (Frames.TryGetValue(species.Id, out var frames) && frames != null && frames.Length > 0 && frames[0] != null) return frames;
            var list = new List<Sprite>();
            for (int i = 0; i < 3; i++) {
                var s = Resources.Load<Sprite>($"Bbang/Creatures/{species.Id}_{i}");
                if (s != null) list.Add(s);
            }
            frames = list.ToArray();
            Frames[species.Id] = frames;
            return frames;
        }
    }

    public sealed class BbangCreature : MonoBehaviour, IBbangHint, IBbangHintIcon, IBbangHittable, IBbangCatchTarget {
        private enum Mode { Wander, Idle, Flee, Chase, Windup, Lunge, Held, Hurt, Dead }

        public static readonly List<BbangCreature> Live = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLive() => Live.Clear();

        public CreatureSpecies Species { get; private set; }
        private BbangDayWorld _world;
        private SpriteRenderer _body, _shadow;
        private Sprite[] _frames;
        private Mode _mode;
        private Vector3 _target, _velocity;
        private float _modeUntil, _calmAt, _noticeAt, _thinkAt, _animT, _flash, _hitCooldown, _baseScale;
        private int _hp;
        private bool _wounded;
        private Transform _fleeFrom;

        public string HintName => Species != null ? Species.Name : "짐승";
        public string HintVerb => "때리기";
        public string HintIcon => Species != null && Species.Aggressive ? "warning" : "sword";
        public float Difficulty => Species != null ? Species.Difficulty : .5f;
        public bool Wary => Time.time < _calmAt || _mode == Mode.Flee || _mode == Mode.Chase || _mode == Mode.Lunge || _mode == Mode.Windup;
        public ItemSO CatchDrop => Species != null ? BbangCreatures.Item(Species.MeatId) : null;
        public int CatchCount => Species != null ? Species.CaptureMeat : 1;
        public Sprite CatchIcon => _frames != null && _frames.Length > 0 ? _frames[0] : null;
        public bool CanBeHit => _mode != Mode.Dead && isActiveAndEnabled;
        public Vector3 HitPoint => transform.position + new Vector3(0f, Species != null ? Species.Size * .22f : .3f, 0f);
        public bool IsDead => _mode == Mode.Dead;

        public static BbangCreature Spawn(BbangDayWorld world, CreatureSpecies species, Vector3 position, Transform parent) {
            var go = new GameObject("Creature · " + species.Name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var creature = go.AddComponent<BbangCreature>();
            creature.Build(world, species);
            return creature;
        }

        private void Build(BbangDayWorld world, CreatureSpecies species) {
            _world = world;
            Species = species;
            _hp = species.Hp;
            _frames = BbangCreatures.FramesOf(species);
            gameObject.AddComponent<SortingGroup>().sortingOrder = 0;
            _shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            _shadow.transform.SetParent(transform, false);
            _shadow.sprite = BbangPixelArt.Shadow;
            _shadow.sortingOrder = -60;
            _shadow.color = new Color(0f, 0f, 0f, .42f);
            _body = new GameObject("Body").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.spriteSortPoint = SpriteSortPoint.Pivot;
            _body.sprite = _frames.Length > 0 ? _frames[0] : BbangPixelArt.Crate;
            var sprite = _body.sprite;
            float native = sprite != null ? sprite.rect.height / sprite.pixelsPerUnit : 1f;
            _baseScale = species.Size / Mathf.Max(.01f, native);
            _body.transform.localScale = Vector3.one * _baseScale;
            float shadowW = Mathf.Clamp((sprite != null ? sprite.bounds.size.x * _baseScale : .8f) * .8f, .35f, 1.5f);
            _shadow.transform.localScale = new Vector3(shadowW, shadowW, 1f);
            int layer = LayerMask.NameToLayer("Interactable");
            var zone = new GameObject("Catch Zone");
            zone.transform.SetParent(transform, false);
            if (layer >= 0) zone.layer = layer;
            var circle = zone.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = .55f;
            circle.offset = new Vector2(0f, .15f);
            _target = transform.position;
            _mode = Mode.Idle;
            _modeUntil = Time.time + Random.Range(.5f, 2f);
        }

        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        private void OnDisable() => Live.Remove(this);

        // ── (예전 올가미 포획용. 9차부터 E로는 잡지 않아 부르는 곳이 없음) ──────────
        public void SetHeld(bool held) {
            if (_mode == Mode.Dead) return;
            _mode = held ? Mode.Held : Mode.Idle;
            _modeUntil = Time.time + .5f;
        }

        public bool Capture(PlayerInventory inventory) {
            SetHeld(false);
            var drop = CatchDrop;
            if (drop == null || inventory == null) return false;
            int count = CatchCount;
            if (!inventory.AddItem(drop, count)) {
                SetHeld(true);
                var hud = GameFlowHUD.Instance;
                if (hud == null || !hud.OfferBagSwap(drop, count, () => FinishCapture(inventory, drop, count), () => Escape(inventory.transform))) {
                    GameManager.Instance?.Notify("가방이 가득 찼어요. 식당에서 재료를 보관한 뒤 다시 오세요.");
                    Escape(inventory.transform);
                }
                return false;
            }
            FinishCapture(inventory, drop, count);
            return true;
        }

        private void FinishCapture(PlayerInventory inventory, ItemSO drop, int count) {
            if (this == null) return;
            MinigameManager.Gain(drop);
            string line = $"{Bbang.UI.BbangKo.EulReul(Species.Name)} 붙잡아 {drop.DisplayName} {count}개를 얻었어요.";
            var bonus = BbangCreatures.Item(Species.BonusId);
            if (bonus != null) {
                if (inventory.AddItem(bonus, 1)) line += $" {bonus.DisplayName}도 한 병!";
                else BbangDroppedItem.Drop(bonus, transform.position + new Vector3(.5f, -.2f, 0f));
            }
            GameManager.Instance?.Notify(line);
            BbangWorldFx.Burst(transform.position + Vector3.up * .4f, 10);
            BbangWorldFx.FloatText(transform.position + Vector3.up * .6f, $"+{count} {drop.DisplayName}", true);
            BbangSfx.Play("success", .7f);
            Destroy(gameObject);
        }

        public void Escape(Transform from) {
            if (_mode == Mode.Dead) return;
            _calmAt = Time.time + 5f;
            StartFlee(from, 2.6f);
        }

        // ── 베기 ─────────────────────────────────────────────────────
        public void TakeHit(int damage, Vector3 from) {
            if (_mode == Mode.Dead || Time.time < _hitCooldown) return;
            _hitCooldown = Time.time + .12f;
            _hp -= Mathf.Max(1, damage);
            _flash = 1f;
            _wounded = true;
            Vector3 away = transform.position - from;
            away.z = 0f;
            if (away.sqrMagnitude < .001f) away = Vector3.right;
            _velocity = away.normalized * 4.5f;
            BbangSfx.Play("hit", .9f, Random.Range(.9f, 1.1f));
            BbangWorldFx.Burst(HitPoint, 6, .12f);
            if (_hp <= 0) { Die(from); return; }
            BbangWorldFx.FloatText(HitPoint + Vector3.up * .3f, "!", true);
            _calmAt = Time.time + 6f;
            if (Species.Aggressive) { _mode = Mode.Hurt; _modeUntil = Time.time + .35f; }
            else { _mode = Mode.Hurt; _modeUntil = Time.time + .25f; _fleeFrom = _world != null ? _world.Player : null; }
        }

        private void Die(Vector3 from) {
            _mode = Mode.Dead;
            _modeUntil = Time.time + .45f;
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            var meat = BbangCreatures.Item(Species.MeatId);
            int count = Species.CanCapture ? Mathf.Max(Species.CaptureMeat, Species.SlayMeat) : Species.SlayMeat;
            if (meat != null) BbangDroppedItem.Drop(meat, transform.position + new Vector3(0f, -.05f, 0f), count);
            var bonus = BbangCreatures.Item(Species.BonusId);
            if (bonus != null) BbangDroppedItem.Drop(bonus, transform.position + new Vector3(.45f, -.15f, 0f), 1);
            BbangWorldFx.Burst(HitPoint, 14, .2f);
            BbangWorldFx.FloatText(HitPoint + Vector3.up * .3f, meat != null ? $"{meat.DisplayName} 툭!" : "쓰러졌다", true);
            BbangSfx.Play("stamp", .6f, 1.2f);
        }

        // ── 움직임 ───────────────────────────────────────────────────
        private void StartFlee(Transform from, float seconds) {
            _fleeFrom = from;
            _mode = Mode.Flee;
            _modeUntil = Time.time + seconds;
        }

        private bool Walkable(Vector3 p) {
            if (_world == null || _world.Data == null) return true;
            var c = _world.WorldToCell(p);
            return _world.Data.IsOpen(c.x, c.y);
        }

        private void MoveToward(Vector3 goal, float speed, float dt) {
            Vector3 d = goal - transform.position;
            d.z = 0f;
            if (d.sqrMagnitude < .0025f) return;
            Vector3 step = d.normalized * speed * dt;
            if (step.sqrMagnitude > d.sqrMagnitude) step = d;
            Vector3 next = transform.position + step;
            if (Walkable(next)) transform.position = next;
            else {
                // 막히면 옆으로 비껴 봅니다.
                Vector3 side = new Vector3(-step.y, step.x, 0f);
                if (Walkable(transform.position + side)) transform.position += side;
                else _target = transform.position;
            }
            if (Mathf.Abs(step.x) > .0005f) _body.flipX = step.x < 0f;
        }

        private void Update() {
            if (Species == null || _body == null) return;
            float dt = Time.deltaTime;
            var game = GameManager.Instance;
            var player = _world != null ? _world.Player : null;
            float distance = player != null ? ((Vector2)(player.position - transform.position)).magnitude : 99f;
            bool paused = game != null && game.IsGamePaused;
            if (paused) return;

            // 넉백
            if (_velocity.sqrMagnitude > .01f) {
                Vector3 next = transform.position + _velocity * dt;
                if (Walkable(next)) transform.position = next;
                _velocity = Vector3.MoveTowards(_velocity, Vector3.zero, dt * 18f);
            }

            float speed = 0f;
            switch (_mode) {
                case Mode.Dead: {
                    float k = Mathf.Clamp01((_modeUntil - Time.time) / .45f);
                    _body.color = new Color(1f, 1f, 1f, k);
                    _body.transform.localScale = new Vector3(_baseScale * (1f + (1f - k) * .3f), _baseScale * k, 1f);
                    _shadow.color = new Color(0f, 0f, 0f, .42f * k);
                    if (Time.time >= _modeUntil) Destroy(gameObject);
                    return;
                }
                case Mode.Held:
                    Animate(0f, dt);
                    return;
                case Mode.Hurt:
                    if (Time.time >= _modeUntil) {
                        if (Species.Aggressive && player != null) { _mode = Mode.Chase; _modeUntil = Time.time + 6f; }
                        else StartFlee(player, 3f);
                    }
                    break;
                case Mode.Flee: {
                    // 한 대 맞은 짐승은 다쳐서 느리게 달아납니다(끝까지 쫓아가 잡을 수 있게).
                    speed = Species.FleeSpeed * (_wounded ? .5f : 1f);
                    Vector3 away = _fleeFrom != null ? transform.position - _fleeFrom.position : (Vector3)Random.insideUnitCircle.normalized;
                    away.z = 0f;
                    MoveToward(transform.position + away.normalized * 2f, speed, dt);
                    if (Time.time >= _modeUntil) { _mode = Mode.Idle; _modeUntil = Time.time + Random.Range(.6f, 1.6f); }
                    break;
                }
                case Mode.Chase:
                    if (player == null || Time.time >= _modeUntil || distance > 9f) { _mode = Mode.Idle; _modeUntil = Time.time + 1.5f; break; }
                    speed = Species.FleeSpeed * .8f;
                    MoveToward(player.position, speed, dt);
                    if (distance < 1.1f) { _mode = Mode.Windup; _modeUntil = Time.time + .45f; }
                    break;
                case Mode.Windup:
                    // 웅크렸다가(떨림) 달려듭니다: 이때 옆으로 피하거나 먼저 베세요.
                    _body.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 60f) * .03f, 0f, 0f);
                    if (Time.time >= _modeUntil) {
                        _body.transform.localPosition = Vector3.zero;
                        _mode = Mode.Lunge;
                        _modeUntil = Time.time + .3f;
                        if (player != null) {
                            Vector3 dir = player.position - transform.position;
                            dir.z = 0f;
                            _velocity = dir.normalized * 7f;
                        }
                    }
                    break;
                case Mode.Lunge:
                    if (player != null && distance < .55f) HurtPlayer();
                    if (Time.time >= _modeUntil) { _mode = Mode.Chase; _modeUntil = Time.time + 4f; _calmAt = Time.time + 3f; }
                    break;
                case Mode.Idle:
                    if (Time.time >= _modeUntil) {
                        _mode = Mode.Wander;
                        for (int i = 0; i < 6; i++) {
                            var p = transform.position + (Vector3)(Random.insideUnitCircle * 3.5f);
                            if (Walkable(p)) { _target = p; break; }
                        }
                        _modeUntil = Time.time + Random.Range(2.5f, 5f);
                    }
                    break;
                case Mode.Wander:
                    speed = Species.WalkSpeed;
                    MoveToward(_target, speed, dt);
                    if (((Vector2)(_target - transform.position)).sqrMagnitude < .04f || Time.time >= _modeUntil) {
                        _mode = Mode.Idle;
                        _modeUntil = Time.time + Random.Range(1f, 3f);
                    }
                    break;
            }
            if (_mode != Mode.Hurt) Sense(player, distance);
            Animate(speed, dt);
        }

        /// <summary>플레이어를 느끼는 방식: 달려오면 도망(사나운 짐승은 달려듦), 걸어서 가까이 오면 "?".</summary>
        private void Sense(Transform player, float distance) {
            if (player == null || Time.time < _thinkAt) return;
            _thinkAt = Time.time + .15f;
            var game = GameManager.Instance;
            if (Species.Aggressive) {
                if ((_mode == Mode.Idle || _mode == Mode.Wander) && distance < 4f) {
                    _mode = Mode.Chase;
                    _modeUntil = Time.time + 6f;
                    BbangWorldFx.FloatText(HitPoint + Vector3.up * .4f, "!!", true);
                    BbangSfx.Play("warn", .45f, .8f);
                }
                return;
            }
            if (_mode == Mode.Flee || _mode == Mode.Held) return;
            var move = _world != null && _world.PlayerComponent != null ? _world.PlayerComponent.MovementCompo : null;
            bool running = move != null && move.IsRunning;
            float mul = _world != null && _world.Modifier != null ? _world.Modifier.StartleMultiplier : 1f;
            bool night = game != null && game.IsNight;
            if (running && distance < 3.6f * mul || distance < .42f || night && distance < 2.2f) {
                if (!Wary) BbangWorldFx.FloatText(HitPoint + Vector3.up * .4f, "!", true);
                _calmAt = Time.time + 2.5f;
                StartFlee(player, 2.2f);
            }
            else if (!Wary && distance < 1.8f && Time.time >= _noticeAt) {
                _noticeAt = Time.time + 4f;
                BbangWorldFx.FloatText(HitPoint + Vector3.up * .4f, "?", false);
            }
        }

        private void HurtPlayer() {
            var p = _world != null ? _world.PlayerComponent : null;
            if (p == null || p.HealthCompo == null || p.HealthCompo.IsDead || p.HealthCompo.IsInvincible) return;
            p.HealthCompo.TakeDamage(14, transform.position);
            BbangSfx.Play("hit", 1f, .7f);
            _mode = Mode.Idle;
            _modeUntil = Time.time + 1.2f;
            _velocity = -_velocity * .3f;
        }

        private void Animate(float speed, float dt) {
            bool moving = speed > .05f;
            if (moving) _animT += dt * (1.5f + speed * 1.6f);
            if (_frames != null && _frames.Length > 0) {
                int frame = moving && _frames.Length > 1 ? 1 + Mathf.FloorToInt(_animT) % (_frames.Length - 1) : 0;
                _body.sprite = _frames[Mathf.Clamp(frame, 0, _frames.Length - 1)];
            }
            float hop = Species.Hops && moving ? Mathf.Abs(Mathf.Sin(_animT * Mathf.PI)) * .16f : moving ? Mathf.Abs(Mathf.Sin(_animT * Mathf.PI)) * .03f : 0f;
            if (_mode != Mode.Windup) _body.transform.localPosition = new Vector3(0f, hop, 0f);
            float breathe = moving ? 0f : Mathf.Sin(Time.time * 2.2f + GetInstanceID()) * .015f;
            float squash = _mode == Mode.Windup ? .12f : 0f;
            _body.transform.localScale = new Vector3(_baseScale * (1f + breathe + squash), _baseScale * (1f - breathe - squash), 1f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 5f);
            float c = 1f - _flash * .75f;
            _body.color = new Color(c, c, c, 1f);
            _shadow.transform.localScale = new Vector3(_shadow.transform.localScale.x, _shadow.transform.localScale.x * (1f - hop), 1f);
        }
    }
}
