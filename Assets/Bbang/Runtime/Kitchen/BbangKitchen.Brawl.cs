using System.Linq;
using Bbang.FX;
using Bbang.Minigames;
using Bbang.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Bbang.Kitchen {
    /// <summary>
    /// 14차: 난동꾼(진상)과 요리사 체력 · 배트.
    /// - 15차: 밤마다 난동꾼 수를 정해요(첫 밤 1 · 둘째 · 셋째 밤 1~2 · 넷째 밤부터 2 · 여섯째 밤부터 40%로 3).
    ///   첫 난동꾼은 2~4번째 손님(첫 밤 3~5번째), 다음 난동꾼은 앞 난동꾼 뒤 4~7명째.
    /// - 난동꾼은 주문하고 조금 지나거나 요리를 받으면 반드시 난동을 부립니다.
    /// - 난동꾼의 주먹 · 던진 물건에 맞으면 체력이 줄고 돈을 빼앗깁니다. 밤에 체력이 0이 되면 정산 없이 바로 다음 날 아침.
    /// - 좌클릭(J)으로 배트를 휘둘러 두 번(팔을 든 순간이면 한 번) 맞히면 날아가고, 날아간 손님은 제값을 냅니다.
    /// </summary>
    public sealed partial class BbangKitchen {
        public const int ChefHpMax = 100;
        /// <summary>주먹 · 던진 물건 피해. 첫 밤은 약하게(20 · 12), 둘째 · 셋째 밤 25 · 16, 그 뒤 30 · 20.</summary>
        public static int MeleeDamage => Day <= 1 ? 20 : Day <= 3 ? 25 : 30;
        public static int ThrowDamage => Day <= 1 ? 12 : Day <= 3 ? 16 : 20;
        private static int Day => Game != null ? Game.Date : 1;
        public const float BatCooldown = .42f, BatReach = 1.4f;

        public int ChefHp { get; private set; } = ChefHpMax;
        public float ChefHp01 => ChefHp / (float)ChefHpMax;
        public bool ChefDown { get; private set; }
        /// <summary>오늘 밤 난동꾼에게 빼앗긴 돈.</summary>
        public int BrawlLoss { get; private set; }
        public int BrawlersLaunched { get; private set; }
        public bool AnyRampage => Guests.Any(g => g != null && g.Rampaging);

        private int _brawlersTonight, _brawlersLeft, _brawlerDue = int.MaxValue;
        private float _chefSafeUntil, _knockoutAt = -1f, _batReadyAt;

        /// <summary>한 대 맞을 때 빼앗기는 돈(날이 갈수록 조금씩, 최대 1,000원).</summary>
        public static int BrawlLossPerHit(int date) => Mathf.Min(1000, 200 + 50 * Mathf.Max(0, date - 1));
        /// <summary>
        /// 15차: 오늘 밤 올 난동꾼 수. 첫 밤 1명, 둘째 · 셋째 밤 1~2명(반반), 넷째 밤부터 2명, 여섯째 밤부터 40%로 3명.
        /// (14차: 첫 밤 50% · 둘째 · 셋째 80%로 한 명, 여섯째 밤부터 40%로 한 명 더)
        /// </summary>
        private static int RollBrawlersTonight(int date) {
            if (date <= 1) return 1;
            if (date <= 3) return Random.value < .5f ? 2 : 1;
            return date >= 6 && Random.value < .4f ? 3 : 2;
        }

        private void ResetBrawl() {
            ChefHp = ChefHpMax;
            ChefDown = false;
            BrawlLoss = 0;
            BrawlersLaunched = 0;
            _brawlersTonight = 0;
            // 첫 밤은 부엌에 손이 익을 틈을 두고 3~5번째, 그 뒤로는 2~4번째 손님부터.
            int date = Game != null ? Game.Date : 1;
            _brawlersLeft = RollBrawlersTonight(date);
            _brawlerDue = _brawlersLeft > 0 ? (date <= 1 ? Random.Range(3, 6) : Random.Range(2, 5)) : int.MaxValue;
            _knockoutAt = -1f;
            _chefSafeUntil = 0f;
            if (Chef != null) Chef.Revive();
        }

        /// <summary>이번에 들어오는 손님(GuestsArrived + 1번째)이 오늘 밤 난동꾼 차례인지.</summary>
        private bool RollBrawler(int date) {
            if (_brawlersLeft <= 0 || GuestsArrived + 1 < _brawlerDue) return false;
            // 앞 난동꾼이 아직 식당 안에 있으면 다음 손님으로 미룹니다.
            if (Guests.Any(g => g != null && g.Trait == GuestTrait.Brawler && g.State != GuestState.Leaving)) return false;
            _brawlersLeft--;
            _brawlerDue = GuestsArrived + 1 + Random.Range(4, 8);
            return true;
        }

        /// <summary>손님이 이 요리에 내는 기본값(팁 빼고).</summary>
        private static int BasePrice(BbangGuest g, MenuSO menu) {
            if (menu == null) return 0;
            int price = Mathf.Max(0, menu.price);
            if (g != null && g.Definition != null) price = Mathf.Max(0, g.Definition.GetPayment(null, menu) - Mathf.Max(0, g.Definition.tip));
            return price;
        }

        /// <summary>난동 시작: 주문을 거두고(주문표에서 빠짐) 요리사에게 달려듭니다.</summary>
        public void BeginRampage(BbangGuest g, BbangDish served) {
            if (g == null || !Serving || ChefDown || g.Rampaging) return;
            var menu = served != null ? served.Menu : g.Order != null ? g.Order.Menu : null;
            if (g.Order != null) Orders.Remove(g.Order);
            string line = served == null ? "밥 언제 나와?! 장난해?!" : served.Stars >= 3 && !served.Burnt ? "맛은 있네. 근데 돈은 못 내!" : "이딴 걸 먹으라고?!";
            g.StartRampage(BasePrice(g, menu), line, served);
            BbangSfx.Play("crash", .55f, .8f);
            BbangSfx.Play("warn", .7f, .85f);
        }

        /// <summary>난동꾼이 제 발로 나감(시간이 다 됐거나 요리사가 쓰러짐): 돈은 못 받고 평판이 깎입니다.</summary>
        public void OnRampageOver(BbangGuest g) {
            Lost++;
            RepDelta -= 2;
        }

        /// <summary>요리사가 맞음. 막 맞은 직후(1초)에는 다시 맞지 않습니다.</summary>
        public bool HitChef(Vector2 fromGrid, int damage) {
            if (!Serving || ChefDown || Chef == null || Time.time < _chefSafeUntil) return false;
            _chefSafeUntil = Time.time + 1f;
            ChefHp = Mathf.Max(0, ChefHp - damage);
            var inv = Game != null ? Game.Inventory : null;
            int loss = inv != null ? Mathf.Min(BrawlLossPerHit(Game.Date), inv.CurrentMoney) : 0;
            if (loss > 0 && inv.TrySpendMoney(loss)) BrawlLoss += loss;
            else loss = 0;
            var at = Chef.transform.position;
            BbangWorldFx.Burst(at + new Vector3(0f, .55f, 0f), 7, .16f);
            BbangWorldFx.FloatText(at + new Vector3(0f, .3f, 0f), loss > 0 ? $"-{loss:N0}원" : "아야!", false);
            Chef.Hurt(Chef.Grid - fromGrid);
            BbangSfx.Play("thud", .9f, Random.Range(.92f, 1.05f));
            BbangHitStop.Trigger(.06f);
            BbangCameraShake.Kick(.12f);
            GameFlowHUD.Instance?.HurtFlash();
            // 맞으면 하던 요리가 끊깁니다(재료는 창고로).
            if (BbangMinigame.Active != null) BbangMinigame.Active.Cancel();
            if (ChefHp <= 0) KnockOut();
            return true;
        }

        private void KnockOut() {
            ChefDown = true;
            Chef.Collapse();
            Held = null;
            BbangWorldFx.FloatText(Chef.transform.position + new Vector3(0f, .35f, 0f), "쓰러졌다…", true);
            BbangSfx.Play("fail", .9f, .8f);
            _knockoutAt = Time.time + 1.8f;
        }

        private void UpdateBrawl() {
            if (ChefDown) {
                if (_knockoutAt > 0f && Time.time >= _knockoutAt) {
                    _knockoutAt = -1f;
                    var hud = GameFlowHUD.Instance;
                    if (hud != null) hud.NightKnockout();
                    else Game?.KnockedOutAtNight();
                }
                return;
            }
            if (!Serving || Chef == null || !CanControl || !AnyRampage || Time.time < _batReadyAt) return;
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame
                         && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            if (click && GameFlowHUD.Instance != null && GameFlowHUD.Instance.ClickSwallowed) click = false;
            bool key = kb != null && kb.jKey.wasPressedThisFrame;
            if (!click && !key) return;
            Vector2 aim;
            if (click && Camera != null) {
                Vector3 w = Camera.ScreenToWorldPoint(mouse.position.ReadValue());
                aim = BbangIso.ToGrid(w - new Vector3(0f, .4f, 0f)) - Chef.Grid;
            }
            else {
                var near = NearestRampage(out _);
                aim = near != null ? near.Grid - Chef.Grid : (Chef.FacingLeft ? new Vector2(-1f, 1f) : new Vector2(1f, -1f));
            }
            SwingBat(aim);
        }

        private BbangGuest NearestRampage(out float dist) {
            dist = float.MaxValue;
            BbangGuest best = null;
            foreach (var g in Guests) {
                if (g == null || !g.Rampaging) continue;
                float d = Vector2.Distance(g.Grid, Chef.Grid);
                if (d < dist) { dist = d; best = g; }
            }
            return best;
        }

        /// <summary>배트 휘두르기(aim = 격자 방향). 앞쪽 ±80° 안, BatReach 안의 난동꾼을 칩니다.</summary>
        public bool SwingBat(Vector2 aim) {
            if (Chef == null || ChefDown) return false;
            _batReadyAt = Time.time + BatCooldown;
            if (aim.sqrMagnitude < 1e-4f) aim = Chef.FacingLeft ? new Vector2(-1f, 1f) : new Vector2(1f, -1f);
            aim.Normalize();
            Vector2 worldDir = BbangIso.World(aim);
            Chef.SwingBat(worldDir);
            float reachWorld = BatReach * .6f;
            BbangSlashFx.Spawn(Chef.transform.position + new Vector3(0f, .45f, 0f) + (Vector3)(worldDir.normalized * reachWorld * .55f), worldDir.normalized, reachWorld);
            BbangSfx.Play("whoosh", .7f, Random.Range(1.2f, 1.4f));
            BbangGuest target = null;
            float best = float.MaxValue;
            foreach (var g in Guests) {
                if (g == null || !g.Rampaging) continue;
                Vector2 to = g.Grid - Chef.Grid;
                float d = to.magnitude;
                if (d > BatReach) continue;
                if (d > .45f && Vector2.Angle(aim, to) > 80f) continue;
                if (d < best) { best = d; target = g; }
            }
            if (target == null) return false;
            Vector2 dir = target.Grid - Chef.Grid;
            if (dir.sqrMagnitude < 1e-4f) dir = aim;
            var hitAt = target.BodyCenter;
            BbangWorldFx.Burst(hitAt, 10, .18f);
            // 팔을 들고 있을 때 맞히면(반격) 한 방에, 아니면 두 번째에 날아갑니다.
            if (target.Winding || target.Bruises >= 1) LaunchBrawler(target, dir);
            else {
                target.TakeBat(dir);
                BbangSfx.Play("bat", .75f, 1.08f);
                BbangHitStop.Trigger(.05f);
                BbangCameraShake.Kick(.07f);
            }
            return true;
        }

        private void LaunchBrawler(BbangGuest g, Vector2 dir) {
            g.Launch(dir);
            int pay = g.BrawlPay;
            BrawlersLaunched++;
            RepDelta += 1;
            if (pay > 0) {
                Game?.Inventory.AddMoney(pay);
                Revenue += pay;
            }
            BbangWorldFx.FloatText(g.transform.position + new Vector3(0f, .9f, 0f), pay > 0 ? $"딱! +{pay:N0}원" : "딱!", true);
            BbangSfx.Play("bat", 1f, .95f);
            if (pay > 0) BbangSfx.Play("coin", .8f);
            BbangHitStop.Trigger(.09f);
            BbangCameraShake.Kick(.16f);
            // 지켜보던 손님 하나가 한마디.
            var fan = Guests.Where(o => o != null && o != g && (o.State == GuestState.Waiting || o.State == GuestState.Eating)).OrderBy(_ => Random.value).FirstOrDefault();
            if (fan != null) fan.Speak(Random.value < .5f ? "속이 다 시원하네!" : "와, 홈런이다!", 2.2f);
        }

#if UNITY_EDITOR
        /// <summary>시험용: 앉아 있는 손님 하나를 난동꾼으로 바꿔 바로 난동을 부리게 합니다.</summary>
        public string DebugRampage() {
            if (!Serving) return "not serving";
            var g = Guests.FirstOrDefault(o => o != null && (o.State == GuestState.Waiting || o.State == GuestState.Reading));
            if (g == null) return "no seated guest";
            g.DebugMakeBrawler();
            BeginRampage(g, null);
            return $"rampage {g.name} pay={g.BrawlPay}";
        }

        public void DebugChefTo(Vector2 grid) { if (Chef != null) Chef.Teleport(grid); }
#endif
    }
}
