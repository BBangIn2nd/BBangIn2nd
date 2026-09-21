using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class N_PanelUI : MonoBehaviour
{
    private RectTransform _rectTransform;
    private Sequence _seq;

    private bool _isDo = false;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    public void OnButtonClick()
    {
        if (_isDo)
            DoNotPanel();
        else
            DoPanel();
    }
    
    private void DoPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(_rectTransform.DOMoveX(1460, 1.5f).SetEase(Ease.OutCubic));
        _isDo = true;
        Debug.Log(1);
    }

    private void DoNotPanel()
    {
        _seq = DOTween.Sequence();
        
        _seq.Append(_rectTransform.DOMoveX(900, 1.5f).SetEase(Ease.OutCubic));
        _isDo = false;
        Debug.Log(2);
        
    }
}
