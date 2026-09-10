using NightTeam._03_RealScripts.ModuleSystem;

namespace NightTeam._03_RealScripts
{
    public interface N_IInteractable
    {
        bool CanInteract { get; }
        
        void Interact(N_ModuleOwner owner);
    }
}