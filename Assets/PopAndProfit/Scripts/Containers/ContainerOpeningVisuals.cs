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
        private AudioSource twist;
        private float twistDuration;

        private void Awake()
        {
            if (cap != null)
            {
                restPosition = cap.localPosition;
                restRotation = cap.localRotation;
            }
            inventory = FindAnyObjectByType<PlayerInventory>();
        }

        private void OnEnable()
        {
            container.OnOpened += FinishOpening;
            if (inventory != null)
            {
                inventory.OnOpeningProgressChanged += UpdateHeldProgress;
            }
        }

        private void OnDisable()
        {
            StopTwist();
            container.OnOpened -= FinishOpening;
            if (inventory != null)
            {
                inventory.OnOpeningProgressChanged -= UpdateHeldProgress;
            }
        }

        private void UpdateHeldProgress(Bottle bottle, float progress)
        {
            if (bottle == container)
            {
                SetProgress(progress, inventory.OpeningDuration, false);
            }
        }

        public void SetProgress(float progress, float duration, bool automatic)
        {
            if (cap == null || container.IsOpened) return;
            if (container.ContainerType != ContainerType.Bottle)
            {
                if (automatic) return;
                float lift = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.45f, 1f, progress));
                float angle = container.ContainerType == ContainerType.TinCan ? 42f : 14f;
                cap.localRotation = restRotation * Quaternion.Euler(angle * lift, 0, 0);
                cap.localPosition = restPosition + Vector3.up * (.014f * lift);
                return;
            }
            SetCapTwist(progress);
            if (progress <= 0f || progress >= 1f) StopTwist();
            else if (!twist) twist = ContainerOpeningAudio.Twist(container, automatic, duration, progress);
            else if (!Mathf.Approximately(duration, twistDuration)) ContainerOpeningAudio.SyncTwist(twist, duration, progress);
            twistDuration = duration;
        }

        private void StopTwist()
        {
            if (!twist) return;
            twist.Stop();
            Destroy(twist.gameObject);
            twist = null;
        }

        private void SetCapTwist(float progress)
        {
            cap.localRotation = restRotation * Quaternion.Euler(0f, progress * capTwistDegrees, 0f);
            cap.localPosition = restPosition + Vector3.up * (capLiftDistance * progress);
        }

        private void FinishOpening()
        {
            if (cap == null)
            {
                return;
            }
            StopTwist();
            bool isCan = container.ContainerType == ContainerType.TinCan;
            if (container.RetainsCap)
            {
                cap.localPosition = new Vector3(0f, .045f, -.25f);
                cap.localRotation = restRotation * Quaternion.Euler(180f, 0f, 0f);
                cap.GetComponent<Collider>().enabled = false;
                cap.GetComponent<Rigidbody>().isKinematic = true;
                cap.GetComponent<BottleCap>().FollowBottle(container);
                return;
            }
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
