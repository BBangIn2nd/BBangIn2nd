using System.Collections.Generic;
using Bbang.FX;
using Bbang.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 16차: 오후(영업 준비)의 도깨비 노름판. 판돈을 걸고 홀 · 짝을 고르면 도깨비가 사발 속 주사위 둘을 흔들어 엎어요.
/// 두 눈의 합이 고른 쪽이면 건 돈만큼 따고, 아니면 건 돈만큼 잃어요(반반, 1:1).
/// 가진 돈 안에서는 얼마든지 걸 수 있어요(한도 없음, 16차 추가 요청). 돈은 사발을 들어 올린 뒤에 오가고, 굴리는 도중 창을 닫아도 결과는 그대로 치러요.
/// </summary>
public partial class GameFlowHUD {
    private sealed class GambleRound {
        public int A, B, Bet;
        public bool PickOdd, Win, Stamped;
        public string Line;
        public bool Odd => (A + B) % 2 == 1;
    }

    private int _gambleBet = 100;
    private GambleRound _gambleLast, _gamblePending;
    private string _gambleIdleLine;
    private readonly List<BbangButton> _gambleButtons = new();

    private static readonly string[] GambleIdleLines = {
        "홀이냐 짝이냐, 한번 걸어 보게.", "사발 속은 나도 모른다네. 껄껄.", "오늘은 운이 좀 붙었나?", "장사 밑천은 남겨 두고 걸게나."
    };
    private static readonly string[] GambleWinLines = {
        "허허, 이번 판은 자네 몫일세.", "쳇, 사발이 자네 편이었구먼.", "운 좋은 사장일세!"
    };
    private static readonly string[] GambleLoseLines = {
        "껄껄, 이번엔 내가 먹었네!", "아이고, 아깝게 됐구먼.", "다음 판은 또 모르지."
    };

    private static string Pick(string[] lines) => lines[Random.Range(0, lines.Length)];

    private void OpenGamble() {
        _gambleLast = null;
        _gambleIdleLine = Pick(GambleIdleLines);
        ShowPage("gamble");
    }

    private void LeaveGamble() {
        SettleGamble();
        ShowPage("prepare");
    }

    private void BuildGamble() {
        _gambleButtons.Clear();
        int money = Game.Inventory.CurrentMoney;
        int maxBet = money;
        _gambleBet = Mathf.Clamp(_gambleBet, 0, maxBet);
        var doc = Document(1060, "도깨비 노름판", null, "dice", facts: new[] { ("coin", $"{money:N0}원", (string)null) });
        var columns = Row(doc, BbangTheme.S6, TextAnchor.UpperLeft);

        // 왼쪽: 사발과 주사위 둘
        var tableImg = BbangUI.Image(columns, BbangTheme.Inset, Color.white, "Table");
        BbangUI.Size(tableImg, 400, 380, 400, 380);
        var table = tableImg.rectTransform;
        var last = _gambleLast;
        var dieA = BbangDiceFace.Create(table, new Vector2(-46f, -60f), 72f);
        var dieB = BbangDiceFace.Create(table, new Vector2(46f, -60f), 72f);
        dieA.Set(last != null ? last.A : 3);
        dieB.Set(last != null ? last.B : 5);
        var bowlImg = BbangUI.Image(table, BowlSprite, Color.white, "Bowl");
        bowlImg.preserveAspect = true;
        var bowl = bowlImg.rectTransform;
        BbangUI.Place(bowl, new Vector2(.5f, .5f), new Vector2(.5f, .5f), BbangDiceTable.Covered, new Vector2(290f, 184f));
        var sum = BbangUI.Text(table, "", BbangTheme.TextL, BbangTheme.Ink, TextStyle.Bold, TextAlignmentOptions.Center);
        sum.textWrappingMode = TextWrappingModes.NoWrap;
        BbangUI.Place(sum.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 26f), new Vector2(380f, 48f));
        if (last != null) {
            bowl.anchoredPosition = BbangDiceTable.Lifted;
            bowl.localScale = Vector3.one * BbangDiceTable.LiftedScale;
            sum.text = $"{last.A} + {last.B} = {last.A + last.B} · {(last.Odd ? "홀" : "짝")}";
            // 결과 도장(창이 새로 그려질 때 한 번 쿵 찍혀요)
            var stamp = BbangUI.Image(table, BbangTheme.Chip, Color.white, "Result Stamp");
            BbangUI.HStack(stamp, 0f, BbangUI.Pad(BbangTheme.S5, BbangTheme.S5, BbangTheme.S2, BbangTheme.S2 + 2), TextAnchor.MiddleCenter);
            BbangUI.Fit(stamp, true, true);
            var srt = stamp.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(.5f, .5f);
            srt.anchoredPosition = new Vector2(-126f, -62f);
            srt.localRotation = Quaternion.Euler(0f, 0f, last.Win ? 8f : -8f);
            var st = BbangUI.Text(stamp.transform, last.Win ? $"+{last.Bet:N0}" : $"-{last.Bet:N0}", BbangTheme.TextXL, BbangTheme.Paper, TextStyle.Display, TextAlignmentOptions.Center);
            st.textWrappingMode = TextWrappingModes.NoWrap;
            if (!last.Stamped) { srt.localScale = Vector3.one * 1.7f; _stampTarget = srt; last.Stamped = true; }
        }

