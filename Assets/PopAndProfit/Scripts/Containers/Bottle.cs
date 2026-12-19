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
        public string DisplayName => containerType == ContainerType.TinCan ? "банка" : containerType == ContainerType.Glass ? "скляна пляшка" : "пляшка";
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
        public string Prompt => "Взяти · " + (IsOpened ? "порожня " : "закрита ") + DisplayName;
        public void Initialize(PlayerInventory playerInventory, CodeLedger codeLedger)
        {
            Initialize(playerInventory, codeLedger, containerType);
        }
        public void Initialize(PlayerInventory playerInventory, CodeLedger codeLedger, ContainerType type, bool starter = false)
        {
            if (ledger != null) return;
            containerType = type;
            if (type == ContainerType.Glass) ConfigureGlass();
            inventory = playerInventory;
            ledger = codeLedger;
            ledger.ActiveStock++;
            code = ledger.RegisterBottle(starter && type == ContainerType.Bottle);
            if (cap != null)
            {
                cap.Initialize(code, inventory);
                cap.SourceType = containerType;
                ledger.TrackCarrier(code, cap);
            }
        }
        private void ConfigureGlass()
        {
            name = "Glass Bottle";
            var properties = new MaterialPropertyBlock();
            foreach (var mesh in GetComponentsInChildren<MeshRenderer>(true))
            {
                bool crown = cap != null && mesh.transform.IsChildOf(cap.transform);
                if (!crown && mesh.name != "SmoothBottleShell") continue;
                if (mesh.name == "CapCode") continue;
                mesh.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", crown ? new Color(.95f, .64f, .18f) : new Color(.11f, .55f, .36f, .68f));
                properties.SetFloat("_Metallic", crown ? .75f : 0f);
                properties.SetFloat("_Smoothness", .85f);
                mesh.SetPropertyBlock(properties);
                if (mesh.name == "CapRidge")
                    mesh.transform.localScale = Vector3.Scale(mesh.transform.localScale, new Vector3(1.5f, .65f, 1.5f));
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
            if (ContainerType != ContainerType.Bottle) ContainerOpeningAudio.PlayCan(this, WasOpenedAutomatically);
            return true;
        }
        internal string SaveCode => code;
        internal bool IsRecycled { get; set; }
        internal BottleSnapshot CaptureState() => new BottleSnapshot
        {
            code = code,
            type = containerType,
            opened = IsOpened,
            automatic = WasOpenedAutomatically,
            active = gameObject.activeSelf,
            pose = ObjectPose.Capture(transform, body)
        };

        internal void RestoreState(BottleSnapshot snapshot, PlayerInventory owner, CodeLedger savedLedger, bool hasAttachedCap)
        {
            containerType = snapshot.type;
            if (containerType == ContainerType.Glass) ConfigureGlass();
            inventory = owner;
            ledger = savedLedger;
            ledger.ActiveStock++;
            code = snapshot.code;
            IsOpened = snapshot.opened;
            WasOpenedAutomatically = snapshot.automatic;
            if (!hasAttachedCap && cap != null)
            {
                cap.gameObject.SetActive(false);
                Destroy(cap.gameObject);
                cap = null;
            }
            gameObject.SetActive(snapshot.active);
            snapshot.pose.Restore(transform, body);
        }

        internal void RestoreCapReference(BottleCap restored, bool following)
        {
            cap = restored;
            RetainsCap = following;
        }

        private void OnDestroy()
        {
            if (ledger != null) ledger.ActiveStock--;
            if (cap != null && cap.IsTravellingWith(this)) { cap.Drop(cap.transform.position); }
        }
    }
}
