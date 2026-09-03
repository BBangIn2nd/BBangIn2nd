using UnityEngine;

namespace NightTeam._01_Scripts.Object
{
    public class N_TestInteractObject : N_AbstractInteractObject
    {
        protected override void Interacting()
        {
            Debug.Log("인터렉트 중입니다...");
        }
    }
}