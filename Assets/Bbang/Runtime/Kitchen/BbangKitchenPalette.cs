using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bbang.Kitchen {
    /// <summary>
    /// 밤 식당을 짓는 그림 목록(2D Restaurant Bundle + Bbang/Art/Kitchen).
    /// 에디터에서 처음 실행할 때 Resources/Bbang/BbangKitchenPalette.asset으로 자동 생성됩니다.
    /// </summary>
    public sealed class BbangKitchenPalette : ScriptableObject {
        public const int CurrentVersion = 5;
        public const string ResourcePath = "Bbang/BbangKitchenPalette";
        public const string AssetPath = "Assets/Resources/Bbang/BbangKitchenPalette.asset";
        private const string Bundle = "Assets/2D Restaurant Bundle/Sprite/Scene/";
        private const string Art = "Assets/Bbang/Art/Kitchen/";
        private const string Guests = "Assets/Bbang/Art/Guests/";
        /// <summary>손님 몬스터 종류 수(monster_00 ~ monster_39). 그림을 더 넣으면 이 수와 BbangKitchen.GuestNames를 함께 늘리세요.</summary>
        public const int GuestKinds = 40;

        public int version;
        [Header("2D Restaurant Bundle")]
        public Sprite tileKitchen;
        public Sprite tileDining, wallKitchen, wallDining, door, counter, counterLong, cooker, fridge, sink, cabinet,
            table, bigTable, stool, vase, garland, potRack, knifeRack, menuBoard, menuStrip;
        [Header("이상한 손님들 그림")]
        public Sprite chef;
        public Sprite merchant;
        public Sprite lantern, pan, board, pitcher, plate, cloche, windowNight, rug;
        /// <summary>10차: 손님은 몬스터(Art/Guests/monster_NN_a = 기본 얼굴, _b = 웃는 얼굴). 15차: 20종 → 40종(검은 실루엣 20종 추가).</summary>
        public Sprite[] guests = new Sprite[0];
        public Sprite[] guestsHappy = new Sprite[0];
        /// <summary>10차: 알바 옷(주방 = 머릿수건 + 앞치마, 서빙 = 조끼 + 나비넥타이).</summary>
        public Sprite helperCook, helperServer;
        /// <summary>10차: 구인 공고를 보고 찾아온 사람들의 얼굴(예전 손님 새 그림).</summary>
        public Sprite[] applicants = new Sprite[0];

        public bool IsComplete => tileKitchen != null && tileDining != null && wallKitchen != null && counter != null && cooker != null
                                  && table != null && chef != null && guests != null && guests.Length > 0
                                  && helperCook != null && helperServer != null && applicants != null && applicants.Length > 0;

        private static BbangKitchenPalette _cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _cached = null;

        public static BbangKitchenPalette Load() {
            if (_cached != null) return _cached;
            _cached = Resources.Load<BbangKitchenPalette>(ResourcePath);
#if UNITY_EDITOR
            if (_cached == null || _cached.version != CurrentVersion || !_cached.IsComplete) _cached = BuildInEditor();
#endif
            if (_cached == null) Debug.LogWarning("[Bbang] 식당 팔레트가 없습니다. 에디터에서 한 번 실행해 Resources/Bbang/BbangKitchenPalette.asset을 만들어 주세요.");
            return _cached;
        }

#if UNITY_EDITOR
        [MenuItem("이상한 손님들/밤 식당 팔레트 다시 만들기")]
        private static void RebuildMenu() {
            _cached = null;
            EditorGUIUtility.PingObject(BuildInEditor());
        }

        public static BbangKitchenPalette BuildInEditor() {
            var palette = AssetDatabase.LoadAssetAtPath<BbangKitchenPalette>(AssetPath);
            bool created = palette == null;
            if (created) palette = CreateInstance<BbangKitchenPalette>();
            Sprite B(string file) => LoadSprite(Bundle + file + ".png");
            Sprite A(string file) => LoadSprite(Art + file + ".png");
            palette.tileKitchen = B("tile1");
            palette.tileDining = B("tile2");
            palette.wallKitchen = B("wall1");
            palette.wallDining = B("wall2");
            palette.door = B("door");
            palette.counter = B("counter1");
            palette.counterLong = B("counter2");
            palette.cooker = B("cooker");
            palette.fridge = B("Refrigerator");
            palette.sink = B("sink");
            palette.cabinet = B("cabinet");
            palette.table = B("table2");
            palette.bigTable = B("table1");
            palette.stool = B("stool");
            palette.vase = B("decor1");
            palette.garland = B("garland");
            palette.potRack = B("hang1");
            palette.knifeRack = B("hang2");
            palette.menuBoard = B("menu1");
            palette.menuStrip = B("menu2");
            palette.chef = A("chef");
            palette.merchant = A("merchant");
            palette.lantern = A("lantern");
            palette.pan = A("pan");
            palette.board = A("board");
            palette.pitcher = A("pitcher");
            palette.plate = A("plate");
            palette.cloche = A("cloche");
            palette.windowNight = A("window_night");
            palette.rug = A("rug");
            palette.applicants = new[] { "guest_tophat", "guest_beret", "guest_flower", "guest_glasses", "guest_cap", "guest_bow" }
                .Select(A).Where(s => s != null).ToArray();
            palette.helperCook = A("helper_cook");
            palette.helperServer = A("helper_server");
            var faces = Enumerable.Range(0, GuestKinds).Select(i => (LoadSprite($"{Guests}monster_{i:00}_a.png"), LoadSprite($"{Guests}monster_{i:00}_b.png")))
                .Where(p => p.Item1 != null).ToArray();
            palette.guests = faces.Select(p => p.Item1).ToArray();
            palette.guestsHappy = faces.Select(p => p.Item2 != null ? p.Item2 : p.Item1).ToArray();
            palette.version = CurrentVersion;
            if (created) {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Bbang")) AssetDatabase.CreateFolder("Assets/Resources", "Bbang");
                AssetDatabase.CreateAsset(palette, AssetPath);
            }
            else EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Bbang] 밤 식당 팔레트 준비 완료 · 완전함: {palette.IsComplete} · 손님 그림 {palette.guests.Length}");
            return palette;
        }

        private static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal).FirstOrDefault();
#endif
    }
}
