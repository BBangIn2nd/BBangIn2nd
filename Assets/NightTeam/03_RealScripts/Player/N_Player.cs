using NightTeam._03_RealScripts.ModuleSystem;
using NightTeam._03_RealScripts.Player.Module;

namespace NightTeam._03_RealScripts.Player
{
    public class N_Player : N_ModuleOwner
    {
        public N_MovementModule Movement { get; private set; }
        public N_PlayerCombat Combat { get; private set; }

        private void Start()
        {
            //Cursor.visible = false;
            // Cursor.lockState = CursorLockMode.Locked;
        }

        protected override void InitializeModules()
        {
            base.InitializeModules();
            
            Movement = GetModule<N_MovementModule>();
            Combat = GetComponent<N_PlayerCombat>();
            if (Combat == null) Combat = gameObject.AddComponent<N_PlayerCombat>();
        }

        private void Update()
        {
            Movement.MoveUpdate();
        }
    }
}
