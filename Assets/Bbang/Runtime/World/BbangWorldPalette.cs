using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bbang.World {
    /// <summary>
    /// 낮 월드에서 쓰는 기존 숲 에셋(아이소메트릭 타일 · 나무 · 바위 · 풀) 목록.
    /// 에디터에서는 자동으로 만들어지고(Resources/Bbang/BbangWorldPalette), 빌드에는 그대로 포함됩니다.
    /// </summary>
    public sealed class BbangWorldPalette : ScriptableObject {
        public const int CurrentVersion = 3;
        public const string ResourcePath = "Bbang/BbangWorldPalette";
        public const string AssetPath = "Assets/Resources/Bbang/BbangWorldPalette.asset";
        private const string Pack = "Assets/NightTeam/08_Assets/Forest Isometric Pack Free/";

        public int version;
        [Tooltip("Forest Isometric Pack의 Tileset/Slice N (인덱스 = N-1)")]
        public Sprite[] tiles = new Sprite[88];
        public Sprite[] trees = new Sprite[0];
        public Sprite[] deadTrees = new Sprite[0];
        public Sprite[] rocks = new Sprite[0];
        public Sprite[] tufts = new Sprite[0];
        [Tooltip("손으로 그린 숲 소품(BbangWorldData.PropNames 순서)")]
        public Sprite[] props = new Sprite[0];
        public Sprite taxi, taxiSign, pepper;
        [Tooltip("1:1 마름모 바닥 타일(GroundNames 순서)")]
        public Sprite[] ground = new Sprite[0];

        /// <summary>1:1 마름모 바닥 타일 이름. 0~15 = 풀/흙 경계(꼭짓점 풀 비트 N8 E4 S2 W1), 그 뒤는 지역별 바닥.</summary>
        public static readonly string[] GroundNames = {
            "edge_00", "edge_01", "edge_02", "edge_03", "edge_04", "edge_05", "edge_06", "edge_07",
            "edge_08", "edge_09", "edge_10", "edge_11", "edge_12", "edge_13", "edge_14", "edge_15",
            "meadow_0", "meadow_1", "meadow_2", "forest_0", "forest_1", "forest_2", "flowers_0", "flowers_1",
            "orchard_0", "orchard_1", "dirt_0", "dirt_1", "farm_0", "water_0", "water_1", "plaza_0", "plaza_1"
        };
        public const int GroundMeadow = 16, GroundForest = 19, GroundFlowers = 22, GroundOrchard = 24, GroundDirt = 26,
            GroundFarm = 28, GroundWater = 29, GroundPlaza = 31;

        /// <summary>새 1:1 바닥 타일이 모두 있는지(없으면 예전 2:1 숲 팩 타일로 그립니다).</summary>
        public bool HasFlatGround => ground != null && ground.Length == GroundNames.Length && ground.All(g => g != null);

        public Sprite Tile(int slice) => slice >= 1 && slice <= tiles.Length ? tiles[slice - 1] : null;
        public Sprite Prop(int id) => props != null && id >= 0 && id < props.Length ? props[id] : null;
        public Sprite Prop(string name) => Prop(System.Array.IndexOf(BbangWorldData.PropNames, name));

        private static BbangWorldPalette _cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _cached = null;

        public static BbangWorldPalette Load() {
            if (_cached != null) return _cached;
            _cached = Resources.Load<BbangWorldPalette>(ResourcePath);
#if UNITY_EDITOR
            // 새 그림이 아직 가져오기 전이라 비어 있던 칸이 있으면 다시 모읍니다.
            if (_cached == null || _cached.version != CurrentVersion || _cached.props == null || _cached.props.Any(p => p == null) ||
                _cached.pepper == null || _cached.taxi == null || !_cached.HasFlatGround) _cached = BuildInEditor();
#endif
            if (_cached == null) Debug.LogWarning("[Bbang] 월드 팔레트가 없습니다. 에디터에서 한 번 실행해 Resources/Bbang/BbangWorldPalette.asset을 만들어 주세요.");
            return _cached;
        }

#if UNITY_EDITOR
        [MenuItem("이상한 손님들/낮 월드 팔레트 다시 만들기")]
        private static void RebuildMenu() {
            _cached = null;
            var palette = BuildInEditor();
            EditorGUIUtility.PingObject(palette);
        }

        public static BbangWorldPalette BuildInEditor() {
            var palette = AssetDatabase.LoadAssetAtPath<BbangWorldPalette>(AssetPath);
            bool created = palette == null;
            if (created) palette = CreateInstance<BbangWorldPalette>();
            palette.tiles = new Sprite[88];
            for (int i = 1; i <= 88; i++) palette.tiles[i - 1] = LoadSprite($"Tileset/Slice {i}.png");
            palette.trees = new[] { "Trees/Tree_1.png", "Trees/Tree_2.png", "Trees/Tree_3.png" }
                .Select(LoadSprite).Where(s => s != null).ToArray();
            palette.deadTrees = new[] { "Trees/death_Tree_2.png", "Trees/death_Tree_3.png" }
                .Select(LoadSprite).Where(s => s != null).ToArray();
            palette.rocks = Enumerable.Range(1, 5).Select(i => LoadSprite($"Rocks/Slice {i}.png")).Where(s => s != null).ToArray();
            palette.tufts = Enumerable.Range(1, 17).Select(i => LoadSprite($"Leaves/Slice {i}.png")).Where(s => s != null).ToArray();
            palette.props = BbangWorldData.PropNames.Select(n => LoadArt($"Props/{n}.png")).ToArray();
            palette.taxi = LoadArt("taxi.png");
            palette.taxiSign = LoadArt("taxi_sign.png");
            palette.pepper = LoadArt("pepper.png");
            palette.ground = GroundNames.Select(n => LoadArt($"Ground/{n}.png")).ToArray();
            palette.version = CurrentVersion;
            if (created) {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/Bbang")) AssetDatabase.CreateFolder("Assets/Resources", "Bbang");
                AssetDatabase.CreateAsset(palette, AssetPath);
            }
            else EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            int missing = palette.tiles.Count(t => t == null);
            Debug.Log($"[Bbang] 낮 월드 팔레트 준비 완료 · 타일 {88 - missing}/88 · 나무 {palette.trees.Length} · 바위 {palette.rocks.Length} · 풀 {palette.tufts.Length}" +
                      $" · 소품 {palette.props.Count(p => p != null)}/{palette.props.Length} · 택시 {(palette.taxi != null)} · 피퍼 {(palette.pepper != null)}" +
                      $" · 바닥 {palette.ground.Count(g => g != null)}/{GroundNames.Length}");
            return palette;
        }

        private const string Art = "Assets/Bbang/Art/World/";

        private static Sprite LoadArt(string relative) =>
            AssetDatabase.LoadAllAssetsAtPath(Art + relative).OfType<Sprite>().FirstOrDefault();

        private static Sprite LoadSprite(string relative) {
            return AssetDatabase.LoadAllAssetsAtPath(Pack + relative).OfType<Sprite>()
                .OrderBy(s => s.name, System.StringComparer.Ordinal).FirstOrDefault();
        }
#endif

        /// <summary>팔레트가 없을 때 장면에 이미 있는 그림을 긁어모아 최소한으로 동작하게 합니다.</summary>
        public static BbangWorldPalette FromScene() {
            var palette = CreateInstance<BbangWorldPalette>();
            palette.hideFlags = HideFlags.DontSave;
            Sprite ground = null;
            foreach (var map in Object.FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                var used = new UnityEngine.Tilemaps.TileBase[4];
                int count = map.GetUsedTilesNonAlloc(used);
                for (int i = 0; i < count && ground == null; i++)
                    if (used[i] is UnityEngine.Tilemaps.Tile tile && tile.sprite != null) ground = tile.sprite;
            }
            for (int i = 0; i < palette.tiles.Length; i++) palette.tiles[i] = ground;
            var trees = new List<Sprite>();
            var rocks = new List<Sprite>();
            foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (renderer.sprite == null) continue;
                string n = renderer.sprite.name;
                if (n.StartsWith("Tree") && !trees.Contains(renderer.sprite)) trees.Add(renderer.sprite);
                else if (n.StartsWith("Slice") && renderer.sprite.rect.width > 20 && !rocks.Contains(renderer.sprite)) rocks.Add(renderer.sprite);
            }
            palette.trees = trees.ToArray();
            palette.rocks = rocks.ToArray();
            palette.version = CurrentVersion;
            return palette;
        }
    }
}
