using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Key._01.Scripts {
    public class House : MonoBehaviour, IInteractable {
        [SerializeField]private Transform spawnPoint;
        [SerializeField] private GameObject questionUI;
        
        public void Interact(PlayerInventory inventory) {
            questionUI.SetActive(true);
            Debug.Log("Interact");
        }

        public void SetBool(bool value) {
            questionUI.SetActive(false);
            
            if(value) GoNight();
        }
        
        private void GoNight() {
            SceneManager.LoadScene(1);
        }
    }
}