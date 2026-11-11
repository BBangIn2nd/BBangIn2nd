using Bbang.FX;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bbang.Kitchen {
    // 14차: 밤 식당의 난동꾼(진상). 음식이 늦거나(인내심 절반) 별 셋이 아닌 요리를 받으면 자리를 박차고 일어나
    // 요리사를 쫓아와 때리거나(가까이) 접시 · 잔 · 병을 던집니다(멀리). 요리사는 좌클릭(J)으로 배트를 휘둘러
    // 두 번(휘두르려고 팔을 든 순간이면 한 번) 맞히면 식당 밖으로 날려 보내고, 날아간 손님은 제값을 냅니다.

    // ── 요리사: 맞기 · 쓰러지기 · 배트 ─────────────────────────────────
    public sealed partial class BbangChef {
        private float _hurtAt = -99f, _downAt, _swingAt = -99f;
        private Vector2 _push;
        private bool _down;
        private SpriteRenderer _bat;
        private float _swingFrom, _swingTo;
        private bool _swingLeft;

        /// <summary>맞았을 때: 깜빡이고 맞은 반대쪽으로 조금 밀려납니다(awayGrid = 밀려날 방향, 격자).</summary>
        public void Hurt(Vector2 awayGrid) {
            _hurtAt = Time.time;
            if (awayGrid.sqrMagnitude > 1e-4f) _push = awayGrid.normalized * 4f;
        }

        public void Collapse() {
            _down = true;
            _downAt = Time.time;
            _push = Vector2.zero;
            if (_bat != null) _bat.enabled = false;
        }

        public void Revive() {
            _down = false;
            _hurtAt = -99f;
            _push = Vector2.zero;
            if (_body != null) {
                _body.transform.localRotation = Quaternion.identity;
                _body.color = Color.white;
            }
        }

        private void UpdateBrawlBody(float dt) {
            if (_push.sqrMagnitude > 1e-4f && _kitchen != null) {
                Move(_push * dt);
                _push = Vector2.MoveTowards(_push, Vector2.zero, dt * 18f);
            }
            if (_body != null) {
                float t = Time.time - _hurtAt;
                if (_down) {
                    // 발을 축으로 옆으로 쓰러집니다.
                    float k = Mathf.Clamp01((Time.time - _downAt) / .22f);
                    _body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, _body.flipX ? -86f : 86f, k * k));
                    _body.color = new Color(.6f, .6f, .6f, 1f);
                }
                else if (t < .6f) {
                    // 9차 낮 피격과 같은 깜빡임(0.0625초마다 어둡게).
                    bool dark = ((int)(t / .0625f)) % 2 == 0;
                    _body.color = dark ? new Color(.3f, .3f, .3f, 1f) : Color.white;
                }
                else if (_body.color != Color.white) _body.color = Color.white;
            }
            UpdateBat();
        }

        /// <summary>배트를 휘두르는 그림(worldDir = 화면 기준 휘두르는 쪽).</summary>
        public void SwingBat(Vector2 worldDir) {
            if (_bat == null) {
                _bat = new GameObject("Bat").AddComponent<SpriteRenderer>();
                _bat.transform.SetParent(transform, false);
                _bat.sprite = BbangBrawlArt.Bat;
                _bat.sortingOrder = 40;
            }
            if (worldDir.sqrMagnitude < 1e-4f) worldDir = FacingLeft ? Vector2.left : Vector2.right;
            _swingAt = Time.time;
            _swingLeft = worldDir.x < 0f;
            float aim = Mathf.Atan2(worldDir.y, worldDir.x) * Mathf.Rad2Deg;
            // 오른쪽으로 칠 땐 위에서 아래로(시계 방향), 왼쪽은 거울처럼.
            _swingFrom = aim + (_swingLeft ? -100f : 100f);
            _swingTo = aim + (_swingLeft ? 80f : -80f);
            if (_body != null && Mathf.Abs(worldDir.x) > .15f) _body.flipX = _swingLeft;
            _bat.enabled = true;
            UpdateBat();
        }

        private void UpdateBat() {
            if (_bat == null || !_bat.enabled) return;
            const float Swing = .12f, Hold = .12f, Fade = .1f;
            float t = Time.time - _swingAt;
            if (t > Swing + Hold + Fade || _down) { _bat.enabled = false; return; }
            float k = Mathf.Clamp01(t / Swing);
            k = 1f - (1f - k) * (1f - k) * (1f - k);
            float ang = Mathf.Lerp(_swingFrom, _swingTo, k);
            _bat.transform.localPosition = new Vector3(_swingLeft ? -.08f : .08f, .44f, 0f);
            _bat.transform.localRotation = Quaternion.Euler(0f, 0f, ang - 90f);
            float a = t < Swing + Hold ? 1f : 1f - (t - Swing - Hold) / Fade;
            _bat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
        }
    }

    // ── 손님: 난동 · 날아가기 ─────────────────────────────────────────
    public sealed partial class BbangGuest {
        private enum BrawlStep { Stand, Chase, WindMelee, Strike, WindThrow, Recover, Stagger }
        private BrawlStep _step;
        private float _stepT, _repathAt, _throwAt, _rampageUntil, _chaseSpeed = 1.55f;
        private Vector2 _stepDir;
        private BbangDish _flung;
        private Vector3 _flyVel, _flyCenter;
        private float _flyT, _spin, _flyScale = 1f;

        public bool Rampaging => State == GuestState.Rampage;
        /// <summary>날려 보냈을 때 낼 제값(주문한 요리 값, 팁 없음).</summary>
        public int BrawlPay { get; private set; }
        public int Bruises { get; private set; }
        /// <summary>때리거나 던지려고 팔을 든 순간(이때 배트에 맞으면 한 번에 날아갑니다).</summary>
        public bool Winding => State == GuestState.Rampage && (_step == BrawlStep.WindMelee || _step == BrawlStep.WindThrow);
        /// <summary>배트가 닿는 몸 가운데(월드).</summary>
        public Vector3 BodyCenter => transform.position + new Vector3(0f, HeadHeight * .5f, 0f);

        private static readonly string[] MeleeLines = { "한 대 맞아 볼래?!", "이 집 뭐야!", "사장 나와!" };
        private static readonly string[] ThrowLines = { "받아라!", "에잇!", "이거나 먹어!" };

        public void StartRampage(int pay, string line, BbangDish flung) {
            if (State == GuestState.Rampage || State == GuestState.Launched || State == GuestState.Leaving) return;
            BrawlPay = pay;
            _flung = flung;
            State = GuestState.Rampage;
            Smile(false);
            if (_juice != null) { _juice.Lift = 0f; _juice.ShadowScale = 1f; }
            if (_mealView != null) { Destroy(_mealView.gameObject); _mealView = null; }
            if (Table != null && Table.Guest == this) Table.Guest = null;
            if (_body != null) _body.transform.localScale *= 1.08f;
            _step = BrawlStep.Stand;
            _stepT = .8f;
            _rampageUntil = Time.time + 38f;
            _throwAt = Time.time + (flung != null ? 1f : 1.8f);
            _path.Clear();
            _pathIndex = 0;
            Speak(line, 2.2f);
            ShakeAmount = 1f;
        }

        private void Go(BrawlStep step, float seconds) {
            _step = step;
            _stepT = seconds;
        }

        private void UpdateRampage(float dt) {
            var chef = _kitchen.Chef;
            if (chef == null) return;
            if (_kitchen.ChefDown || !_kitchen.Serving) {
                Speak("하하! 꼴좋다!", 2.4f);
                _kitchen.OnRampageOver(this);
                Leave();
                return;
            }
            Vector2 to = chef.Grid - _grid;
            float dist = to.magnitude;
            if (_step != BrawlStep.Stagger) Face(to);
            _stepT -= dt;
            if (_juice != null) _juice.Offset = Vector2.zero;
            switch (_step) {
                case BrawlStep.Stand:
                    ShakeAmount = Mathf.Max(ShakeAmount, .5f);
                    if (_stepT <= 0f) Go(BrawlStep.Chase, 0f);
                    break;
                case BrawlStep.Chase:
                    if (Time.time >= _rampageUntil) {
                        Speak("흥! 이런 가게 다시는 안 와!", 2.6f);
                        _kitchen.OnRampageOver(this);
                        Leave();
                        return;
                    }
                    if (dist < .95f) {
                        Go(BrawlStep.WindMelee, .5f);
                        if (Time.time >= SayUntil) Speak(MeleeLines[Random.Range(0, MeleeLines.Length)], 1.4f);
                        break;
                    }
                    if (dist > 1.7f && dist < 7f && Time.time >= _throwAt) {
                        Go(BrawlStep.WindThrow, .5f);
                        if (Time.time >= SayUntil) Speak(ThrowLines[Random.Range(0, ThrowLines.Length)], 1.3f);
                        break;
                    }
                    Chase(dt, chef.Grid);
                    break;
                case BrawlStep.WindMelee:
                case BrawlStep.WindThrow:
                    // 팔을 들어 올리는 동안 부르르 떨며 살짝 뒤로 젖힙니다(이때가 배트 반격 기회).
                    if (_juice != null) {
                        var back = -(Vector2)BbangIso.World(to.sqrMagnitude > 1e-4f ? to.normalized : Vector2.right);
                        _juice.Offset = back.normalized * .07f + new Vector2(Mathf.Sin(Time.time * 50f) * .02f, .05f);
                    }
                    if (_stepT > 0f) break;
                    if (_step == BrawlStep.WindThrow) {
                        Throw(chef.Grid);
                        _throwAt = Time.time + Random.Range(2.3f, 3.4f);
                        Go(BrawlStep.Recover, .55f);
                    }
                    else {
                        _stepDir = to.sqrMagnitude > 1e-4f ? to.normalized : Vector2.right;
                        if (_juice != null) _juice.Lunge((Vector2)BbangIso.World(_stepDir) * .3f);
                        BbangSfx.Play("whoosh", .6f, .8f);
                        Go(BrawlStep.Strike, .14f);
                    }
                    break;
                case BrawlStep.Strike:
                    Step(_stepDir * 3f * dt);
                    if (_stepT > 0f) break;
                    if ((chef.Grid - _grid).magnitude < 1.1f) _kitchen.HitChef(_grid, BbangKitchen.MeleeDamage);
                    Go(BrawlStep.Recover, .75f);
                    break;
                case BrawlStep.Recover:
                    if (_stepT <= 0f) Go(BrawlStep.Chase, 0f);
                    break;
                case BrawlStep.Stagger:
                    // 배트에 맞고 뒤로 밀려났다가 잠깐 비틀거립니다.
                    if (_stepT > .55f) Step(_stepDir * 4.5f * dt);
                    ShakeAmount = Mathf.Max(ShakeAmount, .4f);
                    if (_stepT <= 0f) {
                        Go(BrawlStep.Chase, 0f);
                        _repathAt = 0f;
                    }
                    break;
            }
        }

        private void Face(Vector2 gridDir) {
            float wx = (gridDir.x - gridDir.y) * BbangIso.HW;
            if (_body != null && Mathf.Abs(wx) > .02f) _body.flipX = wx < 0f;
        }

        /// <summary>요리사 쪽으로 걸어갑니다(탁자 · 조리대를 돌아서).</summary>
        private void Chase(float dt, Vector2 target) {
            var from = new Vector2Int(Mathf.RoundToInt(_grid.x), Mathf.RoundToInt(_grid.y));
            var goal = new Vector2Int(Mathf.RoundToInt(target.x), Mathf.RoundToInt(target.y));
            if (Time.time >= _repathAt) {
                _repathAt = Time.time + .35f;
                _path = _kitchen.FindPath(from, goal);
                _pathIndex = 0;
            }
            Vector2 next = _pathIndex < _path.Count - 1 ? _path[_pathIndex] : target;
            _grid = Vector2.MoveTowards(_grid, next, _chaseSpeed * dt);
            if (_pathIndex < _path.Count - 1 && (_grid - next).sqrMagnitude < .0025f) _pathIndex++;
        }

        /// <summary>밀려나거나 달려들 때: 막힌 칸으로는 들어가지 않습니다.</summary>
        private void Step(Vector2 delta) {
            var n = _grid + delta;
            int x = Mathf.RoundToInt(n.x), y = Mathf.RoundToInt(n.y);
            if (x < 0 || y < 0 || x >= _kitchen.W || y >= _kitchen.D) return;
            if (_kitchen.IsBlocked(x, y) && new Vector2Int(x, y) != new Vector2Int(Mathf.RoundToInt(_grid.x), Mathf.RoundToInt(_grid.y))) return;
            _grid = n;
        }

        private void Throw(Vector2 targetGrid) {
            var to = targetGrid - _grid;
            if (_juice != null) _juice.Lunge((Vector2)BbangIso.World(to.sqrMagnitude > 1e-4f ? to.normalized : Vector2.right) * .25f);
            BbangSfx.Play("whoosh", .7f, 1.2f);
            var hand = transform.position + new Vector3(_body != null && _body.flipX ? -.18f : .18f, HeadHeight * .7f, 0f);
            BbangThrown.Launch(_kitchen, hand, _grid, targetGrid, _flung);
            _flung = null;
        }

        /// <summary>배트에 맞음(날아가지 않는 첫 대).</summary>
        public void TakeBat(Vector2 gridDir) {
            Bruises++;
            _stepDir = gridDir.sqrMagnitude > 1e-4f ? gridDir.normalized : Vector2.zero;
            Go(BrawlStep.Stagger, .9f);
            _chaseSpeed = 1.95f;
            _throwAt = Mathf.Max(_throwAt, Time.time + 1.5f);
            if (_juice != null) _juice.Offset = Vector2.zero;
            Speak("아얏! 이게 감히…!", 1.8f);
            ShakeAmount = 1f;
        }

        /// <summary>배트에 맞아 식당 밖으로 날아갑니다(빙글빙글 돌며 작아지다 사라짐).</summary>
        public void Launch(Vector2 gridDir) {
            State = GuestState.Launched;
            Bruises++;
            if (_juice != null) { _juice.Offset = Vector2.zero; _juice.enabled = false; }
            var group = GetComponent<SortingGroup>();
            if (group != null) group.sortingOrder = 3000;
            Vector3 w = BbangIso.World(gridDir);
            w.z = 0f;
            if (w.sqrMagnitude < 1e-4f) w = Vector3.right;
            w.Normalize();
            _flyVel = new Vector3(w.x * 6.5f, 7.5f + Mathf.Max(0f, w.y) * 3f, 0f);
            _spin = (w.x >= 0f ? -1f : 1f) * 900f;
            _flyT = 0f;
            float half = HeadHeight * .5f;
            _flyCenter = new Vector3(0f, half, 0f);
            transform.position += _flyCenter;
            _flyScale = _body != null ? _body.transform.localScale.x : 1f;
            Speak("으아아악!", 1.3f);
        }

        private void UpdateLaunched(float dt) {
            _flyT += dt;
            _flyVel.y -= 7f * dt;
            transform.position += _flyVel * dt;
            if (_body == null) return;
            var rot = Quaternion.Euler(0f, 0f, _spin * _flyT);
            float s = Mathf.Lerp(1f, .35f, Mathf.Clamp01(_flyT / 1.1f));
            _body.transform.localRotation = rot;
            _body.transform.localScale = Vector3.one * _flyScale * s;
            // 발끝 기준 그림을 몸 가운데를 축으로 돌립니다.
            _body.transform.localPosition = rot * (-_flyCenter * s);
            _body.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((_flyT - .8f) / .35f));
            if (_flyT < 1.15f) return;
            BbangWorldFx.Burst(transform.position, 6, .12f);
            _kitchen.OnGuestLeft(this);
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        /// <summary>시험용: 이 손님을 난동꾼으로 바꿉니다.</summary>
        public void DebugMakeBrawler() => Trait = GuestTrait.Brawler;
#endif
    }

    // ── 던진 물건(접시 · 잔 · 병) ─────────────────────────────────────
    /// <summary>
    /// 포물선으로 날아가 떨어진 자리에서 깨집니다. 떨어질 자리에 먹 동그라미가 먼저 그려져 피할 수 있어요.
    /// 떨어지는 순간 요리사가 그 자리(반 칸 안)에 있으면 맞습니다.
    /// </summary>
    public sealed class BbangThrown : MonoBehaviour {
        private BbangKitchen _kitchen;
        private Vector3 _from, _to, _groundFrom, _groundTo;
        private Vector2 _targetGrid, _fromGrid;
        private float _t, _duration, _arc, _spin;
        private Transform _art;
        private SpriteRenderer _shadow, _ring;

        public const float HitRadius = .55f;

        public static void Launch(BbangKitchen kitchen, Vector3 hand, Vector2 fromGrid, Vector2 targetGrid, BbangDish flung) {
            var go = new GameObject("Thrown");
            go.transform.SetParent(kitchen.transform, false);
            var t = go.AddComponent<BbangThrown>();
            t._kitchen = kitchen;
            t._fromGrid = fromGrid;
            t._targetGrid = targetGrid;
            t._from = hand;
            t._groundFrom = BbangIso.World(fromGrid);
            t._groundTo = BbangIso.World(targetGrid);
            t._to = t._groundTo + new Vector3(0f, .35f, 0f);
            float dist = Vector2.Distance(fromGrid, targetGrid);
            t._duration = .55f + dist * .07f;
            t._arc = .8f + dist * .08f;
            t._spin = (targetGrid.x - targetGrid.y > fromGrid.x - fromGrid.y ? -1f : 1f) * Random.Range(540f, 800f);
            t.BuildArt(flung);
            go.transform.position = hand;
        }

        private void BuildArt(BbangDish flung) {
            // 받은 요리가 마음에 안 들었으면 그 접시부터 던집니다. 아니면 접시 · 머그 · 병 중 하나.
            int pick = flung != null ? 0 : Random.Range(0, 3);
            if (pick == 0) {
                _art = BbangDishView.Create(transform, flung, _kitchen.PlateSprite, 3000, .85f);
            }
            else {
                var glass = BbangCooking.Glass(pick == 1 ? DrinkGlass.머그 : DrinkGlass.병);
                var root = new GameObject("Art").transform;
                root.SetParent(transform, false);
                if (glass != null && glass.Full != null) {
                    var r = new GameObject("Glass").AddComponent<SpriteRenderer>();
                    r.transform.SetParent(root, false);
                    r.sprite = glass.Full;
                    r.sortingOrder = 3000;
                    float h = glass.Full.rect.height / glass.Full.pixelsPerUnit;
                    r.transform.localScale = Vector3.one * (.42f / Mathf.Max(.01f, h));
                }
                _art = root;
            }
            _shadow = new GameObject("Thrown Shadow").AddComponent<SpriteRenderer>();
            _shadow.transform.SetParent(transform.parent, false);
            _shadow.sprite = BbangPixelArt.Shadow;
            _shadow.sortingOrder = -59;
            _ring = new GameObject("Thrown Target").AddComponent<SpriteRenderer>();
            _ring.transform.SetParent(transform.parent, false);
            _ring.sprite = BbangBrawlArt.Ring;
            _ring.sortingOrder = -58;
            _ring.transform.position = _groundTo + new Vector3(0f, .02f, 0f);
            UpdateMarks();
        }

        private void OnDestroy() {
            if (_shadow != null) Destroy(_shadow.gameObject);
            if (_ring != null) Destroy(_ring.gameObject);
        }

        private void Update() {
            if (_kitchen == null) { Destroy(gameObject); return; }
            _t += Time.deltaTime / Mathf.Max(.1f, _duration);
            float k = Mathf.Clamp01(_t);
            transform.position = Vector3.Lerp(_from, _to, k) + new Vector3(0f, _arc * 4f * k * (1f - k), 0f);
            if (_art != null) _art.localRotation = Quaternion.Euler(0f, 0f, _spin * _t * _duration);
            UpdateMarks();
            if (_t < 1f) return;
            Land();
        }

        private void UpdateMarks() {
            float k = Mathf.Clamp01(_t);
            if (_shadow != null) {
                _shadow.transform.position = Vector3.Lerp(_groundFrom, _groundTo, k) + new Vector3(0f, .02f, 0f);
                _shadow.transform.localScale = Vector3.one * Mathf.Lerp(.28f, .42f, k);
                _shadow.color = new Color(1f, 1f, 1f, .75f);
            }
            if (_ring != null) {
                // 반 칸(HitRadius) 크기의 납작한 동그라미가 떨어질수록 진해집니다.
                float w = HitRadius * 2f * BbangIso.HW * 1.35f;
                _ring.transform.localScale = new Vector3(w, w * BbangIso.HH / BbangIso.HW, 1f) * Mathf.Lerp(1.25f, 1f, k);
                _ring.color = new Color(.1f, .1f, .1f, Mathf.Lerp(.25f, .85f, k));
            }
        }

        private void Land() {
            var chef = _kitchen.Chef;
            if (chef != null && Vector2.Distance(chef.Grid, _targetGrid) < HitRadius) _kitchen.HitChef(_fromGrid, BbangKitchen.ThrowDamage);
            BbangWorldFx.Burst(_groundTo + new Vector3(0f, .15f, 0f), 9, .12f);
            BbangWorldFx.Dust(_groundTo + new Vector3(0f, .05f, 0f), .3f);
            BbangSfx.Play("crash", .75f, Random.Range(.92f, 1.08f));
            Destroy(gameObject);
        }
    }

    /// <summary>난동 연출에 쓰는 작은 그림(코드로 그림): 야구 배트, 떨어질 자리 동그라미.</summary>
    public static class BbangBrawlArt {
        private static Sprite _bat, _ring;

        /// <summary>손잡이가 아래(피벗), 굵은 쪽이 위를 향한 나무 배트. 먹 테두리 + 손잡이 감개.</summary>
        public static Sprite Bat {
            get {
                if (_bat != null) return _bat;
                const int w = 24, h = 120;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color32[w * h];
                var ink = new Color32(40, 24, 14, 255);
                var wood = new Color32(222, 176, 110, 255);
                var woodDark = new Color32(186, 138, 80, 255);
                var grip = new Color32(70, 44, 28, 255);
                float Half(float y) {
                    // y: 0(손잡이 끝) → 1(배트 머리). 손잡이 끝 둥근 마개, 가는 손잡이, 점점 굵어지는 몸통, 둥근 머리.
                    if (y < .05f) return 4.6f;
                    if (y < .08f) return 3.2f;
                    if (y < .42f) return 3f;
                    if (y < .93f) return Mathf.Lerp(3f, 9.6f, Mathf.SmoothStep(0f, 1f, (y - .42f) / .51f));
                    float r = (y - .93f) / .07f;
                    return 9.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
                }
                for (int y = 0; y < h; y++) {
                    float fy = (y + .5f) / h;
                    float half = Half(fy);
                    for (int x = 0; x < w; x++) {
                        float dx = Mathf.Abs(x + .5f - w * .5f);
                        if (dx > half) continue;
                        bool edge = dx > half - 1.8f || y < 2 || fy > .985f;
                        Color32 c = edge ? ink : fy < .38f && fy > .08f ? grip : (dx < half * .35f && x < w / 2 ? wood : woodDark);
                        if (!edge && fy >= .38f && dx < half * .45f) c = wood;
                        px[y * w + x] = c;
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _bat = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .1f), 190f, 0, SpriteMeshType.FullRect);
                _bat.hideFlags = HideFlags.DontSave;
                return _bat;
            }
        }

        /// <summary>떨어질 자리 표시: 가는 먹 동그라미(1유닛 지름, 가운데 피벗).</summary>
        public static Sprite Ring {
            get {
                if (_ring != null) return _ring;
                const int n = 96;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++) {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - .9f) / .07f);
                    a = Mathf.Max(a, r < .82f ? .12f : 0f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n, 0, SpriteMeshType.FullRect);
                _ring.hideFlags = HideFlags.DontSave;
                return _ring;
            }
        }
    }
}
