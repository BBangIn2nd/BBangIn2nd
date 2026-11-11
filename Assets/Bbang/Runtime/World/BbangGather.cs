using Bbang.Minigames;
using Key._01.Scripts.Item;
using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 채집 규칙 한곳 모음: 재료마다 채집 미니게임 종류(연타 · 타이밍 · 순서 · 받기 · 당기기 · 캐기)와
    /// 숙련도 효과(1단계마다 채집 속도 +10%, 10단계면 미니게임 없이 바로 채집).
    /// </summary>
    public static class BbangGather {
        public const int MaxLevel = 10;

        /// <summary>숙련도별 채집 속도 배율(1.0 ~ 2.0).</summary>
        public static float SpeedMultiplier(int level) => 1f + Mathf.Clamp(level, 0, MaxLevel) * .1f;

        /// <summary>숙련도 10: 미니게임 없이 바로 채집.</summary>
        public static bool Instant(int level) => level >= MaxLevel;

        public static GatherStyle StyleOf(ItemSO item) {
            if (item == null) return GatherStyle.연타;
            if (item.gatherStyle != GatherStyle.Auto) return item.gatherStyle;
            var h = item.habitat;
            if ((h & (ForageHabitat.과수원 | ForageHabitat.정글)) != 0) return GatherStyle.받기;
            if ((h & ForageHabitat.밭) != 0) return GatherStyle.캐기;
            if ((h & (ForageHabitat.물가 | ForageHabitat.늪)) != 0) return GatherStyle.당기기;
            if ((h & (ForageHabitat.숲 | ForageHabitat.설원)) != 0) return GatherStyle.타이밍;
            if ((h & (ForageHabitat.꽃밭 | ForageHabitat.수정)) != 0) return GatherStyle.순서;
            if ((h & ForageHabitat.화산) != 0) return GatherStyle.연타;
            return (Mathf.Abs(item.itemID) % 6) switch {
                0 => GatherStyle.연타, 1 => GatherStyle.타이밍, 2 => GatherStyle.순서,
                3 => GatherStyle.받기, 4 => GatherStyle.당기기, _ => GatherStyle.캐기
            };
        }

        public static string StyleName(GatherStyle style) => style switch {
            GatherStyle.타이밍 => "타이밍 따기",
            GatherStyle.순서 => "순서대로 헤치기",
            GatherStyle.받기 => "떨어뜨려 받기",
            GatherStyle.당기기 => "번갈아 당기기",
            GatherStyle.캐기 => "깊이 맞춰 캐기",
            _ => "연타로 뽑기"
        };

        public static string StyleIcon(GatherStyle style) => style switch {
            GatherStyle.타이밍 => "clock",
            GatherStyle.순서 => "move",
            GatherStyle.받기 => "basket",
            GatherStyle.당기기 => "hand",
            GatherStyle.캐기 => "shovel",
            _ => "bolt"
        };

        public static string StyleName(ItemSO item) => StyleName(StyleOf(item));
        public static string StyleIcon(ItemSO item) => StyleIcon(StyleOf(item));

        /// <summary>제한 시간(초). 받기 · 캐기는 한 번에 여러 번 해야 해서 조금 더 줍니다.</summary>
        public static float TimeLimit(GatherStyle style, float difficulty) => style switch {
            GatherStyle.순서 => 7f,
            GatherStyle.받기 => 12f,
            GatherStyle.캐기 => 10f,
            GatherStyle.당기기 => 9f,
            _ => 8f
        } + difficulty * 1.2f;

        public static BbangMinigame Open(GatherStyle style, MinigameSetup setup, int level, bool mastered) => style switch {
            GatherStyle.타이밍 => BbangMinigame.Open<TimingMinigame>(setup, level, mastered),
            GatherStyle.순서 => BbangMinigame.Open<SequenceMinigame>(setup, level, mastered),
            GatherStyle.받기 => BbangMinigame.Open<CatchMinigame>(setup, level, mastered),
            GatherStyle.당기기 => BbangMinigame.Open<TugMinigame>(setup, level, mastered),
            GatherStyle.캐기 => BbangMinigame.Open<DigMinigame>(setup, level, mastered),
            _ => BbangMinigame.Open<MashMinigame>(setup, level, mastered)
        };

        /// <summary>미니게임 머리글 아래 한 줄(숙련도 · 속도).</summary>
        public static string Subtitle(int level) =>
            $"숙련도 {level}"; // 9차: 효과(채집 속도 %)는 적지 않아요

        /// <summary>10차: 미니게임 제목 옆 명판 글자.</summary>
        public static string Badge(int level) => $"숙련도 {Mathf.Clamp(level, 0, MaxLevel)}/{MaxLevel}";
    }
}
