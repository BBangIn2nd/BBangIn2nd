using UnityEngine;

namespace Key._01.Scripts.Player {
    [CreateAssetMenu(fileName = "HuntingWeapon", menuName = "Key/SO/Hunting Weapon")]
    public class HuntingWeaponSO : ScriptableObject {
        [Tooltip("저장 파일에서 사용하는 고유 번호입니다. 출시 후 변경하지 마세요.")]
        public int weaponId;
        public string weaponName;
        [TextArea] public string description;
        public Sprite sprite;
        [Tooltip("바닥과 장착 상태에 표시할 그림의 월드 높이입니다. 판정 크기는 바꾸지 않습니다.")]
        [Min(.05f)] public float visualHeight = .75f;
        [Min(1)] public int attackDamage = 1;
        [Min(0.1f)] public float attackCastTime = 0.3f;
        public Vector2 attackRange = Vector2.one;
        public string DisplayName => string.IsNullOrWhiteSpace(weaponName) ? name : weaponName;

        private void OnValidate() {
            visualHeight = Mathf.Max(.05f, visualHeight);
            attackDamage = Mathf.Max(1, attackDamage);
            attackCastTime = Mathf.Max(0.1f, attackCastTime);
            attackRange = new Vector2(Mathf.Max(0.1f, attackRange.x), Mathf.Max(0.1f, attackRange.y));
        }
    }
}
