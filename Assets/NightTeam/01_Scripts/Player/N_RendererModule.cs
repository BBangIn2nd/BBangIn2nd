using System;
using NightTeam._01_Scripts.CoreLib;
using NightTeam._01_Scripts.System;
using UnityEngine;

namespace NightTeam._01_Scripts.Player
{
    public class N_RendererModule : MonoBehaviour, N_INeedOwnerTransform
    {
        private Transform _playerTrm;
        private N_NotifyValue<float> _moveX = new();

        public void GetOwnerTransform(Transform ownerTrm)
        {
            _playerTrm = ownerTrm;
        }
        
        public void ChangeMoveX(float moveX)
        {
            _moveX.Value = moveX;
        }

        private void OnEnable()
        {
            _moveX.OnValueChanged += RotateMoveX;
        }

        private void OnDisable()
        {
            _moveX.OnValueChanged -= RotateMoveX;
        }
        
        private void RotateMoveX(float prev, float now)
        {
            if (_moveX.Value == 0) return;
            
            _playerTrm.rotation = Quaternion.Euler(0f, _moveX.Value > 0.1f ? 0f : 180f, 0f);
        }
    }
}
