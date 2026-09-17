using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace NightTeam._03_RealScripts.Player.Module
{
    public class N_RenderModule : MonoBehaviour, N_IModule
    {
        private Transform _playerTrm;
        
        public void Initialize(N_ModuleOwner owner)
        {
            _playerTrm = owner.transform;
        }

        public void ChangeForward(bool isForward)
        {
            _playerTrm.rotation = Quaternion.Euler(0f, isForward ? -45f : 135f, 0f);
        }

        public void Flip(bool isFlip)
        {
            _playerTrm.rotation = Quaternion.Euler(0f, isFlip ? -45f : 135f, 0f);
        }
    }
}
