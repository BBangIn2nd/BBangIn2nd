using GameContent.Customers;
using UnityEngine;

namespace NightTeam._03_RealScripts.Enemy
{
    public partial class N_CustomerInteract
    {
        [Header("손님 데이터 — 비우면 관리자의 출현 목록에서 선택")]
        [SerializeField] private CustomerDefinitionSO definition;
        [SerializeField] private SpriteRenderer customerSprite;
        private CustomerOrder _orderDefinition;
        private float _waitingSeconds;
        private float _nextMoodCheck;
        private Camera _spriteCamera;
        private Transform _billboard;

        public CustomerDefinitionSO Definition => definition;
        public MenuSO RequestedMenu => _menu;
        public CustomerSpecies Species => definition != null ? definition.species : CustomerSpecies.Pixel;
        public string DisplayName => definition != null && !string.IsNullOrWhiteSpace(definition.displayName)
            ? definition.displayName : "손님";
        public bool WasServed { get; private set; }
        public int PaymentEarned { get; private set; }
        public float PatienceRemaining => definition != null && definition.patienceSeconds > 0f
            ? Mathf.Max(0f, definition.patienceSeconds - _waitingSeconds) : -1f;

        public void ConfigureDefinition(CustomerDefinitionSO data, MenuSO fallbackMenu)
        {
            if (data != null) definition = data;
            _orderDefinition = definition != null ? definition.PickOrder() : null;
            SetMenu(_orderDefinition != null ? _orderDefinition.menu : fallbackMenu);
            _waitingSeconds = 0f;
            _nextMoodCheck = definition != null ? Mathf.Max(1f, definition.moodCheckInterval) : float.PositiveInfinity;
            ApplyCustomerSprite();
        }

        private string GetOrderLine()
        {
            string fallback = CustomerDefinitionSO.PickLine(_menu != null ? _menu.enemyChat : null, "{menu} 주세요.", _menu);
            if (definition != null) fallback = CustomerDefinitionSO.PickLine(definition.orderDialogue, fallback, _menu);
            return CustomerDefinitionSO.PickLine(_orderDefinition?.dialogue, fallback, _menu);
        }

        private string GetWrongOrderLine() => CustomerDefinitionSO.PickLine(
            definition != null ? definition.wrongOrderDialogue : null, "다시 만들어 와요!\n" + GetOrderLine(), _menu);

        private string GetSatisfiedLine() => CustomerDefinitionSO.PickLine(
            definition != null ? definition.satisfiedDialogue : null, "잘 먹었습니다!", _menu);

        private string GetComplaintLine() => CustomerDefinitionSO.PickLine(
            definition != null ? definition.complaints : null, "음식이 너무 짜요", _menu);

        private void CompleteServicePayment()
        {
            if (WasServed) return;
            WasServed = true;
            PaymentEarned = definition != null ? definition.GetPayment(_orderDefinition, _menu) :
                _menu != null ? Mathf.Max(0, _menu.price) : 0;
            if (definition != null && Species == CustomerSpecies.Immuno && definition.enableMoodChanges &&
                Random.value < Mathf.Clamp01(definition.bonusTipChance))
                PaymentEarned += Mathf.Max(0, definition.bonusTip);
        }

        private void UpdateCustomerBehavior()
        {
            if (definition == null || !_hasReachedCounter || !CanInteract || IsSpeaking ||
                _customerState != CustomerState.Check) return;
            _waitingSeconds += Time.deltaTime;
            if (definition.patienceSeconds > 0f && _waitingSeconds >= definition.patienceSeconds)
            {
                LeaveWithoutService();
                return;
            }
            if (Species != CustomerSpecies.Immuno || !definition.enableMoodChanges || _waitingSeconds < _nextMoodCheck) return;
            _nextMoodCheck += Mathf.Max(1f, definition.moodCheckInterval);
            if (Random.value < Mathf.Clamp01(definition.cancellationChance)) LeaveWithoutService();
        }

        public void LeaveWithoutService()
        {
            if (IsHostile || IsDead || _customerState == CustomerState.Exit) return;
            _customerState = CustomerState.Exit;
            CanInteract = false;
            ShowBubbleChat(CustomerDefinitionSO.PickLine(definition != null ? definition.leavingDialogue : null,
                "다음에 다시 올게요.", _menu));
            OnChecked?.Invoke(this);
        }

        private void ApplyCustomerSprite()
        {
            if (definition == null || definition.sprite == null) return;
            if (customerSprite == null) customerSprite = GetComponentInChildren<SpriteRenderer>();
            // Some original scene customers carry their renderer on a scaled physics root.
            // Render on a separate child so both queued and newly spawned customers can be sized safely.
            if (customerSprite != null && customerSprite.transform == transform)
            {
                customerSprite.enabled = false;
                customerSprite = null;
            }
            if (customerSprite == null)
            {
                var visual = new GameObject("Customer Sprite");
                visual.transform.SetParent(transform, false);
                customerSprite = visual.AddComponent<SpriteRenderer>();
            }
            customerSprite.sprite = definition.sprite;
            customerSprite.color = Color.white;
            customerSprite.enabled = true;
            foreach (var mesh in GetComponentsInChildren<MeshRenderer>()) mesh.enabled = false;
            _billboard = customerSprite.transform;
            if (_billboard != transform)
            {
                _billboard.localPosition = definition.spriteOffset;
                _spriteCamera = Camera.main;
                if (_spriteCamera != null) _billboard.rotation = _spriteCamera.transform.rotation;
                _billboard.localScale = Vector3.one;
                float size = Mathf.Max(0.1f, definition.spriteHeight) / Mathf.Max(0.001f, definition.sprite.bounds.size.y);
                Vector3 inheritedScale = _billboard.lossyScale;
                _billboard.localScale = new Vector3(size / Mathf.Max(0.001f, Mathf.Abs(inheritedScale.x)),
                    size / Mathf.Max(0.001f, Mathf.Abs(inheritedScale.y)), size / Mathf.Max(0.001f, Mathf.Abs(inheritedScale.z)));
            }
            _spriteCamera = Camera.main;
        }

        private void UpdateCustomerSprite()
        {
            if (_billboard == null || _billboard == transform) return;
            if (_spriteCamera == null) _spriteCamera = Camera.main;
            if (_spriteCamera != null) _billboard.rotation = _spriteCamera.transform.rotation;
        }
    }
}
