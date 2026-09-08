using System;
using System.Collections;
using UnityEngine;

namespace Key._01.Scripts {
    public class Animal : MonoBehaviour {
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float moveDistance = 5f;
        
        private WaitForSeconds waitTime = new WaitForSeconds(1f);

        private void Start() {
           // StartCoroutine(MoveCoroutine());
        }

        //private IEnumerator MoveCoroutine()
        
    }
}