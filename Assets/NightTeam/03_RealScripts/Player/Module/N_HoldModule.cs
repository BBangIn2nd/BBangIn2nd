using System.Collections;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

public class N_HoldModule : MonoBehaviour, N_IModule
{
    [SerializeField] private GameObject testObject;
    
    public bool IsHolding { get; private set; }
    
    public GameObject CurrentHoldingObject { get; private set; }
    
    public void Initialize(N_ModuleOwner owner)
    {
        
    }

    public void HoldItem(GameObject item)
    {
        if (CurrentHoldingObject != null) return;
        
        IsHolding = true;
        CurrentHoldingObject = Instantiate(item, transform);
        //CurrentHoldingObject.transform.localScale = Vector3.one;
        //StartCoroutine(HoldItemCoroutine());
    }

    private IEnumerator HoldItemCoroutine()
    {
        yield return new WaitForSeconds(2f);
        DropItem();
    }
    
    public void DropItem()
    {
        if (CurrentHoldingObject == null) return;
            
        IsHolding = false;
        Destroy(CurrentHoldingObject);
        CurrentHoldingObject = null;
    }
}