        // 오른쪽: 도깨비 말 · 판돈 · 홀짝
        var right = BbangUI.Rect("Bets", columns);
        BbangUI.VStack(right, BbangTheme.S4);
        BbangUI.Size(right, 530, -1, 530);
        var talk = BbangUI.Image(right, BbangTheme.Note, Color.white, "Dokkaebi");
        BbangUI.HStack(talk, BbangTheme.S3, BbangUI.Pad(BbangTheme.S5, BbangTheme.S5, BbangTheme.S3, BbangTheme.S3 + 2), TextAnchor.MiddleLeft);
        BbangUI.Icon(talk.transform, "talk", 30f, BbangTheme.InkSoft);
        var line = BbangUI.Text(talk.transform, last != null ? last.Line : _gambleIdleLine ?? GambleIdleLines[0], BbangTheme.TextM, BbangTheme.Ink, TextStyle.Bold);
        BbangUI.Size(line, -1, -1, -1, -1, 1);

        var betRow = Row(right, BbangTheme.S3, TextAnchor.MiddleCenter);
        BbangUI.Icon(betRow, "coin", 44f, BbangTheme.Ink);
        var bet = BbangUI.Text(betRow, $"{_gambleBet:N0}원", BbangTheme.TextXL, BbangTheme.Ink, TextStyle.Display, TextAlignmentOptions.Center);
        bet.textWrappingMode = TextWrappingModes.NoWrap;

        // 판돈: 더하기 네 가지 + 가진 돈 전부 + 비우기(두 줄)
        const int AllInBet = -2, ClearBet = -1;
        void Chip(RectTransform row, string label, int add) {
            var b = BbangUI.Button(row, label, () => {
                if (_gamblePending != null) return;
                int cap = Game.Inventory.CurrentMoney;
                int next = add == ClearBet ? 0 : add == AllInBet ? cap : Mathf.Min(cap, _gambleBet + add);
                if (next == _gambleBet) { BbangSfx.Play("fail", .5f); return; }
                _gambleBet = next;
                BbangSfx.Play("coin", .5f, add == ClearBet ? .8f : add == AllInBet ? 1.2f : 1f);
                ShowPage("gamble", true);
            }, ButtonStyle.Chip, null, BbangTheme.ControlHeightSmall);
            b.SetInteractable(add == ClearBet ? _gambleBet > 0 : _gambleBet < maxBet);
            _gambleButtons.Add(b);
        }
        var chips = Row(right, BbangTheme.S2, TextAnchor.MiddleCenter);
        Chip(chips, "+100", 100);
        Chip(chips, "+1,000", 1000);
        Chip(chips, "+10,000", 10000);
        var chips2 = Row(right, BbangTheme.S2, TextAnchor.MiddleCenter);
        Chip(chips2, "+100,000", 100000);
        Chip(chips2, "전부", AllInBet);
        Chip(chips2, "비우기", ClearBet);

