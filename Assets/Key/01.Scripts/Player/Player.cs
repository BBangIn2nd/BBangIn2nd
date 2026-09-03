
namespace Key._01.Scripts.Player {
    public class Player : UnityEngine.MonoBehaviour {
        public PlayerInteract InteractCompo { get; private set; }

        private void Awake() {
            InteractCompo = GetComponent<PlayerInteract>();
        }
    }
}