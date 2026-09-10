using System;
using System.Threading;
using TMPro;
using UnityEngine;

public class AboutTimeUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI Timetext;

    float minute = 0;
    int h = 8;
    float comparer;


    private void Update()
    {
        CountCurrentTime();
       
    }

    private void CountCurrentTime()
    {
         comparer += Time.deltaTime;
         minute += Time.deltaTime * 0.5f;
        if(minute >= 60) // <= 리얼타임 30초가 게임시간 15분 즉 현실 1초 == 게임시간 0.5분 
        {
            h += 1;
            minute = 0;
        }
        Timetext.SetText($"현재 시각 {h:D2}:{Math.Truncate(minute):00}");

    }
}
