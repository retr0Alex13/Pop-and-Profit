using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class ContainerOpeningMachine : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private GameEconomy economy;
        [SerializeField] private Transform openingDock;
        [SerializeField] private Transform outputDock;
        [SerializeField, Min(.15f)] private float openingDuration = 3f;
        [SerializeField, Min(.15f)] private float outputTransferDuration = .7f;
        [SerializeField] private TMP_Text display;
        private Bottle container;
        private float elapsed;
        public Bottle Container => container;
        public Vector3 OutputPosition => outputDock.position;
        public Vector3 OutputDirection => outputDock.right;
        public bool IsBusy => container != null && !IsOutputReady;
        public bool IsOutputReady { get; private set; }
        public string Feedback { get; private set; } = "OPENER READY\nE: load one sealed container";
        public string Prompt => IsOutputReady ? "Collect empty or connect conveyors" : IsBusy ? "Machine working" : "Load held sealed container";
        public bool TryCollectOutput()
        {
            if (!IsOutputReady || !inventory.TryPickUp(container)) { return false; }
            ClearOutput();
            return true;
        }
        public void Interact()
        {
            if (IsOutputReady) { TryCollectOutput(); return; }
            if (IsBusy) { return; }
            Bottle held = inventory.ActiveBottle;
            if (held == null || held.IsOpened || inventory.OpeningProgress > 0f)
            {
                SetFeedback("Hold a SEALED container to load"); return;
            }
            container = inventory.RemoveActive();
            container.gameObject.SetActive(true);
            container.Dock(openingDock);
            elapsed = 0f;
            SetFeedback("OPENING...");
        }
        private void Update()
        {
            if (container == null) { return; }
            if (IsOutputReady)
            {
                IConveyorReceiver next = ConveyorConnections.FindReceiver(OutputPosition, OutputDirection);
                if (next != null && next.TryReceive(container)) { ClearOutput(); }
                return;
            }
            elapsed += Time.deltaTime;
            if (!container.IsOpened)
            {
                container.GetComponent<ContainerOpeningVisuals>()?.SetProgress(Mathf.Clamp01(elapsed / openingDuration));
                if (elapsed < openingDuration) { return; }
                if (container.Open()) { economy.RecordMachineOpening(); }
                SetFeedback("MOVING TO OUTPUT...");
            }
            float progress = Mathf.Clamp01((elapsed - openingDuration) / outputTransferDuration);
            container.transform.position = Vector3.Lerp(openingDock.position, outputDock.position, progress);
            if (progress < 1f) { return; }
            IsOutputReady = true;
            SetFeedback("OUTPUT READY / Connect belt\nE: collect manually");
        }
        private void ClearOutput()
        {
            container = null; IsOutputReady = false;
            SetFeedback("OPENER READY\nE: load one sealed container");
        }
        private void Start() { SetFeedback(Feedback); }
        private void SetFeedback(string value)
        {
            Feedback = value;
            if (display != null) { display.text = value; }
        }
    }
}
