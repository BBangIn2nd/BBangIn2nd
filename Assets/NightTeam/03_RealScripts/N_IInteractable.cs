using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts
{
    public interface N_IInteractable
    {
        bool CanInteract { get; }
        
        void Interact(GameObject interactor);
    }
}