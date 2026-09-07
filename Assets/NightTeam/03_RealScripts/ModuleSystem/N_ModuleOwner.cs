using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightTeam._03_RealScripts.ModuleSystem
{
    public class N_ModuleOwner : MonoBehaviour
    {
        protected Dictionary<Type, N_IModule> _moduleDict;

        protected virtual void Awake()
        {
            _moduleDict = GetComponentsInChildren<N_IModule>().ToDictionary(modules => modules.GetType());
            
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
            foreach (var modules in _moduleDict.Values.OfType<N_IAfterInitModule>())
            {
                modules.AfterInit();
            }
        }

        public T GetModule<T>()
        {
            if (_moduleDict.TryGetValue(typeof(T), out N_IModule module))
                return (T)module;

            N_IModule findModule = _moduleDict.Values.FirstOrDefault(m => m is T);
            
            if (findModule is T casted)
                return casted;
            
            return default;
        }
    }
}