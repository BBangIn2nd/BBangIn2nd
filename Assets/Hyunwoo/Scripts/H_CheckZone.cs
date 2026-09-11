using System;
using System.Collections;
using Hyunwoo.Scripts.CoreLib;
using NightTeam._03_RealScripts.ModuleSystem;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hyunwoo.Scripts
{
    public class H_CheckZone : MonoMiniGameModule, N_IAfterInitModule
    {
        // 테스트용 임시 변수
        [SerializeField] private TextMeshPro text;
        [SerializeField] private ParticleSystem ps;
        private int s;
        private int f;




        public event Action OnPlaySuccess;
        
        private H_TurnObject _turnObject;
        
        public override void Initialize(AbstractMiniGameOwner owner)
        {
            base.Initialize(owner);
            
            Owner.OnPlaySuccess += Play;
            Owner.OnPlayFail += Fail;
        }

        public void AfterInit()
        {
            _turnObject = Owner.GetModule<H_TurnObject>();
        }

        private void OnDisable()
        {
            Owner.OnPlaySuccess -= Play;
            Owner.OnPlayFail -= Fail;
        }

        private void Play()
        {
            ps.Play();
            text.text = $"성공 : {++s}";
            _turnObject.PlusValue += Random.Range(-1f, 3f);
            OnPlaySuccess?.Invoke();
            
            StartCoroutine(IsDoingCoroutine());
        }

        private void Fail()
        {
            Debug.Log("실패 : " + ++f);
        }

        private IEnumerator IsDoingCoroutine()
        {
            Owner.IsDoing = true;
            yield return new WaitForSeconds(0.1f);
            Owner.IsDoing = false;
        }
        
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;
            
            Owner.IsPlay = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            
            if (!other.CompareTag("Player"))
                return;
            
            Owner.IsPlay = false;
        }
    }
}
