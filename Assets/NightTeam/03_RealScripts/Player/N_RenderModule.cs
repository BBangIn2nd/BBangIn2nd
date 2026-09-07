using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player
{
    public class N_RenderModule : MonoBehaviour, N_IModule
    {
        private Transform _playerTrm;
        private SpriteRenderer _sr;
        
        public void Initialize(N_ModuleOwner owner)
        {
            _playerTrm = owner.transform;
            _sr = GetComponent<SpriteRenderer>();
        }

        public void ChangeForward(bool isForward)
        {
            _playerTrm.rotation = Quaternion.Euler(0f, isForward ? -45f : 135f, 0f);
        }
    }
}
