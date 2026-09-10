using System;
using Hyunwoo.Scripts.CoreLib;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Hyunwoo.Scripts
{
    public class H_MiniGame : AbstractMiniGameOwner
    {
        private void Update()
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                PlayCheck();
        }
    }
}
