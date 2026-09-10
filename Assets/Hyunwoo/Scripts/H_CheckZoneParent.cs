using Hyunwoo.Scripts.CoreLib;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace Hyunwoo.Scripts
{
    public class H_CheckZoneParent : MonoMiniGameModule, N_IAfterInitModule
    {
        private H_CheckZone _checkZone;
        private float _randomValue;

        public void AfterInit()
        {
            _checkZone = Owner.GetModule<H_CheckZone>();
            _checkZone.OnPlaySuccess += CheckZoneSystem;
        }

        private void CheckZoneSystem()
        {
            _randomValue = GetRandomValue();
            
            transform.rotation = Quaternion.Euler(0f, 0f, _randomValue);       
        }

        private float GetRandomValue()
        {
            float newRandomValue = Random.Range(0f, 360f);

            if (Mathf.Abs(newRandomValue - _randomValue) < 60f)
                newRandomValue = GetRandomValue();
            
            return newRandomValue;
        }

    }
}
