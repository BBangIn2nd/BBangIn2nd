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
        [SerializeField] private N_CookBox cookBox;
        
        private List<N_FoodBox> _foodBoxes;
        public bool IsInteracting { get; set; }
        
        private void Start()
        {
            _foodBoxes = GetComponentsInChildren<N_FoodBox>().ToList();
            _foodBoxes.ForEach(foodBox => foodBox.OnInteract += Interact);
            
            panel.gameObject.SetActive(false);
            
            cookBox.OnDropItem += DropItem; 
        }

        private void Interact(List<ItemSO> itemList)
        {
            if (IsInteracting) return;
            
            IsInteracting = true;
            panel.gameObject.SetActive(true);
            
            panel.GetData(itemList);
            panel.OwnerDoingStop(); 
        }
        
        private void DropItem() => IsInteracting = false;
    }
}