using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy.BubbleChat
{
    public class N_BubbleChat : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private TextMeshPro _text;

        private Sequence _seq;
        
        private void OnEnable()
        {
            _sr = GetComponentInChildren<SpriteRenderer>();
            _text = GetComponentInChildren<TextMeshPro>();
        }

        public void ShowBubbleChat(string enemyChat)
        {
            _seq = DOTween.Sequence();
            
            _seq.Append(_sr.DOFade(1f, 0.3f));
            _seq.AppendInterval(0.3f);
            _seq.Append(_text.DOText(enemyChat, 1.5f));
        }

        private void OnDestroy()
        {
            DOTween.Kill(_seq);
        }
    }
}
