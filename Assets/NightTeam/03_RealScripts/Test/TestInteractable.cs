using NightTeam._03_RealScripts;
using UnityEngine;

public class TestInteractable : MonoBehaviour, N_IInteractable
{
    public bool CanInteract { get; } = true;
    public void Interact(GameObject interactor)
    {
        Debug.Log(name);
    }
}
