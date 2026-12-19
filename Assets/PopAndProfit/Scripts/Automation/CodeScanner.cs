using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class CodeScanner : MonoBehaviour, IPlayerInteractable, IConveyorReceiver, IMachineStatus
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private TMP_Text display;
        [SerializeField] private TMP_Text lastResultDisplay;
        public string LastScanResult { get; private set; } = "ЩЕ НЕМАЄ КОДІВ";
        [SerializeField] private Transform inputDock;
        [SerializeField] private Transform scanDock;
        [SerializeField] private Transform outputDock;
        [SerializeField, Min(.05f)] private float scanningDuration = 2f;
        [SerializeField] private MachineUpgrades upgrades;
        [SerializeField] private Bottle container;
        [SerializeField] private BottleCap looseCap;
        [SerializeField] private float elapsed;
        [SerializeField] private bool isOutputReady;
        public Vector3 InputPosition => inputDock.position;
        public Vector3 InputDirection => inputDock.right;
        public Vector3 OutputPosition => outputDock.position;
        public Vector3 OutputDirection => outputDock.right;
        private Transform ScanDock => scanDock != null ? scanDock : inputDock;
        public Bottle Container => container;
        public int Count => container != null || looseCap != null ? 1 : 0;
        public int BufferCount => Count;
        public int Capacity => 1;
        public float Duration => Upgrades != null ? Upgrades.Duration : scanningDuration;
        public MachineUpgrades Upgrades => upgrades != null ? upgrades : upgrades = GetComponent<MachineUpgrades>();
        public float ScanProgress => Count == 0 || isOutputReady ? 0f : Mathf.Clamp01(elapsed / Duration);
        private bool transferring;
        private BottleCap scannedCap;
        public bool IsOutputReady => isOutputReady && !transferring;
        public MachineStatus Status => IsOutputReady ? MachineStatus.OutputBlocked :
            container != null || looseCap != null ? MachineStatus.Working : MachineStatus.WaitingForInput;
        public string Feedback { get; private set; } = "СКАНЕР ГОТОВИЙ / Під’єднайте вхід";
        public string Prompt => looseCap != null
            ? isOutputReady ? "Забрати перевірену кришку" : "Сканування кришки"
            : IsOutputReady ? "Забрати перевірену тару" : CanReceiveFromPlayer(inventory != null ? inventory.ActiveBottle : null)
                ? "Завантажити відкриту тару з приєднаною кришкою" : "Автоматична подача / Вставити кришку";
        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy)
        {
            inventory = playerInventory;
            economy = gameEconomy;
            upgrades = MachineUpgrades.Bind(this, economy, EquipmentKind.Scanner, ApplyUpgrades);
        }

        private void ApplyUpgrades(GlobalUpgrades campaign)
        {
            Upgrades.ApplyProcessing(UpgradeId.ScannerSpeed, ref elapsed);
        }
        public void Interact()
        {
            if (!isActiveAndEnabled || inventory == null) { return; }
            if (looseCap != null)
            {
                if (isOutputReady && inventory.TryCollectDockedCap(looseCap)) { ClearOutput(); }
                return;
            }
            if (IsOutputReady && inventory.TryPickUp(container)) { DiscardScannedCap(); ClearOutput(); return; }
            if (Count == 0 && inventory.HeldCap != null)
            {
                looseCap = inventory.RemoveHeldCap();
                if (looseCap == null) { return; }
                looseCap.Dock(ScanDock);
                elapsed = 0f;
                isOutputReady = false;
                SetFeedback("СКАНУВАННЯ КРИШКИ…");
                return;
            }
            if (inventory.ActiveBottle is Bottle held)
            {
                if (CanReceiveFromPlayer(held))
                {
                    Bottle removed = inventory.RemoveActive();
                    if (removed == held)
                    {
                        container = held;
                        container.Dock(ScanDock);
                        elapsed = 0f;
                        SetFeedback("СКАНУВАННЯ…");
                        return;
                    }
                    if (removed != null) inventory.TryPickUp(removed);
                }
                SetFeedback("ПОТРІБНА ВІДКРИТА ТАРА З ПРИЄДНАНОЮ КРИШКОЮ");
            }
        }
        private bool CanReceiveFromPlayer(Bottle bottle) => isActiveAndEnabled && inventory != null && bottle != null &&
            bottle.IsHeld && bottle.IsOpened && bottle.WasOpenedAutomatically && bottle.Cap != null &&
            bottle.Cap.IsRevealed && bottle.Cap.IsTravellingWith(bottle) && !string.IsNullOrEmpty(bottle.Cap.ReadableCode) &&
            Count == 0 && !isOutputReady;
        public bool CanReceive(Bottle bottle) => isActiveAndEnabled && bottle != null && !bottle.IsHeld && bottle.IsOpened && bottle.WasOpenedAutomatically && Count == 0 && !isOutputReady;
        public bool TryReceive(Bottle bottle)
        {
            if (!CanReceive(bottle)) { return false; }
            container = bottle;
            bool incoming = bottle.IsDocked;
            container.Dock(ScanDock);
            if (incoming) { container.transform.position = InputPosition; }
            container.gameObject.SetActive(true);
            elapsed = 0f;
            SetFeedback("СКАНУВАННЯ…");
            return true;
        }
        internal void CaptureState(MachineSnapshot state)
        {
            if (container != null) state.stock = new[] { DockedStock.Capture(container) };
            state.cap = looseCap != null ? looseCap.SaveCode : null;
            state.scannedCap = scannedCap != null && container != null && scannedCap.IsTravellingWith(container) ? scannedCap.SaveCode : null;
            state.elapsed = elapsed;
            state.outputReady = isOutputReady;
            state.transferring = transferring;
            state.feedback = Feedback;
            state.lastScan = LastScanResult;
        }

        internal void RestoreState(MachineSnapshot state, System.Collections.Generic.Dictionary<string, Bottle> world,
            System.Collections.Generic.Dictionary<string, BottleCap> caps)
        {
            if (state.stock.Length != 0)
            {
                container = world[state.stock[0].code];
                container.Dock(ScanDock);
            }
            if (!string.IsNullOrEmpty(state.cap))
            {
                looseCap = caps[state.cap];
                looseCap.Dock(state.outputReady ? outputDock : ScanDock);
            }
            if (!string.IsNullOrEmpty(state.scannedCap)) scannedCap = caps[state.scannedCap];
            elapsed = state.elapsed;
            isOutputReady = state.outputReady;
            transferring = state.transferring;
            SetFeedback(state.feedback);
            RememberResult(state.lastScan);
        }

        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (Time.timeScale == 0f)
            {
                return;
            }

            if (container == null && looseCap == null)
            {
                if (isOutputReady) { ClearOutput(); }
                return;
            }
            if (isOutputReady)
            {
                if (container != null)
                {
                    var next = ConveyorConnections.ReadyReceiver(OutputPosition, OutputDirection, this, container);
                    transferring = next != null;
                    if (!transferring) return;
                    container.transform.position = Vector3.MoveTowards(container.transform.position, OutputPosition, Time.deltaTime * 1.8f);
                    if (container.transform.position != OutputPosition) return;
                    if (next.TryReceive(container)) { DiscardScannedCap(); ClearOutput(); }
                }
                return;
            }
            if (container != null)
            {
                Vector3 destination = ScanDock.position;
                container.transform.position = Vector3.MoveTowards(container.transform.position, destination, Time.deltaTime * 1.8f);
                if (container.transform.position != destination) { return; }
            }
            elapsed += Time.deltaTime;
            if (elapsed < Duration || economy == null) { return; }

            if (looseCap != null)
            {
                looseCap.Dock(outputDock);
                FinishScan(looseCap.ReadableCode, "КОД НЕ ЗЧИТАНО / ЗАБЕРІТЬ КРИШКУ");
                return;
            }
            BottleCap cap = container.Cap;
            string code = cap != null && cap.IsTravellingWith(container) ? cap.ReadableCode : string.Empty;

            FinishScan(code, "КОД НЕ ЗЧИТАНО / ЗАБЕРІТЬ ТАРУ");
        }
        private void FinishScan(string code, string noReadFeedback)
        {
            isOutputReady = true;
            if (string.IsNullOrEmpty(code))
            {
                SetFeedback(noReadFeedback);
                RememberResult("КОД НЕ ЗЧИТАНО");
                return;
            }
            RedemptionResult result = economy.Redeem(code);
            if (container != null && (result.Accepted || result.Status == RedemptionStatus.Duplicate))
                scannedCap = container.Cap;
            SetFeedback(result.Status == RedemptionStatus.Winning ? "ВИГРАШ! +" + Money.Format(result.Reward) :
                result.Status == RedemptionStatus.Losing ? "КОД ДІЙСНИЙ / БЕЗ ВИГРАШУ" :
                result.Status == RedemptionStatus.Duplicate ? "КОД ВЖЕ ПЕРЕВІРЕНО" : "НЕДІЙСНИЙ КОД / ЗАБЕРІТЬ ТАРУ");
            RememberResult(Feedback);
        }
        private void RememberResult(string result)
        {
            LastScanResult = result;
            if (lastResultDisplay != null) { lastResultDisplay.text = "ОСТАННЯ КРИШКА\n" + result; }
        }
        private void ClearOutput()
        {
            transferring = false;
            container = null;
            looseCap = null;
            scannedCap = null;
            isOutputReady = false;
            SetFeedback("СКАНЕР ГОТОВИЙ / Під’єднайте вхід");
        }
        private void DiscardScannedCap()
        {
            if (container == null) { return; }
            if (scannedCap != null && scannedCap.IsTravellingWith(container)) scannedCap.RetireAfterScan();
            BoxCollider footprint = GetComponent<BoxCollider>();
            float frontEdge = footprint != null ? footprint.center.z - footprint.size.z * .5f - .15f : -1.1f;
            Vector3 releasePosition = transform.TransformPoint(new Vector3(0f, 1.25f, frontEdge));
            container.ReleaseRetainedCap(releasePosition, -transform.forward * .65f + Vector3.up * .2f);
        }
        private void Start()
        {
            if (display != null) display.font = SodaHudGraphic.Face();
            if (lastResultDisplay != null) lastResultDisplay.font = SodaHudGraphic.Face();
            SetFeedback(Feedback);
            RememberResult(LastScanResult);
        }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
