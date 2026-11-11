using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using Key._01.Scripts.Item;
using Key._01.Scripts.MiniGame;
using Key._01.Scripts.MonsterTaxi;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 지도 곳곳의 이름 있는 장소. 가까이 가면 발견되어 보상과 함께 지도에 이름이 남고,
    /// 하루 한 번 E로 들러 보상을 받으며 그 장소에 얽힌 이야기를 한 조각씩 읽을 수 있습니다.
    /// 택시 정류장은 식당으로 바로 돌아가는 지름길입니다.
    /// </summary>
    public sealed class BbangLandmark : MonoBehaviour, IInteractable, IBbangHint {
        public Landmark Mark { get; private set; }
        public bool Discovered => BbangRunState.DiscoveredLandmarks.Contains(Mark.Id);
        private BbangDayWorld _world;
        private GameObject _label;
        private const float DiscoverRadius = 5f;

        public void Init(BbangDayWorld world, Landmark mark, MonsterTaxi taxiTemplate) {
            _world = world;
            Mark = mark;
            BuildVisual(taxiTemplate);
            if (Discovered) ShowLabel();
            if (Interactive) BuildInteraction();
        }

#if UNITY_EDITOR
        // 편집기 전용 테스트: 7 = 상호작용할 수 있는 다음 장소 앞으로 순간 이동, 5 = 식당 앞, 6 = 미니게임 제한 시간 느리게
        private static readonly List<BbangLandmark> Live = new();
        private static int _warpFrame = -1, _warpIndex;
        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); }
        private void OnDisable() => Live.Remove(this);

        private static void Warp(Transform player, Vector3 to) {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = to;
            player.position = to;
        }

        private static void TestWarp() {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || _warpFrame == Time.frameCount) return;
            if (kb.digit6Key.wasPressedThisFrame) {
                _warpFrame = Time.frameCount;
                var scale = Bbang.Minigames.BbangMinigame.TestTimerScale = Bbang.Minigames.BbangMinigame.TestTimerScale < 1f ? 1f : .15f;
                GameFlowHUD.Instance?.Toast($"[테스트] 미니게임 제한 시간 흐름 ×{scale:0.##}", "clock");
                return;
            }
            if (kb.digit5Key.wasPressedThisFrame) {
                _warpFrame = Time.frameCount;
                var any = Live.Find(l => l != null && l._world != null && l._world.Player != null);
                if (any == null) return;
                Warp(any._world.Player, any._world.PlayerStart);
                GameFlowHUD.Instance?.Toast("[테스트] 식당 앞으로 이동", "house");
                return;
            }
            if (kb.digit8Key.wasPressedThisFrame) {
                // 가방을 서로 다른 재료로 가득 채웁니다(가방이 가득 찼을 때 연출 · 버리기 창 확인용).
                _warpFrame = Time.frameCount;
                var game = GameManager.Instance;
                if (game == null || game.Settings == null || game.Inventory == null) return;
                var inv = game.Inventory;
                foreach (var item in game.Settings.items) {
                    if (item == null || inv.CurrentInventorySize >= inv.MaxInventorySize) break;
                    if (inv.GetCount(item) == 0) inv.AddItem(item, 1);
                }
                GameFlowHUD.Instance?.Toast($"[테스트] 가방 채우기 {inv.CurrentInventorySize}/{inv.MaxInventorySize}", "bag");
                return;
            }
            if (!kb.digit7Key.wasPressedThisFrame) return;
            _warpFrame = Time.frameCount;
            var targets = Live.FindAll(l => l != null && (l.Interactive || l.Mark.Kind == LandmarkKind.TaxiStop) && l._world != null && l._world.Player != null);
            if (targets.Count == 0) return;
            targets.Sort((a, b) => a.Mark.Id.CompareTo(b.Mark.Id));
            var target = targets[_warpIndex++ % targets.Count];
            Warp(target._world.Player, target.transform.position + new Vector3(0f, -1.6f, 0f));
            GameFlowHUD.Instance?.Toast($"[테스트] {target.Mark.Name}({target.Mark.Kind}) 앞으로 이동", "map");
        }
