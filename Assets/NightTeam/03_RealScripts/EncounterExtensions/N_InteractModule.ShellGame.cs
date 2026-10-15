using NightTeam._03_RealScripts.Enemy;

namespace NightTeam._03_RealScripts.Player.Module
{
    public partial class N_InteractModule
    {
        private N_ShellGameTroublemaker _shellGame;
        public bool HasShellGame => _shellGame != null && _shellGame.IsEncounterActive;

        public void SetShellGame(N_ShellGameTroublemaker game) => _shellGame = game;

        public void ClearShellGame(N_ShellGameTroublemaker game)
        {
            if (_shellGame == game) _shellGame = null;
        }

        private bool TryShellGameInteraction()
        {
            if (!HasShellGame) return false;
            _shellGame.TryInteract(_owner);
            // 섞는 중의 E 입력도 조리대나 다른 손님에게 전달하지 않습니다.
            return true;
        }
    }
}
