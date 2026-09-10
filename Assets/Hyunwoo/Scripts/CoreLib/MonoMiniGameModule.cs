using UnityEngine;

namespace Hyunwoo.Scripts.CoreLib
{
    public abstract class MonoMiniGameModule : MonoBehaviour, IMiniGameModule
    {
        public AbstractMiniGameOwner Owner { get; private set; }
        public virtual void Initialize(AbstractMiniGameOwner owner)
        {
            Owner = owner;
        }
    }
}