#endif

        private void Update() {
#if UNITY_EDITOR
            TestWarp();
#endif
            UpdateSparkle();
            if (Discovered || _world == null || _world.Player == null) return;
            if (((Vector2)(_world.Player.position - transform.position)).sqrMagnitude > DiscoverRadius * DiscoverRadius) return;
            BbangRunState.DiscoveredLandmarks.Add(Mark.Id);
            var inventory = GameManager.Instance != null ? GameManager.Instance.Inventory : null;
            if (inventory != null && Mark.Reward > 0 && GameManager.Instance.IsGameStarted) inventory.AddMoney(Mark.Reward);
            ShowLabel();
            BbangWorldFx.Burst(transform.position + Vector3.up * .6f, 10);
            BbangSfx.Play("discover");
            _world.NotifyDiscovered(this);
            // 야영지 · 폐허 · 우물에는 누군가 남긴 레시피 쪽지가 있습니다(큰 보상 카드로 알려 줍니다).
            if (Mark.Kind == LandmarkKind.Camp || Mark.Kind == LandmarkKind.Ruins || Mark.Kind == LandmarkKind.Well) {
                Bbang.Kitchen.BbangRecipes.NextSource = "landmark";
                var learned = Bbang.Kitchen.BbangRecipes.LearnFromNote(new System.Random(Mark.Id * 7919 + BbangRunState.WorldSeed));
                Bbang.Kitchen.BbangRecipes.NextSource = null;
                if (learned != null) BbangWorldFx.FloatText(transform.position + Vector3.up * 1.2f, "레시피 쪽지!", true);
            }
            if (Interactive) GameFlowHUD.Instance?.Toast($"{Mark.Name}: E로 들러 보면 무언가 있을 것 같아요.", "star");
            BbangRunState.NotifyChanged();
        }

        // ── 모습 ────────────────────────────────────────────────────
        private SpriteRenderer Part(Sprite sprite, Vector2 offset, float height, bool solid, bool flip = false, bool native = false) {
            if (sprite == null) return null;
            var go = new GameObject(sprite.name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = native ? sprite : BbangPixelArt.FootPivot(sprite);
            renderer.spriteSortPoint = SpriteSortPoint.Pivot;
            renderer.flipX = flip;
            float nativeHeight = sprite.rect.height / sprite.pixelsPerUnit;
            float scale = native && height <= 0f ? 1f : height / Mathf.Max(.01f, nativeHeight);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            // 6차: 모든 소품 발밑에 둥근 그림자
            BbangDayWorld.AddShadow(go.transform, sprite.rect.width / sprite.pixelsPerUnit * scale * .7f, .32f);
            if (solid) {
                var collider = go.AddComponent<CircleCollider2D>();
                collider.radius = .3f / scale;
                collider.offset = new Vector2(0f, .08f / scale);
            }
            return renderer;
        }

        /// <summary>손으로 그린 소품을 원래 크기(32px = 1칸)로 놓습니다.</summary>
        private SpriteRenderer Prop(string name, Vector2 offset, bool solid, bool flip = false) {
            var sprite = _world.Palette != null ? _world.Palette.Prop(name) : null;
            return sprite != null ? Part(sprite, offset, 0f, solid, flip, true) : null;
        }

        private void BuildVisual(MonsterTaxi taxiTemplate) {
            var p = _world.Palette;
            Sprite Rock(int i) => p != null && p.rocks.Length > 0 ? p.rocks[i % p.rocks.Length] : null;
            Sprite Tuft(int i) => p != null && p.tufts.Length > 0 ? p.tufts[i % p.tufts.Length] : null;
            switch (Mark.Kind) {
                case LandmarkKind.TaxiStop:
                    // 정류장: 표지판 + 가로등 + 기다리는 숲 택시
                    if (p != null && p.taxiSign != null) Part(p.taxiSign, new Vector2(-1.1f, .25f), 1.25f, true, false, true);
                    else Part(BbangPixelArt.Sign, new Vector2(-.9f, .2f), 1.1f, true);
                    Prop("lamppost", new Vector2(-1.55f, -.05f), true);
                    Prop("bench", new Vector2(-.55f, .75f), true);
                    if (taxiTemplate != null) {
                        var taxi = Instantiate(taxiTemplate.gameObject, transform.position + new Vector3(.75f, -.15f, 0f), Quaternion.identity, transform);
                        taxi.name = "Taxi Stop";
                        taxi.SetActive(true);
                        // 예전 택시 그림(냉장고처럼 보이던 상자)은 숨기고 새 택시 그림을 씁니다. 상호작용(귀가)은 그대로입니다.
                        if (p != null && p.taxi != null) {
                            foreach (var r in taxi.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
                            var body = new GameObject("Taxi Art").AddComponent<SpriteRenderer>();
                            body.transform.SetParent(taxi.transform, false);
                            body.sprite = p.taxi;
                            body.spriteSortPoint = SpriteSortPoint.Pivot;
                            float native = p.taxi.rect.height / p.taxi.pixelsPerUnit;
                            float s = 1.05f / Mathf.Max(.01f, native) / Mathf.Max(.01f, taxi.transform.lossyScale.y);
                            body.transform.localScale = new Vector3(s, s, 1f);
                            body.gameObject.AddComponent<BbangTaxiIdle>();
                        }
                    }
                    break;
                case LandmarkKind.OldTree:
                    Part(p != null && p.deadTrees.Length > 0 ? p.deadTrees[0] : null, Vector2.zero, 3.6f, true);
                    Part(Rock(0), new Vector2(-1.1f, -.3f), .7f, true);
                    Prop("mushrooms", new Vector2(.7f, -.55f), false);
                    Prop("stump", new Vector2(1.2f, -.1f), true);
                    Part(Tuft(3), new Vector2(.35f, -.75f), .35f, false);
                    break;
                case LandmarkKind.Cairn:
                    Part(Rock(1), new Vector2(0f, 0f), 1f, true);
                    Part(Rock(2), new Vector2(.05f, .45f), .6f, false);
                    Part(Rock(0), new Vector2(-.7f, -.35f), .55f, true, true);
                    Part(Rock(4), new Vector2(.75f, -.3f), .45f, true);
                    Prop("flowers", new Vector2(-.3f, -.7f), false);
                    Prop("flowers2", new Vector2(.5f, -.75f), false);
                    break;
                case LandmarkKind.Well:
                    if (Prop("well", Vector2.zero, true) == null) Part(BbangPixelArt.Well, Vector2.zero, 1.5f, true);
                    Prop("barrel", new Vector2(.95f, -.25f), true);
                    Prop("flowers2", new Vector2(-.85f, -.35f), false);
                    break;
                case LandmarkKind.Scarecrow:
                    if (Prop("scarecrow", Vector2.zero, true) == null) Part(BbangPixelArt.Scarecrow, Vector2.zero, 2.1f, true);
                    Prop("haystack", new Vector2(1.05f, .1f), true);
                    Prop("fence", new Vector2(-.95f, -.35f), false);
                    break;
                case LandmarkKind.Camp:
                    if (Prop("tent", new Vector2(.1f, .35f), true) == null) Part(BbangPixelArt.Tent, new Vector2(0f, .3f), 1.6f, true);
                    Prop("campfire", new Vector2(-1.05f, -.55f), false);
                    Prop("crate", new Vector2(1.3f, -.2f), true);
                    Prop("log", new Vector2(-1.1f, .25f), true);
                    break;
                case LandmarkKind.Ruins:
                    Part(Rock(3), new Vector2(-.9f, .3f), 1.3f, true);
                    Part(Rock(3), new Vector2(.9f, .35f), 1.1f, true, true);
                    Part(Rock(1), new Vector2(-.3f, -.4f), .5f, true);
                    Prop("crate", new Vector2(.35f, -.55f), true);
                    Prop("signpost", new Vector2(1.45f, -.2f), true, true);
                    break;
                default:
                    Part(Rock(0), Vector2.zero, .6f, true);
                    break;
            }
        }

        // ── 장소마다 하루 한 번 할 수 있는 일 ──────────────────────────────
        private SpriteRenderer _sparkle;
        private float _sparkleCheckAt;
        private static int Today => GameManager.Instance != null ? GameManager.Instance.Date : 1;
        /// <summary>정류장은 택시가 따로 상호작용을 맡습니다.</summary>
        public bool Interactive => Mark != null && Mark.Kind != LandmarkKind.TaxiStop && Mark.Kind != LandmarkKind.Pond;
        public bool UsedToday => BbangRunState.LandmarkUsedToday(Mark.Id, Today);

        public string HintName => Mark != null ? Mark.Name : "장소";
        public string HintVerb => UsedToday ? (BbangStories.HasRead(Mark) ? "옛이야기 다시 듣기" : "· 오늘은 들렀어요") : Mark.Kind switch {
            LandmarkKind.Well => "물 마시고 쉬기",
            LandmarkKind.Camp => "보급품 뒤지기",
            LandmarkKind.Ruins => "조사하기",
            LandmarkKind.OldTree => "흔들어 보기",
            LandmarkKind.Scarecrow => "고쳐 주기",
            LandmarkKind.Cairn => "돌 올리고 소원 빌기",
            _ => "살펴보기"
        };

        private void BuildInteraction() {
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) gameObject.layer = layer;
            var trigger = gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = Mark.Kind == LandmarkKind.OldTree ? 1.6f : 1.3f;
            trigger.offset = new Vector2(0f, .3f);
            _sparkle = new GameObject("Available").AddComponent<SpriteRenderer>();
            _sparkle.transform.SetParent(transform, false);
            _sparkle.transform.localPosition = new Vector3(.2f, Mark.Kind == LandmarkKind.OldTree ? 3.2f : 1.7f, 0f);
            _sparkle.sprite = BbangPixelArt.Sparkle;
            _sparkle.sortingOrder = 3800;
            _sparkle.gameObject.AddComponent<BbangTwinkle>();
        }

        private void UpdateSparkle() {
            if (_sparkle == null || Time.unscaledTime < _sparkleCheckAt) return;
            _sparkleCheckAt = Time.unscaledTime + .5f;
            bool show = Discovered && !UsedToday;
            if (_sparkle.gameObject.activeSelf != show) _sparkle.gameObject.SetActive(show);
        }

        public void Interact(PlayerInventory inventory) {
            var game = GameManager.Instance;
            if (!Interactive || game == null || inventory == null || game.Phase != DailyPhase.Exploration) return;
            if (UsedToday) {
                // 오늘 이미 들렀으면 지금까지 읽은 이야기를 다시 볼 수 있어요.
                if (!ShowStory(true)) game.Notify($"{BbangKo.EunNeun(Mark.Name)} 오늘 이미 들렀어요. 내일 다시 와 봐요.");
                return;
            }
            switch (Mark.Kind) {
                case LandmarkKind.Well: Drink(); break;
                case LandmarkKind.Camp: Supplies(inventory); break;
                case LandmarkKind.Cairn: Wish(); break;
                case LandmarkKind.Ruins:
                    Challenge(inventory, "폐허 조사", "무너진 돌 틈을 차례로 살피기", MinigameType.Wasd, "leaf", () => RuinsReward(inventory),
                        "돌무더기가 무너져 내렸어요. 다시 E로 조사해 보세요.");
                    break;
                case LandmarkKind.OldTree:
                    Challenge(inventory, "고목 흔들기", "가지가 휘청일 때 맞춰 흔들기", MinigameType.Catching, "tree", () => {
                        GiveForage(inventory, 3, new[] { ForageHabitat.과수원, ForageHabitat.숲 }, "고목에서 열매가 우수수!");
                    }, "가지가 흔들리기만 했어요. 다시 E로 도전해 보세요.");
                    break;
                case LandmarkKind.Scarecrow:
                    Challenge(inventory, "허수아비 고치기", "짚을 힘껏 채워 넣기", MinigameType.Jack, "wrench", () => {
                        GiveForage(inventory, 3, new[] { ForageHabitat.밭, ForageHabitat.들판 }, "고마워요! 허수아비가 지키던 작물을 나눠 줬어요.");
                    }, "짚이 흘러내렸어요. 다시 E로 도전해 보세요.");
                    break;
            }
        }

        private Player PlayerComponent => _world != null && _world.Player != null ? _world.Player.GetComponent<Player>() : null;

        private void Challenge(PlayerInventory inventory, string title, string subtitle, MinigameType type, string icon, System.Action reward, string failNotice) {
            var game = GameManager.Instance;
            if (!game.CanFarm) { game.Notify("밤에는 위험해요. 해가 뜨면 다시 와 봐요."); return; }
            if (MinigameManager.Instance == null) { reward(); return; }
            float difficulty = _world.Forage != null ? Mathf.Clamp(_world.Forage.Distance01(Mark.Cell) * .9f - .2f, 0f, 1.2f) : 0f;
            MinigameManager.Instance.OpenGather(title, Mark.Name + " · " + subtitle, BbangTheme.Icon(icon), null, type, inventory, reward, null, failNotice, difficulty);
        }

        private void Finish(string floatText, bool accent = true) {
            BbangRunState.UseLandmark(Mark.Id, Today);
            BbangWorldFx.Burst(transform.position + Vector3.up * .6f, 12);
            BbangWorldFx.FloatText(transform.position + Vector3.up * 1.4f, floatText, accent);
            BbangSfx.Play("discover");
            UpdateSparkleNow();
            ShowStory(false);
        }

        private void UpdateSparkleNow() { _sparkleCheckAt = 0f; UpdateSparkle(); }

        /// <summary>이 장소의 이야기 한 조각을 보여 줍니다. again이면 새 조각 대신 마지막으로 읽은 조각을 다시.</summary>
        private bool ShowStory(bool again) {
            var hud = GameFlowHUD.Instance;
            if (hud == null) return false;
            int key = BbangStories.Key(Mark);
            int read = BbangRunState.StoryRead(key);
            var pages = BbangStories.For(Mark);
            if (pages.Length == 0) return false;
            int index;
            if (again) {
                if (read <= 0) return false;
                index = Mathf.Min(read, pages.Length) - 1;
            }
            else {
                if (read >= pages.Length) return false;
                index = read;
                BbangRunState.MarkStoryRead(key, read + 1);
            }
            hud.ShowStory(Mark.Name, $"옛이야기 · {BbangStories.MythTitle(Mark.Kind)} ({index + 1}/{pages.Length})", pages[index], BbangStories.Icon(Mark.Kind));
            return true;
        }

        private void Drink() {
            var player = PlayerComponent;
            if (player != null) {
                if (player.HealthCompo != null) player.HealthCompo.ResetHealth();
                if (player.MovementCompo != null) player.MovementCompo.RestoreStamina();
            }
            string line = "시원한 우물물! 체력과 기력이 가득 찼어요.";
            var rng = new System.Random(Mark.Id * 131 + Today * 7919 + BbangRunState.WorldSeed);
            if (rng.NextDouble() < .45) {
                int coins = rng.Next(20, 70);
                GameManager.Instance.Inventory.AddMoney(coins);
                line += $" 두레박에 동전 {coins}원이 걸려 올라왔어요.";
            }
            GameManager.Instance.Notify(line);
            Finish("기운이 난다!");
        }

        private void Supplies(PlayerInventory inventory) {
            GiveForage(inventory, 2, new[] { ForageHabitat.들판, ForageHabitat.밭, ForageHabitat.과수원, ForageHabitat.숲 },
                "누군가 두고 간 보급품을 챙겼어요. 모닥불 곁에서 잠시 쉬었어요.");
            var player = PlayerComponent;
            if (player != null && player.HealthCompo != null) player.HealthCompo.Heal(30);
        }

        private void Wish() {
            BbangRunState.GrantLuck(Today, 3);
            GameManager.Instance.Notify("돌 하나를 얹고 소원을 빌었어요. 오늘 덤불 세 곳에서 재료가 하나씩 더 나와요!");
            Finish("행운이 깃들었다");
        }

        private void RuinsReward(PlayerInventory inventory) {
            var rng = new System.Random(Mark.Id * 977 + Today * 131 + BbangRunState.WorldSeed);
            if (rng.NextDouble() < .35) {
                Bbang.Kitchen.BbangRecipes.NextSource = "landmark";
                var learned = Bbang.Kitchen.BbangRecipes.LearnFromNote(rng);
                Bbang.Kitchen.BbangRecipes.NextSource = null;
                if (learned != null) {
                    GameManager.Instance.Notify($"폐허 깊은 곳에서 오래된 레시피 쪽지「{learned.DisplayName}」{BbangKo.Particle(learned.DisplayName, "을", "를")} 찾았어요!");
                    Finish("레시피 쪽지!");
                    return;
                }
            }
            int coins = rng.Next(120, 261);
            GameManager.Instance.Inventory.AddMoney(coins);
            GiveForage(inventory, 1, new[] { ForageHabitat.숲, ForageHabitat.물가, ForageHabitat.꽃밭 }, $"돌 틈에서 옛 동전 {coins}원과 재료를 찾았어요.");
        }

        /// <summary>
        /// 그 지역 덤불에서 나오는 재료를 count개 줍니다. 가방에 못 담은 재료는 장소 옆 바닥에 두어 나중에 주울 수 있어요.
        /// </summary>
        private void GiveForage(PlayerInventory inventory, int count, ForageHabitat[] habitats, string line) {
            var forage = _world != null ? _world.Forage : null;
            if (forage == null || inventory == null) return;
            var rng = new System.Random(Mark.Id * 7 + Today * 104729 + BbangRunState.WorldSeed);
            var prefer = ForageHabitat.None;
            foreach (var h in habitats) prefer |= h;
            var got = new List<ItemSO>();
            int left = 0;
            for (int i = 0; i < count; i++) {
                // 7차: 장소가 있는 구역의 특산품(장소 성격에 맞는 쪽 먼저).
                var item = forage.RollAt(Mark.Cell, rng, false, prefer);
                if (item == null) continue;
                if (!inventory.AddItem(item, 1)) {
                    BbangDroppedItem.Drop(item, transform.position + new Vector3(-.6f + i * .6f, -.9f, 0f));
                    left++;
                    continue;
                }
                got.Add(item);
                BbangItemPop.Launch(item.Icon, transform.position + new Vector3((i - 1) * .4f, .8f, 0f), inventory.transform);
            }
            var names = new List<string>();
            foreach (var item in got) names.Add(item.DisplayName);
            GameManager.Instance.Notify(line + (names.Count > 0 ? " (" + string.Join(", ", names) + ")" : "")
                                        + (left > 0 ? $" 가방이 가득 차 {left}개는 바닥에 두었어요. 가방을 비우고 주워 가세요." : ""));
            Finish(got.Count > 0 ? "+" + got.Count + " 재료" : "바닥에 두었어요", true);
        }

        private void ShowLabel() {
            if (_label != null) return;
            _label = new GameObject("Name");
            _label.transform.SetParent(transform, false);
            _label.transform.localPosition = new Vector3(0f, Mark.Kind == LandmarkKind.OldTree ? 3.9f : 2.3f, 0f);
            var text = _label.AddComponent<TextMeshPro>();
            text.font = BbangTheme.Bold;
            text.text = Mark.Name;
            text.fontSize = 3.2f;
            text.color = BbangTheme.Paper;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(8f, 1f);
            var mesh = text.GetComponent<MeshRenderer>();
            mesh.sortingOrder = 3902;
            text.ForceMeshUpdate();
            float width = text.GetPreferredValues(Mark.Name).x + .5f;
            var board = new GameObject("Board").AddComponent<SpriteRenderer>();
            board.transform.SetParent(_label.transform, false);
            // 짙은 나무 이름판(스타듀밸리 표지판 느낌)
            board.sprite = BbangTheme.WorldPlate;
            board.drawMode = SpriteDrawMode.Sliced;
            board.size = new Vector2(width + .1f, .66f);
            board.sortingOrder = 3901;
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(_label.transform, false);
            shadow.transform.localPosition = new Vector3(.06f, -.06f, 0f);
            shadow.sprite = BbangTheme.WorldPlate;
            shadow.drawMode = SpriteDrawMode.Sliced;
            shadow.size = board.size;
            shadow.color = BbangTheme.ShadowTint;
            shadow.sortingOrder = 3900;
            _label.AddComponent<BbangFloat>();
        }
    }

    /// <summary>표지판이 살짝 떠 있는 듯 흔들립니다.</summary>
    public sealed class BbangFloat : MonoBehaviour {
        private Vector3 _base;
        private float _phase;
        private void Start() { _base = transform.localPosition; _phase = Random.value * 6f; }
        private void Update() => transform.localPosition = _base + new Vector3(0f, Mathf.Sin(Time.time * 1.6f + _phase) * .05f, 0f);
    }

    /// <summary>정류장 택시: 시동을 건 채 살짝 들썩입니다.</summary>
    public sealed class BbangTaxiIdle : MonoBehaviour {
        private Vector3 _base;
        private void Start() => _base = transform.localPosition;
        private void Update() {
            float t = Time.time * 9f;
            transform.localPosition = _base + new Vector3(0f, Mathf.Abs(Mathf.Sin(t)) * .012f, 0f);
        }
    }
}
