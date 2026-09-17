using Key._01.Scripts.Item;
using Key._01.Scripts.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Key._01.Scripts {
    public class House : MonoBehaviour, IInteractable { 
        //임시로 일단 대충 만들어만 둘게여 
        [SerializeField]private Transform spawnPoint;
        [SerializeField] private GameObject questionUI;

        private TextMeshProUGUI _txt;

        private void Awake() {
            _txt = questionUI.GetComponentInChildren<TextMeshProUGUI>();
        }

        public void Interact(PlayerInventory inventory) {
            _txt.text = "채집을 그만하시겠습니까? 밤이 됩니다.";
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