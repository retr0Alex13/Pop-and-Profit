using UnityEngine;

namespace PopAndProfit
{
    public sealed class HandheldCodeScanner : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private PlayerTools tools;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Collider pickupCollider;
        [SerializeField, Min(.2f)] private float scanRange = 2.5f;
        [SerializeField] private Vector3 heldPosition = new Vector3(.3f, -.28f, .52f);
        [SerializeField] private Vector3 heldRotation = new Vector3(-12f, -8f, 0f);
        public bool IsOwned { get; private set; }
        public string LastScannedCode { get; private set; } = string.Empty;
        public string Feedback { get; private set; } = "AIM AT A REVEALED CAP / LMB COPY CODE / Q STOW";
        public string Prompt => "Pick up handheld code scanner";
        public void Interact()
        {
            if (IsOwned) { return; }
            IsOwned = true;
            pickupCollider.enabled = false;
            transform.SetParent(viewCamera.transform, false);
            transform.localPosition = heldPosition;
            transform.localRotation = Quaternion.Euler(heldRotation);
            tools.EquipScanner();
        }
        public void ShowInHand(bool visible)
        {
            if (IsOwned) { gameObject.SetActive(visible); }
        }
        public BottleCap FindAimedCap()
        {
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, scanRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                BottleCap cap = hit.collider.GetComponentInParent<BottleCap>();
                return cap != null && cap.IsRevealed ? cap : null;
            }
            return null;
        }
        public bool TryScan()
        {
            if (!IsOwned || !tools.ScannerEquipped) { return false; }
            BottleCap cap = FindAimedCap();
            if (cap == null)
            {
                Feedback = "NO READ / Aim at a revealed cap within range / Q STOW";
                return false;
            }
            LastScannedCode = cap.ReadableCode;
            Feedback = "COPIED: " + LastScannedCode + " / Terminal: Paste scanned code, then Submit / Q STOW";
            return true;
        }
    }
}
