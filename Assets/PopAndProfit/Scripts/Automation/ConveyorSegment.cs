using UnityEngine;

namespace PopAndProfit
{
    public enum ConveyorShape { Straight, RightCorner, LeftCorner }
    public sealed class ConveyorSegment : MonoBehaviour, IConveyorReceiver
    {
        [SerializeField] private ConveyorShape shape;
        [SerializeField, Min(.25f)] private float length = 1f;
        [SerializeField, Min(.1f)] private float speed = .6f;
        [SerializeField] private float surfaceHeight = 1.1f;
        private Bottle container;
        private float progress;
        public bool IsOccupied => container != null;
        public Bottle Container => container;
        public ConveyorShape Shape => shape;
        public Vector3 InputPosition => transform.TransformPoint(new Vector3(0f, surfaceHeight, -length * .5f));
        public Vector3 InputDirection => transform.forward;
        private Vector3 LocalExit => shape == ConveyorShape.Straight ? Vector3.forward * (length * .5f) :
            (shape == ConveyorShape.RightCorner ? Vector3.right : Vector3.left) * (length * .5f);
        public Vector3 OutputPosition => transform.TransformPoint(LocalExit + Vector3.up * surfaceHeight);
        public Vector3 OutputDirection => shape == ConveyorShape.Straight ? transform.forward : shape == ConveyorShape.RightCorner ? transform.right : -transform.right;
        public void Configure(ConveyorShape conveyorShape, float segmentLength, float conveyorSpeed, float height)
        {
            shape = conveyorShape; length = segmentLength; speed = conveyorSpeed; surfaceHeight = height;
        }
        public bool TryReceive(Bottle bottle)
        {
            if (container != null || bottle == null || !bottle.IsOpened) { return false; }
            container = bottle;
            progress = 0f;
            container.Dock(transform);
            container.transform.position = InputPosition;
            return true;
        }
        private void OnEnable() { ConveyorConnections.Register(this); }
        private void OnDisable() { ConveyorConnections.Unregister(this); }
        private void Update()
        {
            if (container == null) { return; }
            progress = Mathf.Min(1f, progress + Time.deltaTime * speed / length);
            Vector3 start = new Vector3(0f, surfaceHeight, -length * .5f);
            Vector3 end = LocalExit + Vector3.up * surfaceHeight;
            Vector3 localPosition = shape == ConveyorShape.Straight ? Vector3.Lerp(start, end, progress) :
                Vector3.Lerp(Vector3.Lerp(start, Vector3.up * surfaceHeight, progress), Vector3.Lerp(Vector3.up * surfaceHeight, end, progress), progress);
            container.transform.position = transform.TransformPoint(localPosition);
            if (progress < 1f) { return; }
            IConveyorReceiver next = ConveyorConnections.FindReceiver(OutputPosition, OutputDirection, this);
            // Receiving is atomic: a full or missing destination leaves ownership here.
            if (next != null && next.TryReceive(container)) { container = null; }
        }
    }
}
