using UnityEngine;

namespace PopAndProfit
{
    public sealed class HandheldCodeScanner : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private PlayerTools tools;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Collider pickupCollider;
        [SerializeField] private GameEconomy economy;
        [SerializeField, Min(1)] private int purchasePrice = 25;
        public int PurchasePrice => Mathf.Max(1, purchasePrice);
        [SerializeField, Min(.2f)] private float scanRange = 2.5f;
        [SerializeField] private Vector3 heldPosition = new Vector3(.3f, -.28f, .52f);
        [SerializeField] private Vector3 heldRotation = new Vector3(-12f, -8f, 0f);
        public bool IsOwned { get; private set; }
        public string LastScannedCode { get; private set; } = string.Empty;
        public string Feedback { get; private set; } = "AIM AT A REVEALED CAP / LMB COPY CODE / Q STOW";
        public string Prompt => "Buy handheld code scanner / " + Money.Format(PurchasePrice);
        public void Configure(PlayerTools playerTools, Camera camera, GameEconomy gameEconomy)
        {
            tools = playerTools; viewCamera = camera; economy = gameEconomy;
        }
        public void Interact()
        {
            if (TryBuy()) { tools.EquipScanner(); }
        }
        public bool TryBuy()
        {
            if (IsOwned) { return false; }
            if (economy == null || economy.Wallet == null || !economy.Wallet.TrySpend(PurchasePrice))
            {
                Feedback = "NOT ENOUGH MONEY / Handheld scanner costs " + Money.Format(PurchasePrice);
                return false;
            }
            IsOwned = true;
            pickupCollider.enabled = false;
            transform.SetParent(viewCamera.transform, false);
            transform.localPosition = heldPosition;
            transform.localRotation = Quaternion.Euler(heldRotation);
            Feedback = "SCANNER PURCHASED / Q EQUIP / LMB COPY CAP CODE";
            ShowInHand(false);
            return true;
        }
        public void ShowInHand(bool visible)
        {
            if (IsOwned) { gameObject.SetActive(visible); }
        }
        public BottleCap FindAimedCap()
        {
            return BottleCap.FindAimed(viewCamera, scanRange);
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
