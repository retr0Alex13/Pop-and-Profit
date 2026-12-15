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
        public string LastScanResult { get; private set; } = "NO CAPS SCANNED";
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
        public bool IsOutputReady => isOutputReady && !transferring;
        public MachineStatus Status => IsOutputReady ? MachineStatus.OutputBlocked :
            container != null || looseCap != null ? MachineStatus.Working : MachineStatus.WaitingForInput;
        public string Feedback { get; private set; } = "SCANNER READY / Connect input";
        public string Prompt => looseCap != null
            ? isOutputReady ? "Collect scanned cap" : "Scanning cap"
            : IsOutputReady ? "Collect scanned empty container" : "Automatic bottle input / Load loose cap";
        public void Configure(PlayerInventory playerInventory, GameEconomy gameEconomy) { inventory = playerInventory; economy = gameEconomy; }
        public void Interact()
        {
            if (inventory == null) { return; }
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
                SetFeedback("SCANNING CAP...");
                return;
            }
            if (inventory.ActiveBottle != null) { SetFeedback("BOTTLES ENTER FROM THE AUTOMATIC OPENER"); }
        }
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
            SetFeedback("SCANNING...");
            return true;
        }
        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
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
                FinishScan(looseCap.ReadableCode, "NO READABLE CAP / COLLECT CAP");
                return;
            }
            BottleCap cap = container.Cap;
            string code = cap != null && cap.IsTravellingWith(container) ? cap.ReadableCode : string.Empty;

            FinishScan(code, "NO READABLE CAP / COLLECT EMPTY");
        }
        private void FinishScan(string code, string noReadFeedback)
        {
            isOutputReady = true;
            if (string.IsNullOrEmpty(code))
            {
                SetFeedback(noReadFeedback);
                RememberResult("NO READABLE CAP");
                return;
            }
            RedemptionResult result = economy.Redeem(code);
            SetFeedback(result.Status == RedemptionStatus.Winning ? "WIN! +" + Money.Format(result.Reward) :
                result.Status == RedemptionStatus.Losing ? "VALID CODE / NO PRIZE" :
                result.Status == RedemptionStatus.Duplicate ? "ALREADY SUBMITTED / NO PAYOUT" : "INVALID CODE / COLLECT EMPTY");
            RememberResult(Feedback);
        }
        private void RememberResult(string result)
        {
            LastScanResult = result;
            if (lastResultDisplay != null) { lastResultDisplay.text = "LAST CAP\n" + result; }
        }
        private void ClearOutput()
        {
            transferring = false;
            container = null;
            looseCap = null;
            isOutputReady = false;
            SetFeedback("SCANNER READY / Connect input");
        }
        private void DiscardScannedCap()
        {
            if (container == null) { return; }
            BoxCollider footprint = GetComponent<BoxCollider>();
            float frontEdge = footprint != null ? footprint.center.z - footprint.size.z * .5f - .15f : -1.1f;
            Vector3 releasePosition = transform.TransformPoint(new Vector3(0f, 1.25f, frontEdge));
            container.ReleaseRetainedCap(releasePosition, -transform.forward * .65f + Vector3.up * .2f);
        }
        private void Start() { SetFeedback(Feedback); RememberResult(LastScanResult); }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
