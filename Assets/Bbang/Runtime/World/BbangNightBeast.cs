using System.Collections.Generic;
using Bbang.FX;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 15차: 자정(밤 3단계)에 나타나 끝까지 쫓아오는 밤 짐승. 예전엔 팀 폴더의 임시 돼지 그림(Pig Imsi sprite)에
    /// 물리 몸(Rigidbody2D)이라 무섭지 않았고, 나무 · 울타리 · 소품에 걸리면 그 자리에서 버둥거리며 못 움직였어요.
    /// - 그림: 등뼈를 따라 털이 솟은 검은 짐승(흰 눈 · 이빨 · 엄니). 눈은 밤 어둠 위에 따로 떠서 빛나요(Resources/Bbang/Creatures/nightbeast_*).
    /// - 움직임: 물리 몸 없이 걸을 수 있는 땅 칸만 밟아요. 막히면 칸 길찾기로 돌아오고, 그래도 오래 못 다가오면
    ///   어둠 속으로 스며들었다가 플레이어 근처 다른 곳에서 다시 올라와요. 플레이어를 밀지 않으니 울타리에 끼울 일도 없어요.
    /// - 공격(예전 그대로): 다가와 → 웅크리며 부르르(0.6초 예고) → 일직선 돌진 → 숨 고르기. 옆으로 비키면 피해요.
    /// - 등불(F) 빛에 닿으면 움찔 달아나고, 좌클릭으로 맞으면 멈칫 물러나요.
    /// - 16차: 체력 600(예전 6의 100배). 맞으면 머리 위에 체력 막대가 보이고, 멈칫은 2.5초에 한 번만(연달아 베어 묶어 두지 못하게).
    ///   체력이 다하면 쓰러져 칠흑 고기 하나와 그림자 먹물 셋을 떨어뜨려요. 그 밤에 스며들었다 다시 올라와도 깎인 체력은 그대로예요.
    /// - 등불이 켜진 안전지대(식당 · 정류장 · 찾은 장소) 안으로는 들어오지 않아요.
    /// </summary>
    public sealed class BbangNightBeast : MonoBehaviour, IBbangHittable {
        public static BbangNightBeast Current { get; private set; }

        private enum Mode { Rise, Approach, WindUp, Charge, Recover, Flinch, Flee, Sink }

        private const float Height = 1.7f;
        private const float ChargeRange = 2.8f, WindUpTime = .6f, ChargeDistance = 3.8f, RecoverTime = 1.1f;
        private const int Damage = 12;
        public const int MaxHp = 600;
        private const float FlinchCooldown = 2.5f;

        private BbangDayWorld _world;
        private BbangNightfall _night;
        private SpriteRenderer _body, _eyes, _shadow;
        private Sprite[] _frames, _eyeFrames;
        private float _scale;
        private Mode _mode;
        private float _timer, _animT, _alpha, _flash, _pathAt, _checkAt, _checkDist, _growlAt;
        private Vector3 _chargeDir, _chargeFrom, _fleeFrom, _wobble;
        private bool _hitThisCharge, _facingLeft;
        private int _hp = MaxHp;
        private float _flinchReadyAt;
        private BbangHpBar _bar;
        private bool _dying;
        public int Hp => _hp;
        private readonly List<Vector3> _path = new();

        public bool CanBeHit => isActiveAndEnabled && !_dying && _alpha > .5f && _mode != Mode.Sink && _mode != Mode.Flee;
        public Vector3 HitPoint => transform.position + new Vector3(0f, Height * .42f, 0f);

        public static BbangNightBeast Spawn(BbangDayWorld world, Vector3 position) {
            if (Current != null && Current._mode != Mode.Sink) return Current;
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("Night Beast");
            go.transform.position = position;
            var beast = go.AddComponent<BbangNightBeast>();
            beast.Build(world);
            return beast;
        }

        private void Build(BbangDayWorld world) {
            Current = this;
            _world = world;
            _night = world.Nightfall;
            _frames = Load("nightbeast_");
            _eyeFrames = Load("nightbeast_eyes_");
            _shadow = Part("Shadow", BbangPixelArt.Shadow, -60);
            _shadow.transform.localScale = new Vector3(2.1f, 1.3f, 1f);
            _body = Part("Body", _frames.Length > 0 ? _frames[0] : BbangPixelArt.Crate, 0);
            _body.spriteSortPoint = SpriteSortPoint.Pivot;
            // 눈은 밤 어둠(3990) 위에 그려 멀리서도 두 점이 번뜩여요.
            _eyes = Part("Eyes", _eyeFrames.Length > 0 ? _eyeFrames[0] : null, 3995);
            var sprite = _body.sprite;
            float native = sprite != null ? sprite.rect.height / sprite.pixelsPerUnit : 1f;
            _scale = Height / Mathf.Max(.01f, native);
            _body.transform.localScale = _eyes.transform.localScale = Vector3.one * _scale;
            _mode = Mode.Rise;
            _timer = .9f;
            _alpha = 0f;
            _checkAt = Time.time + 2.5f;
            _checkDist = 999f;
            Apply(0f);
            BbangSfx.Play("growl", .9f, .8f);
        }

        private static Sprite[] Load(string prefix) {
            var list = new List<Sprite>();
            for (int i = 0; i < 3; i++) {
                var s = Resources.Load<Sprite>("Bbang/Creatures/" + prefix + i);
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        private SpriteRenderer Part(string name, Sprite sprite, int order) {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        private void OnDestroy() {
            if (Current == this) Current = null;
        }

        // ── 맞기 · 겁먹기 ─────────────────────────────────────────────
        public void TakeHit(int damage, Vector3 from) {
            if (!CanBeHit) return;
            _hp -= Mathf.Max(1, damage);
            _flash = 1f;
            BbangWorldFx.Burst(HitPoint, 8, .18f);
            BbangSfx.Play("hit", .9f, .7f);
            if (_bar == null) _bar = BbangHpBar.Attach(transform, new Vector3(0f, Height + .3f, 0f), 1.6f);
            _bar.Set(_hp / (float)MaxHp);
            if (_hp <= 0) { Die(); return; }
            // 돌진 중이거나 방금 멈칫했으면 그대로(체력만 깎여요).
            if (_mode == Mode.Charge || _mode == Mode.WindUp || Time.time < _flinchReadyAt) return;
            _flinchReadyAt = Time.time + FlinchCooldown;
            _mode = Mode.Flinch;
            _timer = .45f;
            _fleeFrom = from;
        }

        /// <summary>16차: 체력이 다하면 쓰러져 칠흑 고기 · 그림자 먹물을 떨어뜨리고 어둠으로 녹아내려요.</summary>
        private void Die() {
            _dying = true;
            _mode = Mode.Sink;
            _timer = 99f;
            BbangSfx.Play("growl", 1f, .6f);
            BbangSfx.Play("stamp", .8f, .8f);
            BbangWorldFx.Burst(HitPoint, 24, .3f);
            BbangCameraShake.Kick(.12f);
            var meat = BbangCreatures.Item(BbangNightfall.BeastMeatId);
            var ink = BbangCreatures.Item(BbangNightfall.ShadowInkId);
            if (meat != null) BbangDroppedItem.Drop(meat, transform.position + new Vector3(0f, -.05f, 0f), 1);
            if (ink != null) BbangDroppedItem.Drop(ink, transform.position + new Vector3(.6f, -.2f, 0f), 3);
            BbangWorldFx.FloatText(HitPoint + Vector3.up * .6f, meat != null ? $"{meat.DisplayName} 툭!" : "쓰러졌다", true);
        }

        /// <summary>등불 빛에 닿거나 많이 맞으면 달아나요(seconds가 크면 그대로 사라짐).</summary>
        public void Scare(Vector3 from, float seconds) {
            if (_mode == Mode.Sink) return;
            _mode = Mode.Flee;
            _timer = seconds;
            _fleeFrom = from;
            BbangSfx.Play("growl", .5f, 1.4f);
        }

        // ── 매 프레임 ───────────────────────────────────────────────
        private void Update() {
            var game = GameManager.Instance;
            if (_world == null || _night == null || _world.Player == null || game == null) { Destroy(gameObject); return; }
            if (game.IsGamePaused) return;
            float dt = Time.deltaTime;
            // 밤이 끝나거나 탐험이 끝나면 조용히 사라져요.
            if (!game.IsNight || game.Phase != DailyPhase.Exploration) {
                if (_mode != Mode.Sink) { _mode = Mode.Sink; _timer = 99f; }
            }
            var player = _world.Player.position;
            Vector3 pos = transform.position;
            Vector2 toPlayer = player - pos;
            float dist = toPlayer.magnitude;
            bool safe = _night.PlayerSafe;
            var health = _world.PlayerComponent != null ? _world.PlayerComponent.HealthCompo : null;
            bool dead = health == null || health.IsDead;
            float speed = 0f;
            _wobble = Vector3.zero;

            switch (_mode) {
                case Mode.Rise:
                    _timer -= dt;
                    if (_timer <= 0f) { _mode = Mode.Approach; _pathAt = 0f; }
                    break;
                case Mode.Approach: {
                    if (dead) break;
                    if (_night.IsLit(pos, .2f)) { Scare(player, 1.6f); break; }
                    if (safe) { speed = 0f; break; }
                    if (dist <= ChargeRange && ClearLine(pos, player)) {
                        _mode = Mode.WindUp;
                        _timer = WindUpTime;
                        _chargeDir = toPlayer.normalized;
                        BbangWorldFx.FloatText(transform.position + Vector3.up * (Height + .1f), "!", true);
                        BbangSfx.Play("growl", .9f, Random.Range(.85f, 1f));
                        break;
                    }
                    speed = _night.ChaseSpeed * 1.15f;
                    Chase(player, speed, dt);
                    WatchProgress(dist, player);
                    break;
                }
                case Mode.WindUp:
                    _timer -= dt;
                    // 웅크리며 부르르 떨어요(예고). 마지막 순간 전까지는 조준이 플레이어를 조금 따라가요.
                    _wobble = new Vector3(Mathf.Sin(Time.time * 70f) * .05f, 0f, 0f) - _chargeDir * .1f * (1f - _timer / WindUpTime);
                    if (_timer > WindUpTime * .35f && toPlayer.sqrMagnitude > .001f)
                        _chargeDir = Vector3.Slerp(_chargeDir, toPlayer.normalized, dt * 4f).normalized;
                    Face(_chargeDir.x);
                    if (_timer <= 0f) {
                        _mode = Mode.Charge;
                        _chargeFrom = pos;
                        _hitThisCharge = false;
                        BbangSfx.Play("whoosh", .8f, 1.3f);
                    }
                    break;
                case Mode.Charge: {
                    speed = Mathf.Max(9f, _night.ChaseSpeed * 3f);
                    Vector3 next = pos + _chargeDir * speed * dt;
                    bool blocked = !Walkable(next, player) || _night.IsLit(next, .2f);
                    if (!blocked) transform.position = next;
                    if (!_hitThisCharge && !dead && ((Vector2)(player - transform.position)).magnitude < .85f && !safe) {
                        _hitThisCharge = true;
                        _night.HitPlayerBy(transform.position, Damage, "짐승에게 들이받혀");
                    }
                    if (blocked || _hitThisCharge || ((Vector2)(transform.position - _chargeFrom)).magnitude >= ChargeDistance) {
                        if (blocked) { BbangSfx.Play("thud", .6f, .8f); BbangCameraShake.Kick(.05f); }
                        _mode = Mode.Recover;
                        _timer = RecoverTime;
                    }
                    break;
                }
                case Mode.Recover: {
                    _timer -= dt;
                    // 들이받은 뒤엔 플레이어 위에 겹쳐 서 있지 않게 조금 물러나 숨을 골라요.
                    if (_timer > RecoverTime - .5f && dist < 1.8f) {
                        Vector3 away = pos - player; away.z = 0f;
                        if (away.sqrMagnitude < .001f) away = -_chargeDir;
                        Vector3 next = pos + away.normalized * 2.6f * dt;
                        if (Walkable(next, player)) transform.position = next;
                        Face(-away.x);
                    }
                    if (_timer <= 0f) { _mode = Mode.Approach; _pathAt = 0f; }
                    break;
                }
                case Mode.Flinch: {
                    _timer -= dt;
                    Vector3 away = pos - _fleeFrom; away.z = 0f;
                    if (away.sqrMagnitude < .001f) away = Vector3.right;
                    Vector3 next = pos + away.normalized * 2.4f * dt;
                    if (Walkable(next, player)) transform.position = next;
                    if (_timer <= 0f) { _mode = Mode.Approach; _pathAt = 0f; }
                    break;
                }
                case Mode.Flee: {
                    _timer -= dt;
                    Vector3 away = pos - _fleeFrom; away.z = 0f;
                    if (away.sqrMagnitude < .001f) away = Random.insideUnitCircle;
                    speed = 5.5f;
                    Vector3 next = pos + away.normalized * speed * dt;
                    if (Walkable(next, player)) transform.position = next;
                    else { var side = new Vector3(-away.y, away.x, 0f).normalized * speed * dt; if (Walkable(pos + side, player)) transform.position = pos + side; }
                    Face(away.x);
                    // 한참 멀어지면(또는 많이 맞았으면) 어둠 속으로 사라졌다가, 겁만 먹은 거라면 다시 쫓아와요.
                    if (_timer <= 0f) { _mode = Mode.Approach; _pathAt = 0f; }
                    else if (_timer > 50f && dist > 9f) { _mode = Mode.Sink; _timer = 99f; }
                    break;
                }
                case Mode.Sink:
                    // 스며들어 사라지기: 알파가 0이 되면(아래) 다시 올라오거나 끝납니다.
                    break;
            }

            // 알파: 올라올 때 · 스며들 때 천천히
            float targetAlpha = _mode == Mode.Sink ? 0f : _mode == Mode.Rise ? 1f : 1f;
            _alpha = Mathf.MoveTowards(_alpha, targetAlpha, dt * (_mode == Mode.Sink ? 1.4f : 1.2f));
            if (_mode == Mode.Sink && _alpha <= 0f) {
                bool gone = _timer > 50f || !game.IsNight || game.Phase != DailyPhase.Exploration || _dying;
                if (gone) { Destroy(gameObject); return; }
                Resurface(player);
            }
            if (speed > .05f) _animT += dt * (2.2f + speed * .9f);
            Apply(speed);
            if (_mode == Mode.Approach && Time.time >= _growlAt && dist < 9f) {
                _growlAt = Time.time + Random.Range(3.5f, 6f);
                BbangSfx.Play("growl", .35f, Random.Range(.75f, .9f));
            }
        }

        // ── 쫓기: 곧장 갈 수 있으면 곧장, 막히면 칸 길찾기 ───────────────
        private void Chase(Vector3 player, float speed, float dt) {
            Vector3 pos = transform.position;
            Vector3 goal = player;
            if (!ClearLine(pos, player)) {
                if (Time.time >= _pathAt || _path.Count == 0) {
                    _pathAt = Time.time + .5f;
                    FindPath(_world.WorldToCell(pos), _world.WorldToCell(player), _path);
                }
                while (_path.Count > 1 && ((Vector2)(_path[0] - pos)).sqrMagnitude < .09f) _path.RemoveAt(0);
                // 앞 칸이 곧장 보이면 건너뛰어 부드럽게 따라가요.
                while (_path.Count > 1 && ClearLine(pos, _path[1])) _path.RemoveAt(0);
                if (_path.Count > 0) goal = _path[0];
            }
            else _path.Clear();
            Vector3 d = goal - pos; d.z = 0f;
            if (d.sqrMagnitude < .0004f) return;
            Vector3 step = d.normalized * speed * dt;
            if (step.sqrMagnitude > d.sqrMagnitude) step = d;
            Vector3 next = pos + step;
            if (Walkable(next, player) && !_night.IsLit(next, .2f)) transform.position = next;
            else {
                // 모서리에 스치면 옆으로 비껴 봅니다.
                var side = new Vector3(-step.y, step.x, 0f);
                if (Walkable(pos + side, player) && !_night.IsLit(pos + side, .2f)) transform.position = pos + side;
                else if (Walkable(pos - side, player) && !_night.IsLit(pos - side, .2f)) transform.position = pos - side;
            }
            Face(step.x);
        }

        /// <summary>2.5초마다 거리가 거의 줄지 않았으면(막혀서 제자리) 스며들었다가 가까운 곳에서 다시 나와요.</summary>
        private void WatchProgress(float dist, Vector3 player) {
            if (Time.time < _checkAt) return;
            _checkAt = Time.time + 2.5f;
            bool stuck = dist > ChargeRange + .5f && dist > _checkDist - .4f;
            _checkDist = dist;
            if (!stuck) return;
            _mode = Mode.Sink;
            _timer = 0f;
        }

        private void Resurface(Vector3 player) {
            var data = _world.Data;
            for (int attempt = 0; attempt < 40; attempt++) {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(5.5f, 8f);
                var p = player + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .6f, 0f);
                var cell = _world.WorldToCell(p);
                if (!data.Contains(cell.x, cell.y) || !data.IsOpen(cell.x, cell.y) || _night.IsLit(p, 2f)) continue;
                var at = _world.CellSurface(cell);
                // 다시 나온 자리에서 플레이어까지 칸 길이 있어야 해요.
                if (!ClearLine(at, player) && !FindPath(cell, _world.WorldToCell(player), _path)) continue;
                transform.position = at;
                _mode = Mode.Rise;
                _timer = .9f;
                _checkAt = Time.time + 3.5f;
                _checkDist = 999f;
                _path.Clear();
                BbangSfx.Play("growl", .7f, .8f);
                return;
            }
            // 둘 곳이 없으면 이번 밤은 여기까지.
            Destroy(gameObject);
        }

        private bool Walkable(Vector3 p, Vector3 player) {
            var c = _world.WorldToCell(p);
            // 플레이어가 서 있는 칸은 막힌 칸(울타리 칸 등)이어도 들어갈 수 있어요. 그 밖의 막힌 칸은 가까워도 못 지나가요
            // (예전엔 1.2칸 안이면 다 통과시켜서 울타리 너머로 들이받을 때가 있었어요).
            if (c == _world.WorldToCell(player)) return true;
            return _world.Data.Contains(c.x, c.y) && _world.Data.IsOpen(c.x, c.y);
        }

        private bool ClearLine(Vector3 from, Vector3 to) {
            Vector3 d = to - from; d.z = 0f;
            float len = d.magnitude;
            int steps = Mathf.CeilToInt(len / .3f);
            for (int i = 1; i <= steps; i++) {
                var p = from + d * (i / (float)steps);
                if (!Walkable(p, to)) return false;
            }
            return true;
        }

        private static readonly Vector2Int[] Steps = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
        private readonly Dictionary<Vector2Int, Vector2Int> _came = new();
        private readonly Queue<Vector2Int> _open = new();

        /// <summary>둘레 24칸 안에서 칸 길(너비 우선)을 찾아 칸 가운데 지점 목록으로 돌려줘요.</summary>
        private bool FindPath(Vector2Int from, Vector2Int to, List<Vector3> path) {
            path.Clear();
            const int R = 24;
            var data = _world.Data;
            _came.Clear();
            _open.Clear();
            _open.Enqueue(from);
            _came[from] = from;
            bool found = false;
            while (_open.Count > 0 && _came.Count < 3000) {
                var c = _open.Dequeue();
                if (c == to) { found = true; break; }
                foreach (var s in Steps) {
                    var n = c + s;
                    if (_came.ContainsKey(n) || Mathf.Abs(n.x - from.x) > R || Mathf.Abs(n.y - from.y) > R) continue;
                    bool open = n == to || data.Contains(n.x, n.y) && data.IsOpen(n.x, n.y) && !_night.IsLit(_world.CellSurface(n), .2f);
                    if (!open) continue;
                    _came[n] = c;
                    _open.Enqueue(n);
                }
            }
            if (!found) return false;
            for (var c = to; c != from; c = _came[c]) path.Add(_world.CellSurface(c));
            path.Reverse();
            return true;
        }

        private void Face(float dx) {
            if (Mathf.Abs(dx) > .001f) _facingLeft = dx < 0f;
        }

        private void Apply(float speed) {
            bool moving = speed > .05f;
            int frame = moving && _frames.Length > 2 ? 1 + Mathf.FloorToInt(_animT) % 2 : 0;
            if (_frames.Length > 0) _body.sprite = _frames[Mathf.Clamp(frame, 0, _frames.Length - 1)];
            if (_eyeFrames.Length > 0) _eyes.sprite = _eyeFrames[Mathf.Clamp(frame, 0, _eyeFrames.Length - 1)];
            _body.flipX = _eyes.flipX = _facingLeft;
            float breathe = moving ? 0f : Mathf.Sin(Time.time * 2.6f) * .02f;
            float squash = _mode == Mode.WindUp ? .1f * (1f - _timer / WindUpTime) : 0f;
            float rise = _mode == Mode.Rise ? Mathf.Clamp01(1f - _timer / .9f) : 1f;
            var scale = new Vector3(_scale * (1f + breathe + squash), _scale * (1f - breathe - squash) * Mathf.Lerp(.3f, 1f, rise), 1f);
            _body.transform.localScale = _eyes.transform.localScale = scale;
            _body.transform.localPosition = _eyes.transform.localPosition = _wobble;
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 5f);
            float c = 1f - _flash * .6f;
            _body.color = new Color(c, c, c, _alpha);
            // 눈: 웅크릴 때 · 돌진할 때 더 또렷하게, 가끔 깜빡.
            bool blink = Mathf.Repeat(Time.time * .4f, 5f) < .1f && _mode == Mode.Approach;
            float eyeA = blink ? 0f : _alpha * (_mode == Mode.WindUp || _mode == Mode.Charge ? 1f : .85f);
            _eyes.color = new Color(1f, 1f, 1f, eyeA);
            _shadow.color = new Color(0f, 0f, 0f, .45f * _alpha);
        }
    }
}
