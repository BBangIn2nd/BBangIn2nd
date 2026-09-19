using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WASDMinigameUI : MonoBehaviour
{
    [SerializeField] private WASDMinigame minigame;

    [Header("Direction Icons (W, A, S, D 순서대로 연결)")]
    [SerializeField] private Image iconW;
    [SerializeField] private Image iconA;
    [SerializeField] private Image iconS;
    [SerializeField] private Image iconD;

    [Header("Progress Text (TMP)")]
    [SerializeField] private TextMeshProUGUI progressText;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color activeColor = Color.yellow;
    [SerializeField] private Color wrongColor = Color.red;

    private void OnEnable()
    {
        minigame.OnDirectionChanged += HandleDirectionChanged;
        minigame.OnHitSucceeded += HandleHitSucceeded;
        minigame.OnHitFailed += HandleHitFailed;

        HandleDirectionChanged(minigame.CurrentDirection);
        HandleHitSucceeded(minigame.CurrentHitCount, minigame.RequiredHitCount);
    }

    private void OnDisable()
    {
        minigame.OnDirectionChanged -= HandleDirectionChanged;
        minigame.OnHitSucceeded -= HandleHitSucceeded;
        minigame.OnHitFailed -= HandleHitFailed;
    }

    private Image GetIcon(KeyCode key) => key switch
    {
        KeyCode.W => iconW,
        KeyCode.A => iconA,
        KeyCode.S => iconS,
        KeyCode.D => iconD,
        _ => null
    };

    private void HandleDirectionChanged(KeyCode key)
    {
        iconW.color = normalColor;
        iconA.color = normalColor;
        iconS.color = normalColor;
        iconD.color = normalColor;

        var current = GetIcon(key);
        if (current != null) current.color = activeColor;
    }

    private void HandleHitSucceeded(int current, int target)
    {
        progressText.text = $"{current} / {target}";
    }

    private void HandleHitFailed()
    {
        StopAllCoroutines();
        StartCoroutine(FlashWrong());
    }

    private IEnumerator FlashWrong()
    {
        var current = GetIcon(minigame.CurrentDirection);
        if (current == null) yield break;

        current.color = wrongColor;
        yield return new WaitForSeconds(0.15f);
        current.color = activeColor;
    }
}