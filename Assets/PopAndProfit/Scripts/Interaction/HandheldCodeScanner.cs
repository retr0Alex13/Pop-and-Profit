using UnityEngine;
using System.Collections.Generic;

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
        private readonly List<string> memory = new List<string>(MemoryCapacity);
        public const int MemoryCapacity = 5;
        public float ScanNoticeUntil { get; private set; }
        public string ScanNotice { get; private set; }
        public bool LastScanSucceeded { get; private set; }
        public IReadOnlyList<string> Memory => memory;
        public bool MemoryEnabled { get; private set; }
        public bool BatchEnabled { get; private set; }
        public void ClearMemory() => memory.Clear();
        public bool UpgradeMemory()
        {
            int price = MemoryEnabled ? 100 : 50;
            if (!IsOwned || BatchEnabled || !economy.Rules.V3 || !economy.Wallet.TrySpend(price)) return false;
            economy.Statistics.RecordUpgradePurchase(price);
            if (MemoryEnabled) BatchEnabled = true;
            else MemoryEnabled = true;
            return true;
        }
        public bool IsOwned { get; private set; }
        public string LastScannedCode { get; private set; } = string.Empty;
        public string Feedback { get; private set; } = "Наведіть на кришку · ЛКМ — зчитати · Q — сховати";
        public string Prompt => "Придбати ручний сканер · " + Money.Format(PurchasePrice);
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
                Feedback = "Бракує коштів · Вартість сканера " + Money.Format(PurchasePrice);
                return false;
            }
            economy.Statistics.RecordEquipmentPurchase(PurchasePrice);
            GiveToPlayer();
            return true;
        }

        private void GiveToPlayer()
        {
            IsOwned = true;
            pickupCollider.enabled = false;
            transform.SetParent(viewCamera.transform, false);
            transform.localPosition = heldPosition;
            transform.localRotation = Quaternion.Euler(heldRotation);
            Feedback = "Сканер придбано · Q — взяти · ЛКМ — зчитати";
            ShowInHand(false);
        }

        internal ScannerSnapshot CaptureState() => new ScannerSnapshot
        {
            owned = IsOwned,
            memoryEnabled = MemoryEnabled,
            batchEnabled = BatchEnabled,
            lastScanned = LastScannedCode,
            memory = memory.ToArray()
        };

        internal void RestoreState(ScannerSnapshot state)
        {
            if (state.owned) GiveToPlayer();
            MemoryEnabled = state.memoryEnabled;
            BatchEnabled = state.batchEnabled;
            LastScannedCode = state.lastScanned;
            memory.Clear();
            memory.AddRange(state.memory);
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
            ScanNoticeUntil = Time.unscaledTime + 2.2f;
            LastScanSucceeded = cap != null;
            if (cap == null)
            {
                ScanNotice = "Код не зчитано";
                Feedback = "Код не зчитано · Підійдіть ближче до кришки · Q — сховати";
                return false;
            }
            LastScannedCode = cap.ReadableCode;
            bool alreadyScanned = cap.IsScanned;
            cap.MarkScanned();
            ScanNotice = (alreadyScanned ? "Уже зчитано · " : "Скопійовано · ") + LastScannedCode;
            if (MemoryEnabled && !memory.Contains(LastScannedCode))
            {
                if (memory.Count == MemoryCapacity) memory.RemoveAt(0);
                memory.Add(LastScannedCode);
            }
            Feedback = (alreadyScanned ? "Уже зчитано: " : "Скопійовано: ") + LastScannedCode + (MemoryEnabled ? $" / Пам’ять {memory.Count}/{MemoryCapacity} (останній)" : "") + " / Q — сховати";
            return true;
        }
    }
}
