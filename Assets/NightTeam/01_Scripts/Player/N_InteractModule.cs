using System;
using NightTeam._01_Scripts.CoreLib;
using UnityEngine;

namespace NightTeam._01_Scripts.Player
{
    public class N_InteractModule : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Transform pointTrm;
        
        [Header("Settings")]
        [SerializeField] private Vector2 size;
        [SerializeField] private LayerMask whatIsObject;
        
        public void Interact()
        {
            Collider2D coll = Physics2D.OverlapBox(pointTrm.position, size, 0, whatIsObject);

            if (coll == null)
                return;
            
            if (coll.gameObject.TryGetComponent(out N_IInteractable interact))
                interact.Interact();
        }

        private void OnDrawGizmosSelected()
        {
            if (pointTrm == null) return;
            
            Gizmos.color = Color.red;
            
            Gizmos.DrawWireCube(pointTrm.position, size);
        }

       
    }
}