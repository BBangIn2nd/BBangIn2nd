using Key._01.Scripts.Item;

namespace Bbang.World {
    /// <summary>낮 지도의 큰 지역. 식당을 둘러싼 마을 숲 바깥으로 네 방향에 판타지 지역이 펼쳐집니다.</summary>
    public enum WorldRegion { Village, Volcano, Jungle, Frost, Crystal }

    /// <summary>지역 · 서식지 이름과 그림(도감 · 지역 진입 타이틀 · 미니맵에서 함께 씁니다).</summary>
    public static class BbangRegions {
        public static readonly WorldRegion[] Outer = { WorldRegion.Volcano, WorldRegion.Jungle, WorldRegion.Frost, WorldRegion.Crystal };

        public static string Title(WorldRegion region) => region switch {
            WorldRegion.Volcano => "잿빛 화산",
            WorldRegion.Jungle => "안개 정글",
            WorldRegion.Frost => "서리 설원",
            WorldRegion.Crystal => "수정 협곡",
            _ => "마을 숲"
        };

        public static string Subtitle(WorldRegion region) => region switch {
            WorldRegion.Volcano => "뜨거운 재 위로 불씨가 날린다",
            WorldRegion.Jungle => "우거진 잎 아래, 늪이 숨을 쉰다",
            WorldRegion.Frost => "숨이 하얗게 얼어붙는 땅",
            WorldRegion.Crystal => "돌이 노래하는 반짝이는 골짜기",
            _ => "식당으로 돌아가는 익숙한 길"
        };

        public static string Icon(WorldRegion region) => region switch {
            WorldRegion.Volcano => "volcano",
            WorldRegion.Jungle => "palm",
            WorldRegion.Frost => "snow",
            WorldRegion.Crystal => "crystal",
            _ => "tree"
        };

        /// <summary>이 지역 덤불에서 나오는 재료의 서식지.</summary>
        public static ForageHabitat Habitats(WorldRegion region) => region switch {
            WorldRegion.Volcano => ForageHabitat.화산,
            WorldRegion.Jungle => ForageHabitat.정글 | ForageHabitat.늪,
            WorldRegion.Frost => ForageHabitat.설원,
            WorldRegion.Crystal => ForageHabitat.수정,
            _ => ForageHabitat.들판 | ForageHabitat.꽃밭 | ForageHabitat.과수원 | ForageHabitat.밭 | ForageHabitat.숲 | ForageHabitat.물가
        };

        public static readonly ForageHabitat[] AllHabitats = {
            ForageHabitat.들판, ForageHabitat.꽃밭, ForageHabitat.과수원, ForageHabitat.밭, ForageHabitat.숲, ForageHabitat.물가,
            ForageHabitat.화산, ForageHabitat.정글, ForageHabitat.설원, ForageHabitat.수정, ForageHabitat.늪
        };

        public static string HabitatPlace(ForageHabitat habitat) => habitat switch {
            ForageHabitat.들판 => "바람 들판",
            ForageHabitat.꽃밭 => "꽃 언덕",
            ForageHabitat.과수원 => "과수원",
            ForageHabitat.밭 => "버려진 밭",
            ForageHabitat.숲 => "검은 숲",
            ForageHabitat.물가 => "호숫가",
            ForageHabitat.화산 => "잿빛 화산",
            ForageHabitat.정글 => "안개 정글",
            ForageHabitat.설원 => "서리 설원",
            ForageHabitat.수정 => "수정 협곡",
            ForageHabitat.늪 => "정글 늪",
            _ => "숲"
        };

        public static string HabitatIcon(ForageHabitat habitat) => habitat switch {
            ForageHabitat.들판 => "leaf",
            ForageHabitat.꽃밭 => "sprout",
            ForageHabitat.과수원 => "apple",
            ForageHabitat.밭 => "shovel",
            ForageHabitat.숲 => "tree",
            ForageHabitat.물가 => "water",
            ForageHabitat.화산 => "volcano",
            ForageHabitat.정글 => "palm",
            ForageHabitat.설원 => "snow",
            ForageHabitat.수정 => "crystal",
            ForageHabitat.늪 => "swamp",
            _ => "leaf"
        };

        public static WorldRegion RegionOf(ForageHabitat habitat) => habitat switch {
            ForageHabitat.화산 => WorldRegion.Volcano,
            ForageHabitat.정글 or ForageHabitat.늪 => WorldRegion.Jungle,
            ForageHabitat.설원 => WorldRegion.Frost,
            ForageHabitat.수정 => WorldRegion.Crystal,
            _ => WorldRegion.Village
        };
    }
}
