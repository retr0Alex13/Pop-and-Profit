using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    [DefaultExecutionOrder(-150)]
    public sealed class EquipmentPlacement : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private Transform equipmentRoot;
        [SerializeField] private Material validPreviewMaterial;
        [SerializeField] private Material invalidPreviewMaterial;
        [SerializeField, Min(.1f)] private float gridSize = .5f;
        [SerializeField] private float floorHeight;
        [SerializeField, Min(1f)] private float buildRange = 6f;
        [SerializeField, Min(0f)] private float portSnapDistance = .35f;
        private EquipmentDefinition definition;
        private EquipmentShop shop;
        private EquipmentInstance movingInstance;
        private GameObject preview;
        private Transform straightPreview, bendPreview;
        private bool autoBelt;
        private readonly List<MeshRenderer> previewRenderers = new List<MeshRenderer>();
        private readonly List<PlacementPort> availableInputs = new List<PlacementPort>();
        private readonly List<PlacementPort> availableOutputs = new List<PlacementPort>();
        private PlacementPort? localInput;
        private PlacementPort? localOutput;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private Quaternion orientation;
        private int changedFrame;
        private bool? previewWasValid;
        private readonly struct PlacementPort
        {
            public Vector3 Position { get; }
            public Vector3 Direction { get; }
            public PlacementPort(Vector3 position, Vector3 direction) { Position = position; Direction = direction; }
        }
        public bool IsPlacing => definition != null;
        public string Feedback { get; private set; } = string.Empty;
        public event Action<EquipmentInstance> OnPlaced;

        public bool BeginPlacement(EquipmentDefinition equipmentDefinition, EquipmentShop equipmentShop)
        {
            if (movement.IsOpening || movement.IsPaused || equipmentDefinition == null || equipmentDefinition.Prefab == null || equipmentShop == null || equipmentShop.GetPendingCount(equipmentDefinition) <= 0) { return false; }
            CancelPlacement();
            definition = equipmentDefinition;
            shop = equipmentShop;
            orientation = Quaternion.Euler(0f, Mathf.Round(viewCamera.transform.eulerAngles.y / 90f) * 90f, 0f);
            StartPreview(definition.Prefab.transform);
            return true;
        }
        public bool BeginMove(EquipmentInstance instance)
        {
            if (movement.IsOpening || movement.IsPaused || instance == null || instance.Definition == null || !instance.gameObject.activeInHierarchy) { return false; }
            CancelPlacement();
            definition = instance.Definition;
            movingInstance = instance;
            originalPosition = instance.transform.position;
            originalRotation = instance.transform.rotation;
            orientation = instance.TryGetComponent(out ConveyorSegment belt) ? Quaternion.LookRotation(belt.OutputDirection) : originalRotation;
            StartPreview(instance.transform);
            // Keep the same machine and its docked contents; disable receivers while repositioning.
            instance.gameObject.SetActive(false);
            return true;
        }
        public void CancelPlacement()
        {
            if (!IsPlacing) { return; }
            if (movingInstance != null)
            {
                movingInstance.transform.SetPositionAndRotation(originalPosition, originalRotation);
                movingInstance.gameObject.SetActive(true);
            }
            FinishPlacement();
        }
        private void StartPreview(Transform source)
        {
            autoBelt = definition.Prefab.TryGetComponent(out ConveyorSegment belt) && belt.CornerModel;
            if (autoBelt) source = definition.Prefab.transform;
            CapturePorts(source);
            preview = new GameObject("Equipment placement preview");
            previewWasValid = null;
            preview.layer = 2;
            straightPreview = new GameObject("Straight").transform;
            straightPreview.SetParent(preview.transform, false);
            if (autoBelt)
            {
                bendPreview = new GameObject("Bend").transform;
                bendPreview.SetParent(preview.transform, false);
            }
            foreach (MeshFilter filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponentInParent<Bottle>() != null) { continue; }
                MeshRenderer sourceRenderer = filter.GetComponent<MeshRenderer>();
                if (sourceRenderer == null || !sourceRenderer.enabled) { continue; }
                GameObject part = new GameObject("Preview mesh");
                part.layer = 2;
                part.transform.SetParent(autoBelt && filter.transform.IsChildOf(belt.CornerModel) ? bendPreview : straightPreview, false);
                part.transform.localPosition = source.InverseTransformPoint(filter.transform.position);
                part.transform.localRotation = Quaternion.Inverse(source.rotation) * filter.transform.rotation;
                part.transform.localScale = DivideScale(filter.transform.lossyScale, source.lossyScale);
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                MeshRenderer renderer = part.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                previewRenderers.Add(renderer);
            }
            preview.transform.localScale = source.localScale;
            preview.SetActive(false);
            changedFrame = Time.frameCount;
            if (tools != null) { tools.SetScannerEquipped(false); tools.RefreshHands(); }
        }
        private static Vector3 DivideScale(Vector3 numerator, Vector3 denominator) => new Vector3(numerator.x / denominator.x, numerator.y / denominator.y, numerator.z / denominator.z);
        private void Update()
        {
            if (!IsPlacing) { return; }
            if (!movement.CanAct) { preview.SetActive(false); return; }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) { CancelPlacement(); return; }
                if (Keyboard.current.rKey.wasPressedThisFrame) { orientation = Quaternion.AngleAxis(90f, Vector3.up) * orientation; }
            }
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) { CancelPlacement(); return; }
            bool hitFloor = Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, buildRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .95f && Mathf.Abs(hit.point.y - floorHeight) < .1f;
            Vector3 position = new Vector3(Mathf.Round(hit.point.x / gridSize) * gridSize, floorHeight, Mathf.Round(hit.point.z / gridSize) * gridSize);
            position = SnapPosition(position, orientation);
            ConveyorShape shape = ResolveBelt(position, orientation, out Quaternion modelRotation);
            if (autoBelt)
            {
                straightPreview.gameObject.SetActive(shape == ConveyorShape.Straight);
                bendPreview.gameObject.SetActive(shape != ConveyorShape.Straight);
                bendPreview.localScale = new Vector3(shape == ConveyorShape.LeftCorner ? -1 : 1, 1, 1);
            }
            preview.transform.SetPositionAndRotation(position, modelRotation);
            preview.SetActive(hitFloor);
            bool valid = hitFloor && CanPlace(position, orientation);
            if (previewWasValid != valid)
            {
                foreach (MeshRenderer renderer in previewRenderers)
                {
                    Material material = valid ? validPreviewMaterial : invalidPreviewMaterial;
                    Material[] materials = new Material[renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount];
                    for (int i = 0; i < materials.Length; i++) { materials[i] = material; }
                    renderer.sharedMaterials = materials;
                }
                previewWasValid = valid;
            }
            Feedback = definition.DisplayName + " / " + (valid ? "ЛКМ · ВСТАНОВИТИ" : "ВКАЖІТЬ ВІЛЬНЕ МІСЦЕ") + " / R · ПОВОРОТ / ПКМ або ESC · СКАСУВАТИ";
            if (valid && Time.frameCount > changedFrame && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { TryConfirmPlacement(position, orientation); }
        }
        public bool CanPlace(Vector3 position, Quaternion rotation)
        {
            if (!IsPlacing) { return false; }
            Vector3 size = Vector3.Scale(definition.PlacementSize, preview.transform.localScale);
            Vector3 center = position + rotation * Vector3.Scale(definition.PlacementCenter, preview.transform.localScale);
            Vector3 halfSize = Vector3.Max(size * .5f - Vector3.one * .025f, Vector3.one * .01f);
            Collider[] overlaps = Physics.OverlapBox(center, halfSize, rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider overlap in overlaps)
            {
                if (movingInstance != null && overlap.transform.IsChildOf(movingInstance.transform)) { continue; }
                // Floor contact is allowed only below the footprint, never through walls or machines.
                if (overlap.bounds.max.y <= floorHeight + .015f) { continue; }
                return false;
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 localCorner = new Vector3(definition.PlacementCenter.x + (i % 2 == 0 ? -1f : 1f) * definition.PlacementSize.x * .46f, 0f,
                    definition.PlacementCenter.z + (i < 2 ? -1f : 1f) * definition.PlacementSize.z * .46f);
                Vector3 corner = position + rotation * Vector3.Scale(localCorner, preview.transform.localScale);
                if (!Physics.Raycast(corner + Vector3.up * .2f, Vector3.down, out RaycastHit support, .4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || support.normal.y < .95f || Mathf.Abs(support.point.y - floorHeight) > .1f) { return false; }
            }
            return true;
        }
        private void CapturePorts(Transform source)
        {
            availableInputs.Clear();
            availableOutputs.Clear();
            localInput = null;
            localOutput = null;
            IConveyorReceiver sourceReceiver = source.GetComponent<IConveyorReceiver>();
            if (sourceReceiver != null)
            {
                localInput = new PlacementPort(source.InverseTransformPoint(sourceReceiver.InputPosition), source.InverseTransformDirection(sourceReceiver.InputDirection));
            }
            if (TryGetOutputPort(source, out PlacementPort output))
            {
                localOutput = new PlacementPort(source.InverseTransformPoint(output.Position), source.InverseTransformDirection(output.Direction));
            }
            // Equipment is stationary outside placement mode, so capture connections once per move or purchase.
            foreach (EquipmentInstance instance in FindObjectsByType<EquipmentInstance>())
            {
                if (instance == movingInstance || instance.transform == source || !instance.isActiveAndEnabled) { continue; }
                IConveyorReceiver receiver = instance.GetComponent<IConveyorReceiver>();
                if (receiver != null) { availableInputs.Add(new PlacementPort(receiver.InputPosition, receiver.InputDirection)); }
                if (TryGetOutputPort(instance.transform, out PlacementPort existingOutput)) { availableOutputs.Add(existingOutput); }
            }
        }
        private static bool TryGetOutputPort(Transform root, out PlacementPort output)
        {
            if (root.TryGetComponent(out ContainerOpeningMachine opener)) { output = new PlacementPort(opener.OutputPosition, opener.OutputDirection); return true; }
            if (root.TryGetComponent(out CodeScanner scanner)) { output = new PlacementPort(scanner.OutputPosition, scanner.OutputDirection); return true; }
            if (root.TryGetComponent(out AutoSupplier supplier)) { output = new PlacementPort(supplier.OutputPosition, supplier.OutputDirection); return true; }
            if (root.TryGetComponent(out BottleHopper hopper)) { output = new PlacementPort(hopper.OutputPosition, hopper.OutputDirection); return true; }
            if (root.TryGetComponent(out ConveyorSegment conveyor)) { output = new PlacementPort(conveyor.OutputPosition, conveyor.OutputDirection); return true; }
            output = default;
            return false;
        }
        // R selects the exit. An upstream port on either side supplies the bend entrance.
        private ConveyorShape ResolveBelt(Vector3 center, Quaternion exitRotation, out Quaternion modelRotation)
        {
            modelRotation = exitRotation;
            if (!autoBelt) return ConveyorShape.Straight;
            Vector3 exit = exitRotation * Vector3.forward;
            Vector3 incoming = Vector3.zero;
            foreach (var port in availableOutputs)
            {
                Vector3 expected = port.Position + port.Direction * .5f - Vector3.up * 1.1f;
                if ((expected - center).sqrMagnitude > .0144f) continue;
                float alignment = Vector3.Dot(port.Direction, exit);
                if (alignment > .98f) return ConveyorShape.Straight;
                if (Mathf.Abs(alignment) < .02f) incoming = port.Direction;
            }
            if (incoming == Vector3.zero) return ConveyorShape.Straight;
            modelRotation = Quaternion.LookRotation(incoming);
            return Vector3.Cross(incoming, exit).y > 0 ? ConveyorShape.RightCorner : ConveyorShape.LeftCorner;
        }
        public Vector3 SnapPosition(Vector3 candidate, Quaternion rotation)
        {
            if (!IsPlacing || preview == null || portSnapDistance <= 0f) { return candidate; }
            Vector3 snapped = candidate;
            float nearestSquaredDistance = portSnapDistance * portSnapDistance + .00001f;
            SnapPort(localInput, availableOutputs, candidate, rotation, ref snapped, ref nearestSquaredDistance);
            SnapPort(localOutput, availableInputs, candidate, rotation, ref snapped, ref nearestSquaredDistance);
            if (autoBelt)
            {
                foreach (var port in availableOutputs)
                {
                    if (Mathf.Abs(Vector3.Dot(port.Direction, rotation * Vector3.forward)) > .02f) continue;
                    Vector3 center = port.Position + port.Direction * .5f - Vector3.up * 1.1f;
                    float distance = (center - candidate).sqrMagnitude;
                    if (distance >= nearestSquaredDistance || Mathf.Abs(center.y - candidate.y) > .01f) continue;
                    nearestSquaredDistance = distance;
                    snapped = center;
                }
            }
            return snapped;
        }
        private void SnapPort(PlacementPort? localPort, List<PlacementPort> destinations, Vector3 candidate, Quaternion rotation,
            ref Vector3 snapped, ref float nearestSquaredDistance)
        {
            if (!localPort.HasValue) { return; }
            Vector3 position = candidate + rotation * Vector3.Scale(localPort.Value.Position, preview.transform.localScale);
            Vector3 direction = rotation * localPort.Value.Direction;
            foreach (PlacementPort destination in destinations)
            {
                if (Vector3.Dot(direction.normalized, destination.Direction.normalized) < .98f) { continue; }
                Vector3 offset = destination.Position - position;
                if (Mathf.Abs(offset.y) > .01f || offset.sqrMagnitude >= nearestSquaredDistance) { continue; }
                nearestSquaredDistance = offset.sqrMagnitude;
                snapped = candidate + new Vector3(offset.x, 0f, offset.z);
            }
        }
        public bool TryConfirmPlacement(Vector3 position, Quaternion rotation)
        {
            if (!CanPlace(position, rotation)) { return false; }
            orientation = rotation;
            ConfirmPlacement(position);
            return true;
        }
        private void ConfirmPlacement(Vector3 position)
        {
            var shape = ResolveBelt(position, orientation, out Quaternion modelRotation);
            if (movingInstance != null)
            {
                movingInstance.transform.SetPositionAndRotation(position, modelRotation);
                if (autoBelt) movingInstance.GetComponent<ConveyorSegment>().SetShape(shape);
                movingInstance.gameObject.SetActive(true);
            }
            else
            {
                if (shop == null || shop.GetPendingCount(definition) <= 0) { CancelPlacement(); return; }
                GameObject staging = new GameObject("Equipment staging");
                staging.SetActive(false);
                GameObject created = Instantiate(definition.Prefab, position, modelRotation, staging.transform);
                if (autoBelt) created.GetComponent<ConveyorSegment>().SetShape(shape);
                EquipmentInstance instance = created.GetComponent<EquipmentInstance>();
                if (instance == null) { instance = created.AddComponent<EquipmentInstance>(); }
                instance.Configure(definition, this);
                OnPlaced?.Invoke(instance);
                shop.ConsumePending(definition);
                created.transform.SetParent(equipmentRoot, true);
                created.SetActive(true);
                Destroy(staging);
                if (shop.GetPendingCount(definition) > 0)
                {
                    CapturePorts(definition.Prefab.transform);
                    changedFrame = Time.frameCount;
                    return;
                }
            }
            FinishPlacement();
        }
        internal EquipmentInstance RestoreEquipment(EquipmentDefinition savedDefinition, MachineSnapshot state)
        {
            var staging = new GameObject("Equipment staging");
            staging.SetActive(false);
            GameObject created = Instantiate(savedDefinition.Prefab, state.position, state.rotation, staging.transform);
            if (created.TryGetComponent(out ConveyorSegment belt)) belt.SetShape(state.shape);
            if (!created.TryGetComponent(out EquipmentInstance instance))
                instance = created.AddComponent<EquipmentInstance>();
            instance.Configure(savedDefinition, this);
            instance.RestoreId(state.id);
            OnPlaced?.Invoke(instance);
            instance.SetOperational(state.operational);
            created.transform.SetParent(equipmentRoot, true);
            created.SetActive(true);
            Destroy(staging);
            return instance;
        }

        private void FinishPlacement()
        {
            if (preview != null) { Destroy(preview); }
            previewRenderers.Clear();
            availableInputs.Clear();
            availableOutputs.Clear();
            localInput = null;
            localOutput = null;
            definition = null;
            movingInstance = null;
            shop = null;
            Feedback = string.Empty;
            if (tools != null) { tools.RefreshHands(); }
        }
        private void OnDisable() { CancelPlacement(); }
    }
}
