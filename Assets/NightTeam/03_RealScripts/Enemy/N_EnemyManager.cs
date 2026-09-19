using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public class N_EnemyManager : MonoBehaviour
    {
        [SerializeField] private List<MenuSO> menuList;

        private List<N_EnemyInteract> _enemyList;

        private void Awake()
        {
            _enemyList = GetComponentsInChildren<N_EnemyInteract>().ToList();
            
            _enemyList.ForEach(e => e.SetMenu(GetMenu()));
        }

        public MenuSO GetMenu() => menuList[Random.Range(0, menuList.Count)];
    }
}