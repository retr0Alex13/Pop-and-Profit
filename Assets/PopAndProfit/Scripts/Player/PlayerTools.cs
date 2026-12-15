using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    // Resolve tool changes before inventory or interaction reads the same input frame.
    [DefaultExecutionOrder(-200)]
    public sealed class PlayerTools : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private HandheldCodeScanner scanner;
        [SerializeField] private ConveyorBuilder builder;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private EquipmentShop equipmentShop;
        [SerializeField] private BuildMenu buildMenu;
        private int changedFrame = -1;
        public bool ScannerEquipped { get; private set; }
        public bool CanAct => movement.CanAct;
        public bool OccupiesHands => ScannerEquipped || builder.IsBuilding || placement != null && placement.IsPlacing;
        public bool BlocksContainerInput => OccupiesHands || Time.frameCount <= changedFrame;
        public string Hint => placement != null && placement.IsPlacing ? placement.Feedback :
            equipmentShop != null && Time.time < shopHintUntil ? equipmentShop.Feedback : builder.IsBuilding ? builder.Feedback : ScannerEquipped ? scanner.Feedback :
            scanner != null && scanner.IsOwned ? "Q  SCANNER   /   B  BUILD MENU" : "BUY HAND SCANNER AT TERMINAL / TOOLS   /   B  BUILD MENU";
        private float shopHintUntil;
        public BottleCap AimedCap => ScannerEquipped ? scanner.FindAimedCap() : null;
        public void RegisterScanner(HandheldCodeScanner purchased) { scanner = purchased; }
        public void EquipScanner()
        {
            if (scanner == null || !scanner.IsOwned || !movement.CanAct || placement != null && placement.IsPlacing) { return; }
            builder.SetBuilding(false);
            SetScannerEquipped(true);
        }
        public void SetScannerEquipped(bool equipped)
        {
            ScannerEquipped = equipped && scanner != null && scanner.IsOwned;
            if (scanner != null) { scanner.ShowInHand(ScannerEquipped); }
            RefreshHands();
        }
        public void RefreshHands()
        {
            changedFrame = Time.frameCount;
            inventory.CancelOpening();
            inventory.RefreshHeldItemVisibility();
        }
        private void Update()
        {
            if (!movement.CanAct) { return; }
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                SetScannerEquipped(false);
                if (equipmentShop != null)
                {
                    if (buildMenu != null) { buildMenu.SetOpen(true); }
                    shopHintUntil = Time.time + 3f;
                    RefreshHands();
                    return;
                }
                builder.SetBuilding(!builder.IsBuilding);
                RefreshHands();
                return;
            }
            if (placement != null && placement.IsPlacing) { return; }
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame && scanner != null && scanner.IsOwned)
            {
                builder.SetBuilding(false);
                SetScannerEquipped(!ScannerEquipped);
                return;
            }
            if (ScannerEquipped && Time.frameCount > changedFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                scanner.TryScan();
            }
        }
    }
}
