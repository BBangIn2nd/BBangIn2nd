using UnityEngine;

namespace Bbang.World {
    /// <summary>
    /// 먹물처럼 번지는 탐험 안개. 셀 좌표계 텍스처를 45도 돌리고 세로로 절반 눌러
    /// 아이소메트릭 지도와 정확히 겹치게 그립니다. 드러난 셀은 캠페인 내내 유지됩니다.
    /// </summary>
    public sealed class BbangFog : MonoBehaviour {
        private const int TexelsPerCell = 2;
        private BbangDayWorld _world;
        private BbangWorldData _data;
        private Texture2D _texture;
        private Color32[] _pixels;
        private byte[] _bits;
        private float[] _noise;
        private int _size;
        private bool _dirty;
        private float _uploadAt;
        private Vector2Int _lastCell = new(int.MinValue, int.MinValue);
        private SpriteRenderer _renderer;
        public float RevealRadius = 7f;
        public int NewlyRevealedToday { get; private set; }

        public void Init(BbangDayWorld world) {
            _world = world;
            _data = world.Data;
            _size = _data.Size * TexelsPerCell;
            _bits = BbangRunState.EnsureFog();
            _texture = new Texture2D(_size, _size, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Bbang Fog"
            };
            _pixels = new Color32[_size * _size];
            _noise = new float[_size * _size];
            var ink = new Color32(18, 16, 14, 255);
            for (int i = 0; i < _pixels.Length; i++) {
                _pixels[i] = ink;
                _noise[i] = BbangRunState.Hash(_data.Seed, i, 5) / (float)int.MaxValue;
            }
            // 저장된 셀은 바로 걷어냅니다.
            for (int ly = 0; ly < _data.Size; ly++)
            for (int lx = 0; lx < _data.Size; lx++) {
                int index = ly * _data.Size + lx;
                if ((_bits[index >> 3] & (1 << (index & 7))) == 0) continue;
                for (int ty = 0; ty < TexelsPerCell; ty++)
                for (int tx = 0; tx < TexelsPerCell; tx++)
                    _pixels[(ly * TexelsPerCell + ty) * _size + lx * TexelsPerCell + tx].a = 0;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
            BuildRenderer();
        }

        private void BuildRenderer() {
            // 부모: y 0.5 축소 / 자식: 45도 회전 → 셀 좌표 정사각형이 아이소메트릭 마름모가 됩니다.
            var squash = new GameObject("Fog (iso squash)").transform;
            squash.SetParent(transform, false);
            var grid = _world.Grid;
            Vector3 corner = grid.CellToWorld(new Vector3Int(_data.Center.x - _data.Half, _data.Center.y - _data.Half, 0));
            Vector3 opposite = grid.CellToWorld(new Vector3Int(_data.Center.x + _data.Half, _data.Center.y + _data.Half, 0));
            Vector3 center = (corner + opposite) * .5f;
            squash.position = new Vector3(center.x, center.y + grid.cellSize.y * .5f, -1f);
            squash.localScale = new Vector3(1f, grid.cellSize.y / grid.cellSize.x, 1f);
            var rotate = new GameObject("Fog").transform;
            rotate.SetParent(squash, false);
            rotate.localRotation = Quaternion.Euler(0, 0, 45f);
            // 셀 한 칸의 대각선 = cellSize.x 이므로 한 변 = cellSize.x / √2
            float side = grid.cellSize.x / Mathf.Sqrt(2f) * _data.Size;
            var sprite = Sprite.Create(_texture, new Rect(0, 0, _size, _size), new Vector2(.5f, .5f), _size / side);
            _renderer = rotate.gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite;
            _renderer.sortingOrder = 4000;
            _renderer.color = new Color(1f, 1f, 1f, .97f);
        }

        public bool IsRevealed(int x, int y) {
            if (!_data.Contains(x, y)) return false;
            int index = _data.Index(x, y);
            return (_bits[index >> 3] & (1 << (index & 7))) != 0;
        }

        public void RevealAround(Vector2Int cell, float radius) {
            float rT = radius * TexelsPerCell;
            float soft = 2.2f * TexelsPerCell;
            int cx = (cell.x - _data.Center.x + _data.Half) * TexelsPerCell + TexelsPerCell / 2;
            int cy = (cell.y - _data.Center.y + _data.Half) * TexelsPerCell + TexelsPerCell / 2;
            int r = Mathf.CeilToInt(rT + soft);
            int x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(_size - 1, cx + r);
            int y0 = Mathf.Max(0, cy - r), y1 = Mathf.Min(_size - 1, cy + r);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) {
                int i = y * _size + x;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                // 가장자리에 고정 잡음을 섞어 먹물이 번진 듯한 경계를 만듭니다.
                float edge = rT - soft * (.35f + _noise[i] * .65f);
                float alpha = Mathf.Clamp01((d - edge) / soft);
                byte a = (byte)(alpha * 255f);
                if (a >= _pixels[i].a) continue;
                _pixels[i].a = a;
                _dirty = true;
                if (a < 110) MarkCell(x / TexelsPerCell, y / TexelsPerCell);
            }
        }

        private void MarkCell(int lx, int ly) {
            int index = ly * _data.Size + lx;
            int mask = 1 << (index & 7);
            if ((_bits[index >> 3] & mask) != 0) return;
            _bits[index >> 3] = (byte)(_bits[index >> 3] | mask);
            NewlyRevealedToday++;
        }

        private void LateUpdate() {
            if (_world == null || _world.Player == null) return;
            var cell = _world.WorldToCell(_world.Player.position);
            if (cell != _lastCell) {
                _lastCell = cell;
                RevealAround(cell, RevealRadius);
            }
            if (_dirty && Time.unscaledTime >= _uploadAt) {
                _dirty = false;
                _uploadAt = Time.unscaledTime + .12f;
                _texture.SetPixels32(_pixels);
                _texture.Apply(false, false);
            }
        }

        private void OnDestroy() {
            if (_texture != null) Destroy(_texture);
        }
    }
}
