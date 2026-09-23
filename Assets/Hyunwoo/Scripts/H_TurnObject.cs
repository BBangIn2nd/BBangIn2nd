using System;
using Hyunwoo.Scripts.CoreLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hyunwoo.Scripts
{
    public class H_TurnObject : MonoMiniGameModule
    {
        private float _plusValue = 5f;
        private float _zRotate;
        
        public float PlusValue
        {
            get => _plusValue;
            set
            {
                _plusValue = Mathf.Clamp(value, 0, 1000000000);
            }
        }
        
        private void FixedUpdate()
        {
            _zRotate += _plusValue;
            
            transform.rotation = Quaternion.Euler(0f, 0f, _zRotate);

            if (_zRotate > 360f)
            {
                _zRotate = 0f;
                PlusValue += Random.Range(-1f, 1f);
            }
        }
    }
}
