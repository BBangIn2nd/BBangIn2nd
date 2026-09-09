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
        //private bool _isInteracting;
        
        private void Start()
        {
            _foodBoxes = GetComponentsInChildren<N_FoodBox>().ToList();
            
            _foodBoxes.ForEach(foodBox => foodBox.OnInteract += Interact);
            
            panel.gameObject.SetActive(false);
        }

        private void Interact(List<ItemSO> itemList)
        {
            //if (_isInteracting) return;
            
            //_isInteracting = true;
            panel.gameObject.SetActive(true);
            
            panel.GetData(itemList);
            panel.OwnerDoingStop();
        }
    }
}