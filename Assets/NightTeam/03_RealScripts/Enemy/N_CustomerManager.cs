using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_CustomerManager : MonoBehaviour
    {
        [SerializeField] private InsikEnemyManagement enemyManagement;
        [SerializeField] private List<MenuSO> menuList;

        private List<N_CustomerInteract> _customerInteractList;

        private void Awake()
        {
            _customerInteractList = GetComponentsInChildren<N_CustomerInteract>().ToList();
            
            _customerInteractList.ForEach(e => e.SetMenu(GetMenu()));
            _customerInteractList.ForEach(e => e.OnChecked += OnHandleCheck);
        }

        private void OnHandleCheck()
        {
            enemyManagement.SetEnemy();
        }

        public MenuSO GetMenu() => menuList[Random.Range(0, menuList.Count)];
    }
}