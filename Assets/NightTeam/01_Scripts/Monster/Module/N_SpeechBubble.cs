using System;
using TMPro;
using UnityEngine;

namespace NightTeam._01_Scripts.Monster.Module
{
    public class N_SpeechBubble : MonoBehaviour
    {
        [SerializeField] private TextMeshPro text;

        private void OnEnable()
        {
            text.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            text.gameObject.SetActive(false);
        }

        public void SetText(string script)
        {
            text.text = script;
        }
        
    }
}