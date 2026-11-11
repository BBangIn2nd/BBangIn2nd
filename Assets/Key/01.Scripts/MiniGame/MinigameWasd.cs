using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Key._01.Scripts.MiniGame {
    public class MinigameWasd : AbstractMinigame {
        [SerializeField, Min(1)] private int requiredSuccessCount = 5;
        [SerializeField] private TMP_Text promptText;
        private static readonly string[] KeyNames = { "W", "A", "S", "D" };
        private int _target;
        private int _successCount;
        private int _requiredCount;

        protected override void OnEnable() {
            base.OnEnable();
            _successCount = 0;
            _requiredCount = player.SkillLevelCompo.IsMastered(_interactable.ItemData)
                ? 1 : Mathf.Max(1, requiredSuccessCount);
            NextPrompt();
        }

        protected override void Update() {
            base.Update();
            if (!isPlaying || Keyboard.current == null || Time.timeScale == 0f) return;
            Keyboard keyboard = Keyboard.current;
            int pressed = keyboard.wKey.wasPressedThisFrame ? 0
                : keyboard.aKey.wasPressedThisFrame ? 1
                : keyboard.sKey.wasPressedThisFrame ? 2
                : keyboard.dKey.wasPressedThisFrame ? 3 : -1;
            if (pressed != _target) return;
            _successCount++;
            if (_successCount >= _requiredCount) {
                CompleteGame();
                StopGame();
            }
            else NextPrompt();
        }

        private void NextPrompt() {
            _target = Random.Range(0, KeyNames.Length);
            if (promptText != null) promptText.text = Prompt;
        }

        private string Prompt => $"{KeyNames[_target]}\n{_successCount} / {_requiredCount}";

        private void OnGUI() {
            if (!isPlaying || promptText != null || player == null || Camera.main == null) return;
            Vector3 position = Camera.main.WorldToScreenPoint(player.transform.position);
            GUIStyle style = new GUIStyle(GUI.skin.box) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
            GUI.Box(new Rect(Mathf.Clamp(position.x + 60f, 0f, Screen.width - 150f),
                Mathf.Clamp(Screen.height - position.y - 70f, 0f, Screen.height - 130f), 150f, 130f), Prompt, style);
        }
    }
}
