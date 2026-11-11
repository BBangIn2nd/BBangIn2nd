using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public partial class N_CustomerInteract
    {
        private N_ShellGameTroublemaker _shellGame;
        private bool _combatDialogueDismissed;

        private string EncounterInstruction => Kind switch
        {
            TroublemakerKind.Hammer => "망치로 좌클릭해서 때려요.",
            TroublemakerKind.Bat => "배트로 좌클릭해서 날려요.",
            _ => string.Empty
        };

        private void ShowEncounterLine(string message)
        {
            if (!_combatDialogueDismissed) ShowBubbleChat(message);
        }

        public void DismissCombatDialogue()
        {
            _combatDialogueDismissed = true;
            BubbleChatDestroy();
        }

        public void ConfigureShellGame(N_ModuleOwner player, BoxCollider table, N_ShellGameTroublemaker.Settings settings)
        {
            if (!IsTroublemaker) return;
            Kind = TroublemakerKind.ShellGame;
            _shellGame = GetComponent<N_ShellGameTroublemaker>();
            if (_shellGame == null) _shellGame = gameObject.AddComponent<N_ShellGameTroublemaker>();
            _shellGame.Configure(this, player, table, settings);
        }

        // 올바른 음식을 받은 순간에만 공개됩니다. 주문 중에는 종류를 드러내지 않습니다.
        private void RevealTroublemaker()
        {
            if (HasRevealed) return;
            HasRevealed = true;
            CanInteract = false;
            Complaint = GetComplaintLine();
            _customerState = Kind == TroublemakerKind.Refund ? CustomerState.RefundDuel :
                Kind == TroublemakerKind.ShellGame ? CustomerState.ShellGame : CustomerState.Chase;
            string line = Complaint + "\n" + TypeTaunt;
            if (!string.IsNullOrEmpty(EncounterInstruction)) line += "\n" + EncounterInstruction;
            ShowBubbleChat(line);
            OnTroublemakerImpact?.Invoke();
            if (Kind == TroublemakerKind.Refund) _refundDuel?.BeginEncounter();
            else if (Kind == TroublemakerKind.ShellGame) _shellGame?.BeginEncounter();
            else _combat?.BeginChase();
        }

        public void FinishShellEncounter(bool won)
        {
            if (_customerState != CustomerState.ShellGame) return;
            _customerState = won ? CustomerState.Dead : CustomerState.Exit;
            _defeatCompleted = won;
            if (won) CompleteServicePayment();
            CanInteract = false;
            BubbleChatDestroy();
            OnChecked?.Invoke(this);
        }
    }
}
