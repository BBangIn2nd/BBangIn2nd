using System.Collections.Generic;
using UnityEngine;

public enum Bgms 
{
    TITLE,
    MORNNING,
    NIGHT,
    GAMEOVER,
    GAMECELAR,
    MiniGame
} // 이거 이넘 순서대로 안넣으면 엉뚱한거 출력됨 막 게임오버 브금에 게임 클리어 브금 나옴
public enum SoundEffect 
{
    TryInteraction,
    InteractSucces,
    ClickButten,
    DeadEffcet,
    RideTexi,
    HitedEffect, // 공격 당함
    AttackEffect, //공격함
    CowSoundEff,
    PigSoundEff,
    GrassFoot,
    SandFoot
} 



public class InsikSoundManager : MonoBehaviour
{
    public static InsikSoundManager instance;
    
    [Header("Audio Clips")]
    [SerializeField] private AudioClip[] bgmClips;  // BGM 클립 배열
    [SerializeField] private AudioClip[] sfxClips; // SFX 클립 배열

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource; // BGM 재생 AudioSource
    [SerializeField] private AudioSource sfxSource; // SFX 재생 AudioSource

    private Dictionary<Bgms, AudioClip> bgmDict; // BGM Dictionary
    private Dictionary<SoundEffect, AudioClip> sfxDict; // SFX Dictionary


    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitDictionaries();
    }

    // Dictionary 초기화
    private void InitDictionaries()
    {
        bgmDict = new Dictionary<Bgms, AudioClip>();
        for (int i = 0; i < bgmClips.Length; i++)
        {
            bgmDict[(Bgms)i] = bgmClips[i];
        }

        sfxDict = new Dictionary<SoundEffect, AudioClip>();
        for (int i = 0; i < sfxClips.Length; i++)
        {
            sfxDict[(SoundEffect)i] = sfxClips[i];
        }
    }

    // BGM 재생
    public void PlayBGM(Bgms bgmType)
    {
        if (bgmDict.TryGetValue(bgmType, out var clip))
        {
            bgmSource.clip = clip;
            bgmSource.loop = true; // 배경음악은 기본적으로 반복 재생
            bgmSource.Play();
        }
        else
        {
            Debug.LogWarning("BGM not found in Dictionary!");
        }
    }

    // SFX 재생
    public void PlaySFX(SoundEffect sfxType)
    {
        if (sfxDict.TryGetValue(sfxType, out var clip))
        {
            sfxSource.PlayOneShot(clip);
        }
        else
        {   
            Debug.LogWarning("SFX not found in Dictionary!");
        }
    }

}
