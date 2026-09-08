using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.InteractObject
{
    public class N_FoodBox : MonoBehaviour, N_IInteractable
    {
        public bool CanInteract { get; private set; } = true;
        public void Interact(N_ModuleOwner owner)
        {
            owner.GetModule<N_HoldModule>().HoldItem();
            CanInteract = false;
        }
    }
}
