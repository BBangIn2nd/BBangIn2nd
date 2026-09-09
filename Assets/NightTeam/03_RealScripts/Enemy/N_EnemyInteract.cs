using System.Collections;
using DG.Tweening;
using NightTeam._03_RealScripts.ModuleSystem;
using TMPro;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_EnemyInteract : MonoBehaviour, N_IInteractable
    {

        public bool CanInteract { get; private set; } = true; 

        private string[] testText = {"저는 빵인입니다.", "저는 임태헌입니다.", "저는 류한담입니다.", "저는 조원영입니다."};

        [SerializeField] private GameObject bubbleChat;
        [SerializeField] private float duration;
        
        
        public void Interact(N_ModuleOwner owner)
        {
            StartCoroutine(Test(testText[Random.Range(0, testText.Length)], duration));
        }

        private IEnumerator Test(string s, float duration)
        {
            GameObject go = Instantiate(bubbleChat, transform.position + new Vector3(0f, 5f, 0f), Quaternion.identity);
            
            CanInteract = false;
            
            yield return new WaitForSeconds(duration);
            
            // Destroy(go);
            // CanInteract = true;
        }
    }
}