        var picks = Row(right, BbangTheme.S4, TextAnchor.MiddleCenter);
        void PickButton(string label, bool odd) {
            var b = Action(picks, label, () => RollGamble(odd, table, bowl, dieA, dieB, sum), ButtonStyle.Primary, "dice", null, 76f);
            BbangUI.Size(b, 200, 76, 200, 76);
            b.SetInteractable(_gambleBet > 0 && _gambleBet <= money);
            _gambleButtons.Add(b);
        }
        PickButton("홀", true);
        PickButton("짝", false);

        var actions = Row(doc, BbangTheme.S3, TextAnchor.MiddleRight);
        var gap = BbangUI.Rect("Spacer", actions);
        BbangUI.Size(gap, -1, -1, -1, -1, 1);
        var back = Action(actions, "준비로 돌아가기", LeaveGamble, ButtonStyle.Normal, "left", "Esc");
        if (_firstSelectable == null) _firstSelectable = back.gameObject;
    }

    private void RollGamble(bool pickOdd, RectTransform table, RectTransform bowl, BbangDiceFace dieA, BbangDiceFace dieB, TextMeshProUGUI sum) {
        if (_gamblePending != null || Game == null || Game.Phase != DailyPhase.Preparation) return;
        int bet = _gambleBet;
        if (bet <= 0 || bet > Game.Inventory.CurrentMoney) { BbangSfx.Play("fail"); return; }
        var round = new GambleRound { A = Random.Range(1, 7), B = Random.Range(1, 7), Bet = bet, PickOdd = pickOdd };
        round.Win = round.Odd == pickOdd;
        round.Line = Pick(round.Win ? GambleWinLines : GambleLoseLines);
        _gamblePending = round;
        foreach (var b in _gambleButtons) if (b != null) b.SetInteractable(false);
        sum.text = "";
        var stamp = table.Find("Result Stamp");
        if (stamp != null) stamp.gameObject.SetActive(false);
        var anim = table.gameObject.AddComponent<BbangDiceTable>();
        anim.Play(bowl, () => { dieA.Set(round.A); dieB.Set(round.B); }, () => {
            SettleGamble();
            if (_page == "gamble") ShowPage("gamble", true);
        });
    }

    /// <summary>굴리던 판의 돈을 치러요(두 번 불러도 한 번만).</summary>
    private void SettleGamble() {
        var round = _gamblePending;
        if (round == null) return;
        _gamblePending = null;
        if (Game == null || Game.Inventory == null) return;
        if (round.Win) { Game.Inventory.AddMoney(round.Bet); BbangSfx.Play("coin", .9f); BbangSfx.Play("success", .6f); }
        else { Game.Inventory.TrySpendMoney(Mathf.Min(round.Bet, Game.Inventory.CurrentMoney)); BbangSfx.Play("fail", .6f); }
        _gambleLast = round;
        Game.SaveCampaign();
        _refreshAt = 0f;
    }

    private static Sprite _bowlSprite;
    private static Sprite BowlSprite => _bowlSprite != null ? _bowlSprite : _bowlSprite = Resources.Load<Sprite>("Bbang/UI/gamble_bowl");
}

/// <summary>16차: 노름판 주사위 한 알(흰 면 + 먹 점 9자리 중 필요한 것만 켜요).</summary>
public sealed class BbangDiceFace {
    private readonly Image[] _pips = new Image[9];
    private RectTransform _rect;

