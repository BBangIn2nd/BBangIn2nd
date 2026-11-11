using UnityEngine;

namespace Bbang.Kitchen {
    /// <summary>
    /// 식당 바닥의 아이소메트릭 좌표. 격자(gx, gy)에서 gx는 화면 오른쪽 위, gy는 왼쪽 위로 뻗습니다.
    /// 타일 한 칸 = 2D Restaurant Bundle 바닥 그림(638×366px 윗면, 640 PPU).
    /// </summary>
    public static class BbangIso {
        public const float HW = 319f / 640f;
        public const float HH = 183f / 640f;
        public static Vector3 World(float gx, float gy) => new((gx - gy) * HW, (gx + gy) * HH, 0f);
        public static Vector3 World(Vector2 g) => World(g.x, g.y);
        public static Vector2 ToGrid(Vector3 w) => new((w.x / HW + w.y / HH) * .5f, (w.y / HH - w.x / HW) * .5f);
    }

    public enum StationKind { Board, Stove, Oven, Drinks, Pass, Fridge }

    /// <summary>
    /// 진상 손님 성격. 재촉쟁이(인내심 짧음 · 빨리 주면 팁 많이), 까다로운 미식가(별 셋만 인정),
    /// 변덕쟁이(기다리다 주문을 바꿈), 수상한 손님(먹고 도망갈 수 있음 · E로 붙잡기),
    /// 14차: 난동꾼(주문하고 조금 지나거나 요리를 받으면 난동: 요리사를 때리거나 물건을 던짐 · 배트로 날려 보내면 제값을 냄).
    /// </summary>
    public enum GuestTrait { None, Impatient, Picky, Fickle, Dasher, Brawler }

    public static class GuestTraits {
        public static string Label(GuestTrait trait) => trait switch {
            GuestTrait.Impatient => "재촉쟁이",
            GuestTrait.Picky => "까다로운 미식가",
            GuestTrait.Fickle => "변덕쟁이",
            GuestTrait.Dasher => "수상한 손님",
            GuestTrait.Brawler => "난동꾼",
            _ => ""
        };

        public static string Hint(GuestTrait trait) => trait switch {
            GuestTrait.Impatient => "금방 화내요 · 빨리 주면 팁 두둑",
            GuestTrait.Picky => "별 셋만 제값을 내요",
            GuestTrait.Fickle => "기다리다 주문을 바꿔요",
            GuestTrait.Dasher => "먹고 도망갈지도 몰라요",
            GuestTrait.Brawler => "곧 난동을 부려요 · 좌클릭 배트로 쫓아내면 제값",
            _ => ""
        };
    }

    /// <summary>완성된 요리 한 접시.</summary>
    public sealed class BbangDish {
        public MenuSO Menu;
        public int Stars;
        public bool Burnt;
        public BbangDish(MenuSO menu, int stars, bool burnt = false) { Menu = menu; Stars = Mathf.Clamp(stars, 1, 3); Burnt = burnt; }
        public string StarText => new string('★', Stars) + new string('☆', 3 - Stars);
    }

    /// <summary>손님 한 명의 주문. 손님이 자리에 앉아 말하면 Visible이 됩니다.</summary>
    public sealed class BbangOrder {
        public int Id;
        public MenuSO Menu;
        public BbangGuest Guest;
        public bool Visible;
        /// <summary>변덕쟁이가 주문을 바꿨음(주문표를 다시 그립니다).</summary>
        public bool Changed;
        public float Patience01 => Guest != null ? Guest.Patience01 : 0f;
    }

    public sealed class KitchenTable {
        public int Index;
        public Vector2Int Table, Seat;
        public bool FaceLeft;
        public BbangGuest Guest;
        public Transform Top;          // 식탁 윗면(음식을 올려 둠)
        public BbangGlowLight Light;
        public SpriteRenderer LanternFlame;
        public int Number => Index + 1;
    }

    public sealed class NightSummary {
        public int Revenue, Tips, Served, Lost, Leftovers, RepDelta, Guests, Troublemakers, Dashed, Caught, Wages;
        /// <summary>14차: 난동꾼에게 빼앗긴 돈 · 배트로 날려 보낸 난동꾼 수.</summary>
        public int BrawlLoss, Launched;
        public float StarSum;
        public bool SoldOut;
        public string BestDish;
        public float AvgStars => Served > 0 ? StarSum / Served : 0f;
    }

    /// <summary>
    /// 식당 조명 하나. 2D 조명(Light2D) 대신 화면 위 어둠 막(BbangKitchen의 Shade)에 구멍을 뚫는 방식이라
    /// 재질 · 렌더러 설정과 상관없이 항상 같은 모습으로 보입니다.
    /// </summary>
    public sealed class BbangGlowLight {
        public static readonly System.Collections.Generic.List<BbangGlowLight> Active = new();
        public Vector3 Position;
        public float Radius = 2f;
        public float intensity;
        public string Name;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();
    }

    internal static class BbangLight {
        public static BbangGlowLight Create(Transform parent, string name, Vector3 position, float intensity, float radius = 2f) {
            var light = new BbangGlowLight { Name = name, Position = position, intensity = intensity, Radius = radius };
            BbangGlowLight.Active.Add(light);
            return light;
        }
    }
}
