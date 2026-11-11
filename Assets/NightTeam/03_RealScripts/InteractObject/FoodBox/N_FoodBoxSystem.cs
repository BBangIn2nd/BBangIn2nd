using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Key._01.Scripts.Item;
using NightTeam._03_RealScripts.UI;
using UnityEngine;

namespace NightTeam._03_RealScripts.InteractObject.FoodBox
{
    public class N_FoodBoxSystem : MonoBehaviour
    {
        [SerializeField] private N_SelectFoodPanel panel;
        
        private List<N_FoodBox> _foodBoxes;
        
        private void Start()
        {
            _foodBoxes = GetComponentsInChildren<N_FoodBox>().ToList();
            _foodBoxes.ForEach(foodBox => foodBox.OnInteract += Interact);
            
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void Interact(List<ItemSO> itemList)
        {
            if (panel == null) return;
            panel.gameObject.SetActive(true);
            
            panel.GetData(itemList);
            panel.OwnerDoingStop(); 
        }

        private void OnDestroy()
        {
            if (_foodBoxes == null) return;
            foreach (N_FoodBox foodBox in _foodBoxes)
                if (foodBox != null) foodBox.OnInteract -= Interact;
        }
    }
}