    public static BbangDiceFace Create(RectTransform parent, Vector2 pos, float size) {
        var face = new BbangDiceFace();
        var body = BbangUI.Image(parent, BbangTheme.Shape, new Color(1f, .98f, .94f), "Die");
        face._rect = body.rectTransform;
        BbangUI.Place(face._rect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, new Vector2(size, size));
        BbangUI.AddShadow(body, 4f);
        float g = size * .27f, pip = size * .2f;
        for (int i = 0; i < 9; i++) {
            var p = BbangUI.Image(face._rect, BbangTheme.Circle, BbangTheme.Ink, "Pip");
            BbangUI.Place(p.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2((i % 3 - 1) * g, (1 - i / 3) * g), new Vector2(pip, pip));
            face._pips[i] = p;
        }
        return face;
    }

    // 3×3 자리(0 왼쪽 위 … 8 오른쪽 아래)
    private static readonly int[][] Faces = {
        new int[0], new[] { 4 }, new[] { 0, 8 }, new[] { 0, 4, 8 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 }, new[] { 0, 2, 3, 5, 6, 8 }
    };

    public void Set(int n) {
        n = Mathf.Clamp(n, 1, 6);
        for (int i = 0; i < 9; i++) if (_pips[i] != null) _pips[i].enabled = System.Array.IndexOf(Faces[n], i) >= 0;
        if (_rect != null) _rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-9f, 9f));
    }
}

/// <summary>16차: 노름판 연출 — 사발을 덮고(0.25초) · 흔들고(0.9초) · 탁 내려놓고 · 들어 올려요(게임이 멈춘 창 위라 실제 시간으로).</summary>
public sealed class BbangDiceTable : MonoBehaviour {
    public static readonly Vector2 Covered = new(0f, -40f), Lifted = new(0f, 106f);
    public const float LiftedScale = .72f;
    private RectTransform _bowl;
    private System.Action _reveal, _done;
    private float _t;
    private int _step;
    private Vector2 _from;
    private float _fromScale;

    public void Play(RectTransform bowl, System.Action reveal, System.Action done) {
        _bowl = bowl;
        _reveal = reveal;
        _done = done;
        _from = bowl.anchoredPosition;
        _fromScale = bowl.localScale.x;
    }

    private void Update() {
        if (_bowl == null) { Destroy(this); return; }
        _t += Time.unscaledDeltaTime;
        // 덮기
        if (_t < .25f) {
            float k = _t / .25f;
            _bowl.anchoredPosition = Vector2.Lerp(_from, Covered, k * k);
            _bowl.localScale = Vector3.one * Mathf.Lerp(_fromScale, 1f, k);
            return;
        }
        if (_step == 0) { _step = 1; _bowl.anchoredPosition = Covered; _bowl.localScale = Vector3.one; _reveal?.Invoke(); BbangSfx.Play("rattle", .9f); }
        // 흔들기
        if (_t < 1.15f) {
            float s = _t * 34f;
            // 바닥에 댄 채 좌우로 흔들어요(들썩이면 사발 밑으로 주사위가 보여요).
            _bowl.anchoredPosition = Covered + new Vector2(Mathf.Sin(s) * 14f, 0f);
            _bowl.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(s * .9f) * 3f);
            return;
        }
        if (_step == 1) { _step = 2; _bowl.anchoredPosition = Covered; _bowl.localRotation = Quaternion.identity; BbangSfx.Play("clack", 1f); }
        // 잠깐 멈췄다가 들어 올리기
        if (_t < 1.45f) return;
        if (_t < 1.8f) {
            float k = (_t - 1.45f) / .35f;
            float e = 1f - (1f - k) * (1f - k);
            _bowl.anchoredPosition = Vector2.Lerp(Covered, BbangDiceTable.Lifted, e);
            _bowl.localScale = Vector3.one * Mathf.Lerp(1f, LiftedScale, e);
            return;
        }
        var done = _done;
        _done = null;
        Destroy(this);
        done?.Invoke();
    }

    private void OnDestroy() {
        // 창이 닫혀 연출이 끊겨도 돈은 치러요(GameFlowHUD.SettleGamble은 두 번 불러도 한 번만).
        _done?.Invoke();
        _done = null;
    }
}
