using NightTeam._03_RealScripts;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class TestInteractable : MonoBehaviour, N_IInteractable
{
    public bool CanInteract { get; } = true;
    public void Interact(N_ModuleOwner owner)
    {
        Debug.Log(name);
    }
}
