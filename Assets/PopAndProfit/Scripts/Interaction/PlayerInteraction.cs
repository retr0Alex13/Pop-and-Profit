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
                MonoBehaviour component = tools != null && tools.ScannerEquipped && tools.AimedCap != null ? tools.AimedCap : target as MonoBehaviour;
                if (tools != null && tools.OccupiesHands && !tools.ScannerEquipped) { return null; }
                if (!movement.CanAct || component == null || !component.isActiveAndEnabled || component is Bottle bottle && bottle.IsHeld)
                {
                    return null;
                }
                return component;
            }
        }
        public string Prompt => CurrentTarget == null ? string.Empty : tools != null && tools.ScannerEquipped && CurrentTarget is BottleCap ? "[LMB] Copy cap code" : "[E] " + target.Prompt;
        private void Update()
        {
            RefreshTarget();
            if (CurrentTarget != null && !(tools != null && tools.ScannerEquipped && CurrentTarget is BottleCap) && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                target.Interact();
                RefreshTarget();
            }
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
                target = hit.collider.GetComponentInParent<IPlayerInteractable>();
            }
        }
        private void OnDisable()
        {
            target = null;
        }
    }
}


