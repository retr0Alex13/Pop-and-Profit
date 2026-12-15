using System;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class Bottle : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private ContainerType containerType;
        [SerializeField] private Rigidbody body;
        [SerializeField] private Collider bottleCollider;
        [SerializeField] private BottleCap cap;
        private PlayerInventory inventory;
        private CodeLedger ledger;
        private string code;
        private bool isHeld;
        private bool isDocked;
        public event Action<Bottle> OnPickedUp;
        public event Action OnOpened;
        public ContainerType ContainerType => containerType;
        public string DisplayName => containerType == ContainerType.TinCan ? "tin can" : "bottle";
        public bool IsOpened
        {
            get; private set;
        }
        public bool IsHeld => isHeld;
        public bool IsDocked => isDocked;
        public BottleCap Cap => cap;
        public bool RetainsCap { get; private set; }
        public bool WasOpenedAutomatically { get; private set; }
        internal void DetachRetainedCap(BottleCap detached) { if (detached == cap) { RetainsCap = false; } }
        public string RevealedCode => IsOpened ? code : string.Empty;
        public string Prompt => "Pick up " + (IsOpened ? "empty " : "sealed ") + DisplayName;
        public void Initialize(PlayerInventory playerInventory, CodeLedger codeLedger)
        {
            inventory = playerInventory;
            ledger = codeLedger;
            code = ledger.RegisterBottle();
            if (cap != null)
            {
                cap.Initialize(code, inventory);
            }
        }
        public void Interact()
        {
            if (!isDocked)
            {
                inventory.TryPickUp(this);
            }
        }
        public void Hold(Transform hand)
        {
            isHeld = true;
            isDocked = false;
            body.isKinematic = true;
            bottleCollider.enabled = false;
            transform.SetParent(hand, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            OnPickedUp?.Invoke(this);
        }
        public void Dock(Transform dock)
        {
            isHeld = false;
            isDocked = true;
            body.isKinematic = true;
            bottleCollider.enabled = false;
            transform.SetParent(dock, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
        public void Drop(Vector3 position)
        {
            isHeld = false;
            isDocked = false;
            gameObject.SetActive(true);
            transform.SetParent(null, true);
            transform.position = position;
            bottleCollider.enabled = true;
            body.isKinematic = false;
        }
        public bool Open()
        {
            return Open(false);
        }
        public bool OpenInMachine()
        {
            return Open(true);
        }
        public void ReleaseRetainedCap(Vector3 position, Vector3 velocity)
        {
            if (!RetainsCap || cap == null || !cap.IsTravellingWith(this)) { return; }
            RetainsCap = false;
            cap.Drop(position);
            cap.GetComponent<Rigidbody>().linearVelocity = velocity;
            cap.GetComponent<Rigidbody>().angularVelocity = new Vector3(2f, 3f, 1f);
        }
        private bool Open(bool retainCap)
        {
            if (IsOpened || !ledger.Reveal(code))
            {
                return false;
            }
            IsOpened = true;
            WasOpenedAutomatically = retainCap;
            RetainsCap = retainCap;
            if (cap != null)
            {
                cap.Reveal();
                if (isHeld)
                {
                    inventory.InspectCap(cap.ReadableCode);
                }
            }
            OnOpened?.Invoke();
            if (ContainerType == ContainerType.TinCan) ContainerOpeningAudio.PlayCan(this, WasOpenedAutomatically);
            return true;
        }
        private void OnDestroy()
        {
            if (cap != null && cap.IsTravellingWith(this)) { cap.Drop(cap.transform.position); }
        }
    }
}
