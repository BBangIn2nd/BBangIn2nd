using Key._01.Scripts.Interface;
using NightTeam._03_RealScripts;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class N_InteractModule : MonoBehaviour, N_IModule
{
    [SerializeField] private float range = 5f;
    [SerializeField] private LayerMask interactLayer;
        
    private N_IInteractable _currentInteractable;
    private N_ModuleOwner _owner;
    
    private bool _isStop;
        
    public void Initialize(N_ModuleOwner owner)
    {
        _owner = owner;
    }

    public void StartInteraction()
    {
        if (_isStop) return;
        
        _currentInteractable = FindTarget();
        if (_currentInteractable != null && _currentInteractable.CanInteract)
        {
            _currentInteractable.Interact(_owner);
        }
    }

    public void StopInteract(bool isStop)
    {
        _isStop = isStop;
    }

    private N_IInteractable FindTarget()
    {
        Ray ray = new Ray(transform.position, transform.forward);

        Debug.DrawRay(ray.origin, ray.direction * range, Color.cyan, 0.5f);
        if (Physics.Raycast(ray, out RaycastHit hit, range, interactLayer))
        {
            N_IInteractable target = hit.collider.GetComponentInParent<N_IInteractable>();

            if (target != null)
                return target;
        }
        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
