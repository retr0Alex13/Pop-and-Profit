using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private float interactionDistance = 3f;
        private IPlayerInteractable target;
        private PlayerInventory inventory;
        private void Awake() => inventory = GetComponent<PlayerInventory>();
        public MonoBehaviour CurrentTarget
        {
            get
            {
                if (movement.IsOpening) return null;
                bool scannerEquipped = tools != null && tools.ScannerEquipped;
                if (tools != null && tools.Crate != null)
                {
                    var hopper = (target as MonoBehaviour)?.GetComponentInParent<BottleHopper>();
                    return movement.CanAct && hopper != null && hopper.isActiveAndEnabled ? hopper : null;
                }
                BottleCap aimedCap = scannerEquipped ? tools.AimedCap : null;
                if (scannerEquipped && aimedCap == null) return null;
                if (tools != null && tools.OccupiesHands && !scannerEquipped) { return null; }
                MonoBehaviour component = aimedCap != null ? aimedCap : target as MonoBehaviour;
                ConveyorSegment targetBelt = (target as MonoBehaviour)?.GetComponentInParent<ConveyorSegment>();
                if (!scannerEquipped && target is MachineManagementInteractable && targetBelt != null && targetBelt.Container != null)
                    component = targetBelt.Container;
                else if (!scannerEquipped && targetBelt != null && inventory != null && inventory.ActiveBottle is Bottle held &&
                         targetBelt.CanReceive(held))
                    component = targetBelt;
                if (!movement.CanAct || component == null || !component.isActiveAndEnabled ||
                    component is Bottle bottle && (bottle.IsHeld || bottle.IsDocked &&
                        (targetBelt == null || targetBelt.Container != bottle)) ||
                    component is BottleCap cap && (scannerEquipped ? aimedCap == null : !cap.CanPickUp))
                {
                    return null;
                }
                if (component is Bottle beltBottle && beltBottle.IsDocked &&
                    (targetBelt == null || targetBelt.Container != beltBottle)) return null;
                return component;
            }
        }
        public string Prompt
        {
            get
            {
                MonoBehaviour current = CurrentTarget;
                if (current == null)
                {
                    return string.Empty;
                }
                if (tools != null && tools.ScannerEquipped && current is BottleCap)
                {
                    BottleCap cap = (BottleCap)current;
                    return cap.IsScanned ? "[ЛКМ] Уже зчитано · сканувати повторно" : "[ЛКМ] Сканувати";
                }
                if (current is ConveyorSegment && inventory != null && inventory.ActiveBottle != null)
                    return target is MachineManagementInteractable ? "[E] Поставити на конвеєр  /  [F] Налаштування" : "[E] Поставити на конвеєр";
                if (current is Bottle beltBottle && beltBottle.IsDocked)
                {
                    string pickupPrompt = inventory != null && inventory.Count >= inventory.Capacity
                        ? "[E] Інвентар заповнений"
                        : "[E] Взяти тару з конвеєра";
                    return target is MachineManagementInteractable ? pickupPrompt + "  /  [F] Налаштування" : pickupPrompt;
                }
                if (current is BottleHopper hopper && tools != null && tools.Crate != null)
                    return hopper.MissingModule(tools.Crate.Type) ?? $"[E] Завантажити ящик ({hopper.Count}/{hopper.Capacity})";
                if (current is MachineManagementInteractable management)
                {
                    return management.DirectAction == null ? "[F] Налаштування" : "[E] " + management.Prompt + "  /  [F] Налаштування";
                }
                return "[E] " + ((IPlayerInteractable)current).Prompt;
            }
        }
        private void Update()
        {
            RefreshTarget();
            MonoBehaviour current = CurrentTarget;
            Keyboard keyboard = Keyboard.current;
            if (movement.CanAct && keyboard != null && tools != null && tools.Crate != null)
            {
                if (keyboard.gKey.wasPressedThisFrame) tools.Crate.TryPlace(viewCamera);
                else if (keyboard.eKey.wasPressedThisFrame && current is BottleHopper hopper) tools.Crate.Load(hopper);
                return;
            }
            if (current == null || keyboard == null || tools != null && tools.ScannerEquipped && current is BottleCap)
            {
                return;
            }
            if (keyboard.fKey.wasPressedThisFrame && current is SupplyCrate crate)
            {
                crate.Carry();
            }
            else if (keyboard.fKey.wasPressedThisFrame && target is MachineManagementInteractable management)
            {
                management.OpenSettings();
            }
            else if (keyboard.eKey.wasPressedThisFrame && current is ConveyorSegment inputBelt && inventory.ActiveBottle is Bottle held)
            {
                inputBelt.TryReceiveFromPlayer(inventory, held);
            }
            else if (keyboard.eKey.wasPressedThisFrame && current is Bottle beltBottle && beltBottle.IsDocked &&
                     beltBottle.GetComponentInParent<ConveyorSegment>() is ConveyorSegment belt)
            {
                belt.TryTake(beltBottle, inventory);
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                ((IPlayerInteractable)current).Interact();
            }
            else
            {
                return;
            }
            RefreshTarget();
        }
        private void RefreshTarget()
        {
            target = null;
            if (!movement.CanAct)
            {
                return;
            }
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                MachineManagementInteractable management = hit.collider.GetComponentInParent<MachineManagementInteractable>();
                target = management != null ? management : hit.collider.GetComponentInParent<IPlayerInteractable>();
                if (management != null)
                {
                    BottleCap cap = BottleCap.FindAimed(viewCamera, interactionDistance);
                    if (cap != null && cap.CanPickUp) { target = cap; }
                }
            }
        }
        private void OnDisable()
        {
            target = null;
        }
    }
}
