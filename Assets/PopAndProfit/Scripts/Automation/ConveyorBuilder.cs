using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    [DefaultExecutionOrder(-100)]
    public sealed class ConveyorBuilder : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private EquipmentShop equipmentShop;
        [SerializeField] private Transform conveyorRoot;
        [SerializeField] private Material frameMaterial;
        [SerializeField] private Material beltMaterial;
        [SerializeField] private Material arrowMaterial;
        [SerializeField] private Material validPreviewMaterial;
        [SerializeField] private Material invalidPreviewMaterial;
        [SerializeField, Min(.5f)] private float gridSize = 1f;
        [SerializeField, Min(.1f)] private float conveyorSpeed = .6f;
        [SerializeField] private float surfaceHeight = 1.1f;
        [SerializeField] private float floorHeight;
        [SerializeField, Min(1f)] private float buildRange = 5.5f;
        private GameObject preview;
        private MeshRenderer[] previewRenderers;
        private ConveyorShape selectedShape;
        private int rotation;
        private int changedFrame;
        private string actionFeedback;
        private float feedbackUntil;
        public bool IsBuilding { get; private set; }
        public string Feedback { get; private set; } = string.Empty;
        public void SetBuilding(bool building)
        {
            if (building && equipmentShop != null)
            {
                equipmentShop.ResumePlacement(EquipmentKind.Conveyor);
                building = false;
            }
            IsBuilding = building;
            changedFrame = Time.frameCount;
            if (!building && preview != null) { preview.SetActive(false); }
        }
        public bool CanPlace(Vector3 position, Quaternion orientation)
        {
            Vector3 center = position + Vector3.up * (surfaceHeight * .5f + .025f);
            Vector3 halfSize = new Vector3(gridSize * .48f, surfaceHeight * .5f, gridSize * .48f);
            // The player uses Ignore Raycast, but construction must still keep their space clear.
            if (new Bounds(center, halfSize * 2f).Intersects(movement.GetComponent<CharacterController>().bounds))
            {
                return false;
            }
            if (Physics.OverlapBox(center, halfSize, orientation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Length > 0)
            {
                return false;
            }
            // Ground must exist under every corner, including near ledges and walls.
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = orientation * new Vector3((i % 2 == 0 ? -1f : 1f) * gridSize * .45f, 0f, (i < 2 ? -1f : 1f) * gridSize * .45f);
                if (!Physics.Raycast(position + corner + Vector3.up * .2f, Vector3.down, out RaycastHit hit, .4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .95f || Mathf.Abs(hit.point.y - floorHeight) > .1f)
                {
                    return false;
                }
            }
            return true;
        }
        public ConveyorSegment TryPlace(Vector3 position, Quaternion orientation, ConveyorShape shape)
        {
            if (equipmentShop != null) { ShowFeedback("Purchase and place conveyors through the Automation shop."); return null; }
            if (!CanPlace(position, orientation)) { ShowFeedback("BLOCKED / Clear this floor cell"); return null; }
            GameObject root = CreateVisual(shape, false);
            root.transform.SetParent(conveyorRoot, false);
            root.transform.SetPositionAndRotation(position, orientation);
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, surfaceHeight * .5f, 0f);
            collider.size = new Vector3(gridSize * .98f, surfaceHeight, gridSize * .98f);
            ConveyorSegment segment = root.AddComponent<ConveyorSegment>();
            segment.Configure(shape, gridSize, conveyorSpeed, surfaceHeight);
            if (!root.TryGetComponent<MachineAudio>(out _)) root.AddComponent<MachineAudio>();
            ShowFeedback("CONVEYOR PLACED / Arrows show flow");
            return segment;
        }
        public bool TryRemove(ConveyorSegment segment)
        {
            if (equipmentShop != null) { ShowFeedback("Use the machine Move action to reposition purchased conveyors."); return false; }
            if (segment == null) { return false; }
            if (segment.IsOccupied) { ShowFeedback("IN USE / Collect downstream output before removing"); return false; }
            segment.gameObject.SetActive(false);
            Destroy(segment.gameObject);
            ShowFeedback("EMPTY CONVEYOR REMOVED");
            return true;
        }
        private void Update()
        {
            if (!IsBuilding) { return; }
            if (!movement.CanAct) { if (preview != null) { preview.SetActive(false); } return; }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.bKey.wasPressedThisFrame && Time.frameCount > changedFrame)
                {
                    SetBuilding(false); tools.RefreshHands(); return;
                }
                if (Keyboard.current.rKey.wasPressedThisFrame) { rotation = (rotation + 1) % 4; }
                if (Keyboard.current.cKey.wasPressedThisFrame)
                {
                    selectedShape = (ConveyorShape)(((int)selectedShape + 1) % 3);
                    if (preview != null) { Destroy(preview); preview = null; }
                }
            }
            if (preview == null)
            {
                preview = CreateVisual(selectedShape, true);
                previewRenderers = preview.GetComponentsInChildren<MeshRenderer>();
            }
            bool hitFloor = Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit hit, buildRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > .95f && Mathf.Abs(hit.point.y - floorHeight) < .1f;
            Vector3 position = new Vector3(Mathf.Round(hit.point.x / gridSize) * gridSize, floorHeight, Mathf.Round(hit.point.z / gridSize) * gridSize);
            Quaternion orientation = Quaternion.Euler(0f, rotation * 90f, 0f);
            bool valid = hitFloor && CanPlace(position, orientation);
            preview.SetActive(hitFloor);
            preview.transform.SetPositionAndRotation(position, orientation);
            foreach (MeshRenderer renderer in previewRenderers) { renderer.sharedMaterial = valid ? validPreviewMaterial : invalidPreviewMaterial; }
            string shapeName = selectedShape == ConveyorShape.Straight ? "STRAIGHT" : selectedShape == ConveyorShape.RightCorner ? "RIGHT CORNER" : "LEFT CORNER";
            Feedback = "BUILD / " + shapeName + " / " + (valid ? "LMB PLACE" : "AIM AT CLEAR FLOOR") + " / R ROTATE / C SHAPE / RMB REMOVE EMPTY / B or ESC EXIT";
            if (Time.time < feedbackUntil) { Feedback = actionFeedback + "\n" + Feedback; }
            if (Time.frameCount <= changedFrame || Mouse.current == null) { return; }
            if (Mouse.current.leftButton.wasPressedThisFrame && valid) { TryPlace(position, orientation, selectedShape); }
            if (Mouse.current.rightButton.wasPressedThisFrame && Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out RaycastHit removeHit, buildRange))
            {
                TryRemove(removeHit.collider.GetComponentInParent<ConveyorSegment>());
            }
        }
        private void ShowFeedback(string message)
        {
            actionFeedback = message;
            feedbackUntil = Time.time + 2.5f;
            Feedback = message;
        }
        private GameObject CreateVisual(ConveyorShape shape, bool ghost)
        {
            var root = new GameObject(ghost ? "ConveyorPreview" : "PlacedConveyor_" + shape);
            Part(root.transform, "Frame", new Vector3(0f, surfaceHeight - .1f, 0f), new Vector3(gridSize * .96f, .13f, gridSize * .96f), frameMaterial);
            Part(root.transform, "Belt", new Vector3(0f, surfaceHeight - .025f, 0f), new Vector3(gridSize * .78f, .035f, gridSize * .98f), beltMaterial);
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = new Vector3((i % 2 == 0 ? -1f : 1f) * gridSize * .36f, (surfaceHeight - .15f) * .5f, (i < 2 ? -1f : 1f) * gridSize * .36f);
                Part(root.transform, "Leg", corner, new Vector3(.06f, surfaceHeight - .15f, .06f), frameMaterial);
            }
            Arrow(root.transform, new Vector3(0f, surfaceHeight + .004f, -.24f * gridSize), 0f);
            Arrow(root.transform, shape == ConveyorShape.Straight ? new Vector3(0f, surfaceHeight + .004f, .23f * gridSize) : new Vector3((shape == ConveyorShape.RightCorner ? .24f : -.24f) * gridSize, surfaceHeight + .004f, 0f),
                shape == ConveyorShape.Straight ? 0f : shape == ConveyorShape.RightCorner ? 90f : -90f);
            return root;
        }
        private void Arrow(Transform parent, Vector3 position, float yaw)
        {
            Transform root = new GameObject("FlowArrow").transform;
            root.SetParent(parent, false); root.localPosition = position; root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Part(root, "Shaft", Vector3.zero, new Vector3(.035f, .01f, .18f), arrowMaterial);
            Transform left = Part(root, "ArrowHead", new Vector3(-.04f, 0f, .07f), new Vector3(.035f, .01f, .11f), arrowMaterial);
            left.localRotation = Quaternion.Euler(0f, -45f, 0f);
            Transform right = Part(root, "ArrowHead", new Vector3(.04f, 0f, .07f), new Vector3(.035f, .01f, .11f), arrowMaterial);
            right.localRotation = Quaternion.Euler(0f, 45f, 0f);
        }
        private static Transform Part(Transform parent, string label, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label; part.transform.SetParent(parent, false); part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = part.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            return part.transform;
        }
        private void OnDestroy() { if (preview != null) { Destroy(preview); } }
    }
}
