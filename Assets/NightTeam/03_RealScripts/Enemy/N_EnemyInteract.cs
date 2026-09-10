using System;
using System.Collections;
using DG.Tweening;
using NightTeam._03_RealScripts.Enemy.BubbleChat;
using NightTeam._03_RealScripts.ModuleSystem;
using TMPro;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_EnemyInteract : MonoBehaviour, N_IInteractable
    {

        public bool CanInteract { get; private set; } = true; 


        [SerializeField] private GameObject bubbleChatPrefab;

        private GameObject _bubbleChatObj;
        
        
        public void Interact(N_ModuleOwner owner)
        {
            Test();
        }

        private void Test()
        {
            CanInteract = false;
            
            _bubbleChatObj = Instantiate(bubbleChatPrefab, transform.position + new Vector3(0f, 5f, 0f), Quaternion.identity);
            
            _bubbleChatObj.GetComponent<N_BubbleChat>().ShowBubbleChat();
        }

        public void BubbleChatDestroy()
        {
            Destroy(_bubbleChatObj);
            
            Destroy(gameObject, 2.5f);
        }
    }
}
