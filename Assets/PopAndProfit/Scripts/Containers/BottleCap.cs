using UnityEngine;
using TMPro;

namespace PopAndProfit
{
    public sealed class BottleCap : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private TMP_Text codeLabel;
        private PlayerInventory inventory;
        private string code;
        private Bottle carrier;
        private Vector3 carrierOffset;
        private Quaternion carrierRotation;
        private Renderer[] renderers;
        public bool IsRevealed { get; private set; }
        public string ReadableCode => IsRevealed ? code : string.Empty;
        public bool CanPickUp => IsRevealed && isActiveAndEnabled && transform.parent == null && (carrier == null || carrier.gameObject.activeInHierarchy && !carrier.IsHeld);
        public bool IsTravellingWith(Bottle bottle) => carrier == bottle && carrier != null;
        public static BottleCap FindAimed(Camera camera, float range)
        {
            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit first, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { return null; }
            BottleCap direct = first.collider.GetComponentInParent<BottleCap>();
            if (direct != null) { return direct.IsRevealed ? direct : null; }
            var station = first.collider.GetComponentInParent<MachineManagementInteractable>();
            if (station == null) { return null; }
            // The station's coarse collision box encloses the exposed transport surface.
            RaycastHit[] hits = Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(station.transform)) { continue; }
                BottleCap cap = hit.collider.GetComponentInParent<BottleCap>();
                return cap != null && cap.IsRevealed && cap.carrier != null && cap.carrier.transform.IsChildOf(station.transform) ? cap : null;
            }
            return null;
        }
        public void FollowBottle(Bottle bottle)
        {
            carrier = bottle;
            carrierOffset = bottle.transform.InverseTransformPoint(transform.position);
            carrierRotation = Quaternion.Inverse(bottle.transform.rotation) * transform.rotation;
            transform.SetParent(null, true);
            GetComponent<Rigidbody>().isKinematic = true;
            GetComponent<Collider>().enabled = true;
            renderers = GetComponentsInChildren<Renderer>(true);
        }
        private void LateUpdate()
        {
            if (carrier == null) { return; }
            transform.SetPositionAndRotation(carrier.transform.TransformPoint(carrierOffset), carrier.transform.rotation * carrierRotation);
            bool visible = carrier.gameObject.activeInHierarchy;
            foreach (Renderer renderer in renderers) { renderer.enabled = visible; }
            GetComponent<Collider>().enabled = visible && !carrier.IsHeld;
        }
        private void StopFollowing()
        {
            if (carrier != null) { carrier.DetachRetainedCap(this); carrier = null; }
            if (renderers != null) { foreach (Renderer renderer in renderers) { renderer.enabled = true; } }
        }
        public string Prompt => CanPickUp ? "Pick up cap / Code " + ReadableCode : string.Empty;

        public void Initialize(string bottleCode, PlayerInventory playerInventory)
        {
            code = bottleCode;
            inventory = playerInventory;
            codeLabel.text = code;
            codeLabel.gameObject.SetActive(false);
        }
        public void Reveal()
        {
            IsRevealed = true;
            codeLabel.gameObject.SetActive(true);
        }
        public void Interact()
        {
            if (CanPickUp)
            {
                inventory.TryPickUpCap(this);
            }
        }

        internal void Hold(Transform hand, Quaternion viewRotation)
        {
            Quaternion labelRotation = Quaternion.Inverse(transform.rotation) * codeLabel.transform.rotation;
            AttachTo(hand, viewRotation * Quaternion.Inverse(labelRotation));
        }

        internal void Dock(Transform dock)
        {
            AttachTo(dock, dock.rotation);
        }

        private void AttachTo(Transform parent, Quaternion rotation)
        {
            StopFollowing();
            GetComponent<Rigidbody>().isKinematic = true;
            GetComponent<Collider>().enabled = false;
            transform.SetParent(parent, true);
            transform.SetPositionAndRotation(parent.position, rotation);
        }

        internal void Drop(Vector3 position)
        {
            StopFollowing();
            transform.SetParent(null, true);
            transform.position = position;
            GetComponent<Collider>().enabled = true;
            Rigidbody body = GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}

