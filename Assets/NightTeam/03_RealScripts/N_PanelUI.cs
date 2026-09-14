using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class N_PanelUI : MonoBehaviour
{
    private Sequence _seq;
    
    private void Update()
    {
        if (Keyboard.current.pKey.wasPressedThisFrame)
            DoPanel();
        
        if (Keyboard.current.oKey.wasPressedThisFrame)
            DoNotPanel();
    }

    private void DoPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(transform.DOMoveX(0, 1.5f).SetEase(Ease.OutCubic));
    }

    private void DoNotPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(transform.DOMoveX(-500, 1.5f).SetEase(Ease.OutCubic));
    }
}
