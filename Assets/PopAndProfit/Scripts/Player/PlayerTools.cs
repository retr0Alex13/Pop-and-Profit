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
        private int changedFrame = -1;
        public bool ScannerEquipped { get; private set; }
        public bool OccupiesHands => ScannerEquipped || builder.IsBuilding;
        public bool BlocksContainerInput => OccupiesHands || Time.frameCount <= changedFrame;
        public string Hint => builder.IsBuilding ? builder.Feedback : ScannerEquipped ? scanner.Feedback :
            scanner.IsOwned ? "Q  SCANNER   /   B  BUILD CONVEYORS" : "E  PICK UP THE HAND SCANNER   /   B  BUILD CONVEYORS";
        public BottleCap AimedCap => ScannerEquipped ? scanner.FindAimedCap() : null;
        public void EquipScanner()
        {
            if (!scanner.IsOwned || !movement.CanAct) { return; }
            builder.SetBuilding(false);
            SetScannerEquipped(true);
        }
        public void SetScannerEquipped(bool equipped)
        {
            ScannerEquipped = equipped && scanner.IsOwned;
            scanner.ShowInHand(ScannerEquipped);
            RefreshHands();
        }
        public void RefreshHands()
        {
            changedFrame = Time.frameCount;
            inventory.CancelOpening();
            if (inventory.ActiveBottle != null)
            {
                inventory.ActiveBottle.gameObject.SetActive(!OccupiesHands);
            }
        }
        private void Update()
        {
            if (!movement.CanAct) { return; }
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                SetScannerEquipped(false);
                builder.SetBuilding(!builder.IsBuilding);
                RefreshHands();
                return;
            }
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame && scanner.IsOwned)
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
