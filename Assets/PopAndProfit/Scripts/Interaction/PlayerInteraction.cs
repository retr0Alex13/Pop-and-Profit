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
        public MonoBehaviour CurrentTarget
        {
            get
            {
                bool scannerEquipped = tools != null && tools.ScannerEquipped;
                if (tools != null && tools.OccupiesHands && !scannerEquipped) { return null; }
                BottleCap aimedCap = scannerEquipped ? tools.AimedCap : null;
                MonoBehaviour component = aimedCap != null ? aimedCap : target as MonoBehaviour;
                if (!movement.CanAct || component == null || !component.isActiveAndEnabled ||
                    component is Bottle bottle && (bottle.IsHeld || bottle.IsDocked) ||
                    component is BottleCap cap && (scannerEquipped ? aimedCap == null : !cap.CanPickUp))
                {
                    return null;
                }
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
                    return "[LMB] Copy cap code";
                }
                if (current is MachineManagementInteractable management)
                {
                    return management.DirectAction == null ? "[F] Settings" : "[E] " + management.Prompt + "  /  [F] Settings";
                }
                return "[E] " + ((IPlayerInteractable)current).Prompt;
            }
        }
        private void Update()
        {
            RefreshTarget();
            MonoBehaviour current = CurrentTarget;
            Keyboard keyboard = Keyboard.current;
            if (current == null || keyboard == null || tools != null && tools.ScannerEquipped && current is BottleCap)
            {
                return;
            }
            if (keyboard.fKey.wasPressedThisFrame && current is MachineManagementInteractable management)
            {
                management.OpenSettings();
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


