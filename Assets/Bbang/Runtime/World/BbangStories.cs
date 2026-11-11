namespace Bbang.World {
    /// <summary>
    /// 장소마다 전해 내려오는 숲의 옛이야기(신화). 같은 종류의 장소(우물 여러 개 등)는 이야기를 함께 이어 갑니다.
    /// 하루 한 번 장소에 들를 때마다 한 조각씩 들을 수 있어요.
    /// </summary>
    public static class BbangStories {
        private static readonly string[] Empty = new string[0];

        // 숲에 전해 내려오는 옛이야기. 동네 어르신이 들려주듯 한 조각씩.
        private static readonly string[] Well = {
            "옛날에 이 우물엔 할미 하나가 살았대.\n해가 지면 두레박을 내려서 달을 길어 올렸단다.\n그래서 그땐 숲에 깜깜한 밤이 없었대.",
            "어느 날 밤, 할미가 달을 반쯤 끌어올렸는데 두레박줄이 뚝 끊어졌대.\n달은 도로 우물 밑으로 가라앉았고,\n그날부터 숲에 진짜 밤이 생겼단다.",
            "그래서 지금도 우물 바닥이 희미하게 빛난대.\n밤에 그림자들이 우물가엔 얼씬도 못 하는 게,\n거기 아직 달이 잠겨 있어서래.",
        };

        private static readonly string[] Camp = {
            "아주 옛날엔 숲에 불이 없어서 다들 날것만 먹었대.\n보다 못한 작은 새 한 마리가\n해한테 불씨를 얻으러 날아갔단다.",
            "해는 불씨를 안 주려고 했대.\n새는 몰래 불씨 하나를 부리에 물고 도망쳤는데,\n내려오는 동안 온몸이 까맣게 그을렸대.",
            "그 새가 떨어뜨린 불씨로 처음 끓인 게 버섯국이었대.\n숲에서 처음 차린 밥상이었지.\n그래서 요리하는 새들은 다 까맣다나 뭐라나.",
        };

        private static readonly string[] Cairn = {
            "옛날에 산을 등에 지고 다니던 거인이 있었대.\n너무 무거워서 여기 앉아 잠깐 쉰다는 게\n그대로 잠들어 버렸단다.",
            "지나가던 짐승들이 거인 등에 돌을 하나씩 얹으면서 소원을 빌었대.\n거인이 깨어나면 다 들어줄 거라고 믿었다나.",
            "근데 돌이 쌓일수록 거인은 더 깊이 잠들었대.\n그래도 가끔 돌이 저절로 하나씩 굴러떨어진다는데,\n그게 소원이 이뤄졌다는 뜻이래.",
        };

        private static readonly string[] Ruins = {
            "옛날 여기 아주 큰 식당이 있었대.\n주인은 세상에서 제일 맛있는 요리를 만들고 싶어서\n밤마다 잠도 안 잤단다.",
            "어느 밤 그림자 하나가 찾아와서 그랬대.\n\"네 그림자를 주면 비법을 알려 주마.\"\n주인은 덥석 그러겠다고 했단다.",
            "요리는 정말 기막히게 맛있어졌대.\n근데 그림자 없는 주인은 해만 지면 조금씩 흐려지다가 결국 사라졌대.\n밤에 돌아다니는 그림자들은 아직도 제 주인을 찾는 거래.",
        };

        private static readonly string[] OldTree = {
            "옛날엔 이 나무가 하늘을 떠받치고 있었대.\n그래서 그땐 하늘이 지금보다 훨씬 높았단다.",
            "나무가 늙어서 허리가 굽자 하늘도 조금씩 내려앉았대.\n요즘 해가 금방 넘어가는 것도 그 때문이래.",
            "새들이 나무한테 미안해서 가지마다 둥지를 틀고 대신 노래를 불러 줬대.\n바람 불 때 나무가 우는 건,\n그 노래가 그리워서래.",
        };

        private static readonly string[] Scarecrow = {
            "옛날에 밭을 끔찍이 아끼는 농부가 있었대.\n밤마다 그림자가 씨앗을 훔쳐 가니까\n한숨도 안 자고 밭을 지켰단다.",
            "그렇게 백 날을 서 있었더니 발이 땅에 뿌리를 내리고\n몸은 짚처럼 가벼워졌대.\n그게 이 허수아비래.",
            "그래서 이 근처 밭엔 그림자가 잘 안 온대.\n밤에 허수아비 팔이 흔들리면,\n농부가 아직 밭을 지키고 있는 거래.",
        };

        /// <summary>장소마다 전해지는 옛이야기의 제목.</summary>
        public static string MythTitle(LandmarkKind kind) => kind switch {
            LandmarkKind.Well => "달 긷는 할미",
            LandmarkKind.Camp => "불씨를 물고 온 새",
            LandmarkKind.Cairn => "잠든 거인",
            LandmarkKind.Ruins => "그림자를 판 요리사",
            LandmarkKind.OldTree => "하늘을 받치던 나무",
            LandmarkKind.Scarecrow => "밭을 지킨 농부",
            _ => "옛이야기"
        };

        /// <summary>이야기 진행을 저장하는 열쇠. 같은 종류의 장소는 이야기를 공유합니다.</summary>
        public static int Key(Landmark mark) => mark == null ? -1 : Key(mark.Kind);
        public static int Key(LandmarkKind kind) => 1000 + (int)kind;

        public static string[] For(Landmark mark) => mark == null ? Empty : For(mark.Kind);

        public static string[] For(LandmarkKind kind) => kind switch {
            LandmarkKind.Well => Well,
            LandmarkKind.Camp => Camp,
            LandmarkKind.Cairn => Cairn,
            LandmarkKind.Ruins => Ruins,
            LandmarkKind.OldTree => OldTree,
            LandmarkKind.Scarecrow => Scarecrow,
            _ => Empty
        };

        /// <summary>아직 읽지 않은 조각이 남았는지.</summary>
        public static bool HasUnread(Landmark mark) => mark != null && BbangRunState.StoryRead(Key(mark)) < For(mark).Length;

        /// <summary>한 번이라도 읽은 조각이 있는지(다시 읽기 가능).</summary>
        public static bool HasRead(Landmark mark) => mark != null && BbangRunState.StoryRead(Key(mark)) > 0;

        public static string Icon(LandmarkKind kind) => kind switch {
            LandmarkKind.Well => "water",
            LandmarkKind.Camp => "flame",
            LandmarkKind.Cairn => "star",
            LandmarkKind.Ruins => "house",
            LandmarkKind.OldTree => "tree",
            LandmarkKind.Scarecrow => "leaf",
            _ => "scroll"
        };

        public static string KindName(LandmarkKind kind) => kind switch {
            LandmarkKind.Well => "우물",
            LandmarkKind.Camp => "야영지",
            LandmarkKind.Cairn => "돌무덤",
            LandmarkKind.Ruins => "폐허",
            LandmarkKind.OldTree => "고목",
            LandmarkKind.Scarecrow => "허수아비",
            _ => "장소"
        };

        public static readonly LandmarkKind[] StoryKinds = {
            LandmarkKind.Well, LandmarkKind.Camp, LandmarkKind.Cairn, LandmarkKind.Ruins, LandmarkKind.OldTree, LandmarkKind.Scarecrow
        };
    }
}
