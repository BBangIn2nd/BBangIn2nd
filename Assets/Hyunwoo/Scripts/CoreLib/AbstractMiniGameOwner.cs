using System;
using System.Collections.Generic;
using System.Linq;
using NightTeam._03_RealScripts.ModuleSystem;
using UnityEngine;

namespace Hyunwoo.Scripts.CoreLib
{
    public abstract class AbstractMiniGameOwner : MonoBehaviour
    {
        public event Action OnPlaySuccess;
        public event Action OnPlayFail;
        
        public bool IsPlay { get; set; }
        public bool IsDoing { get; set; }

        private Dictionary<Type, IMiniGameModule> _moduleDict;
        
        protected virtual void Awake()
        {
            _moduleDict = GetComponentsInChildren<IMiniGameModule>().ToDictionary(module => module.GetType());

            InitializeModules();
            AfterInitModules();
        }

        protected virtual void InitializeModules()
        {
            foreach (var module in _moduleDict.Values)
            {
                module.Initialize(this);
            }
        }
        
        protected virtual void AfterInitModules()
        {
            foreach (var module in _moduleDict.Values.OfType<N_IAfterInitModule>())
            {
                module.AfterInit();
            }
        }

        protected void PlayCheck()
        {
            if (IsPlay) 
            {
                if (IsDoing) return;
                    
                OnPlaySuccess?.Invoke();
            } 
            else
            {
                OnPlayFail?.Invoke();
            }
        }

        public T GetModule<T>()
        {
            if (_moduleDict.TryGetValue(typeof(T), out IMiniGameModule module))
                return (T)module;

            IMiniGameModule findModule = _moduleDict.Values.FirstOrDefault(m => m is T);
            
            if (findModule is T casted)
                return casted;
            
            return default;
        }
    }
}