using UnityEngine;

namespace PopAndProfit
{
    public sealed class ContainerOpeningVisuals : MonoBehaviour
    {
        [SerializeField] private Bottle container;
        [SerializeField] private Transform cap;
        [SerializeField] private float capTwistDegrees = 540f;
        [SerializeField] private float capLiftDistance = .065f;
        [SerializeField] private float capEjectionSpeed = .45f;
        [SerializeField] private float canTabEjectionSpeed = 1.2f;
        [SerializeField] private float canTabClearance = .16f;
        [SerializeField] private float upwardEjectionSpeed = .55f;
        private Vector3 restPosition;
        private Quaternion restRotation;
        private PlayerInventory inventory;

        private void Awake()
        {
            restPosition = cap.localPosition;
            restRotation = cap.localRotation;
            inventory = FindFirstObjectByType<PlayerInventory>();
        }

        private void OnEnable()
        {
            container.OnOpened += Detach;
            if (inventory != null)
            {
                inventory.OnOpeningProgressChanged += UpdateHeldProgress;
            }
        }

        private void OnDisable()
        {
            container.OnOpened -= Detach;
            if (inventory != null)
            {
                inventory.OnOpeningProgressChanged -= UpdateHeldProgress;
            }
        }

        private void UpdateHeldProgress(Bottle bottle, float progress)
        {
            if (bottle == container)
            {
                SetProgress(progress);
            }
        }

        public void SetProgress(float progress)
        {
            if (container.IsOpened || container.ContainerType == ContainerType.TinCan)
            {
                return;
            }
            cap.localRotation = restRotation * Quaternion.Euler(0f, progress * capTwistDegrees, 0f);
            cap.localPosition = restPosition + Vector3.up * (capLiftDistance * progress);
        }

        private void Detach()
        {
            bool isCan = container.ContainerType == ContainerType.TinCan;
            cap.SetParent(null, true);
            if (isCan)
            {
                cap.position += container.transform.right * canTabClearance;
            }
            cap.GetComponent<Collider>().enabled = true;
            Rigidbody body = cap.GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.linearVelocity = container.transform.right * (isCan ? canTabEjectionSpeed : capEjectionSpeed) + Vector3.up * upwardEjectionSpeed;
            body.angularVelocity = new Vector3(2f, 3f, 1f);
        }
    }
}
