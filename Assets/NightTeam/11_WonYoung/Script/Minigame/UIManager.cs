using System;
using System.Net.Mime;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class UIManager : MonoBehaviour
{
    [SerializeField] private GameObject shopUI;
    [SerializeField] private GameObject morningUI;
    [SerializeField] private GameObject nightUI;

    [SerializeField] private TextMeshProUGUI OwnerTalkText;

    [SerializeField] private string[] OwnTalk;
    [SerializeField] private string[] OwnNoMoneyTalk;

    private Sequence seq;

    public static UIManager instance;
    
    private void Update()
    {
        if (shopUI.activeSelf == true)
        {
            return;
        }

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            OnShop();
        }
    }

    private void Awake()
    {
        shopUI.SetActive(false);
        morningUI.SetActive(false);
        nightUI.SetActive(false);

        OwnerTalkText.text = "";

        instance = this;
    }

    public void OnShop()
    {
        if (shopUI.activeSelf == true)
        {
            Debug.Log("이미 켜짐");
            return;
        }
        shopUI.SetActive(true);
        WhatOwnTalk();
    }
    
    public void OnMorning()
    {
        if (morningUI.activeSelf == true) return;
        morningUI.SetActive(true);
    }

    public void OnNight()
    {
        if(nightUI.activeSelf == true) return;
        nightUI.SetActive(true);
    }

    public void UIOff(GameObject targetUI)
    {
        if (targetUI != null)
        {
            
            targetUI.SetActive(false);
        }
    }

    public void ShopOff()
    {
        seq.Kill();
        OwnerTalkText.text = "";
        shopUI.SetActive(false);
    }
    
    private void WhatOwnTalk()
    {
        int randomIndex =  Random.Range(0, OwnTalk.Length);
        OwnPrint(OwnTalk[randomIndex]);
    }

    private void PlayerNoMoney()
    {
        int randomIndex =  Random.Range(0, OwnTalk.Length);
        OwnPrint(OwnNoMoneyTalk[randomIndex]);
    }
    
    
    
    private void OwnPrint(string OwnText)
    {
        seq = DOTween.Sequence();
        seq.Append(OwnerTalkText.DOText(OwnText, 1.5f));
    }
}