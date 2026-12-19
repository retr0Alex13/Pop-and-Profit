using UnityEngine;
using TMPro;

namespace PopAndProfit
{
    public sealed class BottleCap : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private TMP_Text codeLabel;
        private PlayerInventory inventory;
        private CodeLedger recoveryLedger;
        private string code;
        private bool isScanned;
        private Bottle carrier;
        private Vector3 carrierOffset;
        private Quaternion carrierRotation;
        private Renderer[] renderers;
        public bool IsRevealed { get; private set; }
        public bool IsScanned => isScanned;
        internal void SetRecoveryLedger(CodeLedger ledger) => recoveryLedger = ledger;

        private void OnDestroy()
        {
            recoveryLedger?.UntrackCarrier(code, this);
        }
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
        public string Prompt => CanPickUp ? "Взяти кришку · Код " + ReadableCode : string.Empty;

        internal void MarkScanned()
        {
            if (isScanned) return;
            isScanned = true;
            CreateScannedMark();
        }

        private void CreateScannedMark()
        {
            Transform mark = transform.Find("ScannedMark");
            if (mark == null)
            {
                var root = new GameObject("ScannedMark");
                mark = root.transform;
                mark.SetParent(transform, false);
                mark.localPosition = new Vector3(.51f, .55f, 0f);
                mark.localRotation = Quaternion.identity;
                AddCheckBar(mark, "CheckShort", new Vector3(-.012f, 0f, -.006f), new Vector3(.045f, .006f, .025f), -38f);
                AddCheckBar(mark, "CheckLong", new Vector3(0f, 0f, .004f), new Vector3(.075f, .006f, .025f), 42f);
            }
            mark.gameObject.SetActive(true);
        }

        private static void AddCheckBar(Transform parent, string objectName, Vector3 position, Vector3 size, float angle)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = objectName;
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = position;
            bar.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
            bar.transform.localScale = size;
            Destroy(bar.GetComponent<Collider>());
            var renderer = bar.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", new Color(.24f, .91f, .68f));
            properties.SetColor("_Color", new Color(.24f, .91f, .68f));
            renderer.SetPropertyBlock(properties);
        }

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

        private float retireAt = -1f;
        internal void RetireAfterScan() => ScheduleRetirement(8f);

        internal void ApplyGlassFinish()
        {
            var properties = new MaterialPropertyBlock();
            foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mesh.name == "CapCode") continue;
                mesh.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", new Color(.95f, .64f, .18f));
                properties.SetFloat("_Metallic", .75f);
                properties.SetFloat("_Smoothness", .85f);
                mesh.SetPropertyBlock(properties);
                if (mesh.name == "CapRidge")
                    mesh.transform.localScale = Vector3.Scale(mesh.transform.localScale, new Vector3(1.5f, .65f, 1.5f));
            }
        }

        private void ScheduleRetirement(float remaining)
        {
            CancelInvoke(nameof(RemoveLooseCap));
            retireAt = Time.time + remaining;
            Invoke(nameof(RemoveLooseCap), remaining);
        }

        internal ContainerType SourceType { get; set; }
        internal CapSnapshot CaptureState()
        {
            Bottle attached = GetComponentInParent<Bottle>();
            return new CapSnapshot
            {
                code = code,
                type = SourceType,
                active = gameObject.activeSelf,
                revealed = IsRevealed,
                scanned = isScanned,
                attachedBottle = attached != null ? attached.SaveCode : null,
                followingBottle = carrier != null ? carrier.SaveCode : null,
                retireRemaining = retireAt < 0f ? -1f : Mathf.Max(0f, retireAt - Time.time),
                pose = ObjectPose.Capture(transform, GetComponent<Rigidbody>())
            };
        }

        internal string SaveCode => code;
        internal void RestoreState(CapSnapshot state, PlayerInventory owner, CodeLedger ledger)
        {
            Initialize(state.code, owner);
            SourceType = state.type;
            if (state.revealed) Reveal();
            if (state.scanned) MarkScanned();
            ledger.TrackCarrier(state.code, this);
            gameObject.SetActive(state.active);
            state.pose.Restore(transform, GetComponent<Rigidbody>());
            if (state.retireRemaining >= 0f) ScheduleRetirement(state.retireRemaining);
        }

        private void RemoveLooseCap()
        {
            retireAt = -1f;
            if (carrier == null && transform.parent == null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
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
