using System;
using Key._01.Scripts.Interface;
using Key._01.Scripts.Player;
using UnityEngine;

namespace Key._01.Scripts.MonsterTaxi {
    public class MonsterTaxi : MonoBehaviour, IInteractable {
        [SerializeField] private Transform targetPosition;
        [SerializeField] private MonsterTaxiData data;

        private Player.Player _player;

        private void OnTriggerEnter2D(Collider2D other) {
            _player = other.GetComponent<Player.Player>();
         }

        private void OnTriggerExit2D(Collider2D other) {
            
        }

        public void Interact(PlayerInventory inventory) {
            
        }
    }
  }