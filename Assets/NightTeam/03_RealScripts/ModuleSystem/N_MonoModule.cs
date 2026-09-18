using UnityEngine;

namespace NightTeam._03_RealScripts.ModuleSystem
{
    public class N_MonoModule : MonoBehaviour, N_IModule
    {
        protected N_ModuleOwner Owner { get; private set; }
        
        public virtual void Initialize(N_ModuleOwner owner)
        {
            Owner = owner;
        }
    }
}