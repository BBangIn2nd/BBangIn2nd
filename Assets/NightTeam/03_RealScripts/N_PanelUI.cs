using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class N_PanelUI : MonoBehaviour
{
    private Sequence _seq;

    public void DoPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(transform.DOMoveX(0, 1.5f).SetEase(Ease.OutCubic));
    }

    public void DoNotPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(transform.DOMoveX(-500, 1.5f).SetEase(Ease.OutCubic));
    }
}
