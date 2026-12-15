using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField] private Transform hand;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private int capacity = 2;
        [SerializeField] private float openingDuration = 2f;
        private readonly List<Bottle> bottles = new List<Bottle>();
        private int activeIndex;
        private float openingElapsed;
        private bool isOpening;
        private BottleCap heldCap;
        public event Action OnBottleOpened;
        public event Action<Bottle, float> OnOpeningProgressChanged;
        private Bottle SelectedBottle => bottles.Count == 0 ? null : bottles[activeIndex];
        public Bottle ActiveBottle => heldCap == null ? SelectedBottle : null;
        public BottleCap HeldCap => heldCap;
        public int Count => bottles.Count + (heldCap != null ? 1 : 0);
        public int Capacity => capacity;
        public float OpeningDuration => openingDuration;
        public float OpeningProgress => isOpening ? openingElapsed / openingDuration : 0f;
        public string LastInspectedCode { get; private set; } = string.Empty;
        public string Feedback { get; private set; } = "Take a bottle from the counter. Open it, then inspect its cap.";
        public bool TryPickUp(Bottle bottle)
        {
            if (bottle == null || bottles.Contains(bottle) || isOpening)
            {
                return false;
            }
            if (heldCap != null)
            {
                Feedback = "Drop the held cap [G] before collecting a container.";
                return false;
            }
            if (Count >= capacity)
            {
                Feedback = "Hands full. Drop [G] or recycle an empty container.";
                return false;
            }
            if (ActiveBottle != null)
            {
                ActiveBottle.gameObject.SetActive(false);
            }
            bottles.Add(bottle);
            activeIndex = bottles.Count - 1;
            bottle.Hold(hand);
            RefreshHeldItemVisibility();
            Feedback = bottle.IsOpened ? $"Empty {bottle.DisplayName} collected. Take it to the recycling bin." : (bottle.ContainerType == ContainerType.TinCan ? "Sealed can held. Click LMB to pop the tab." : "Sealed bottle held. Hold LMB to twist off the cap.");
            return true;
        }
        public bool TryPickUpCap(BottleCap cap)
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput || isOpening || cap == null || !cap.CanPickUp)
            {
                return false;
            }
            return TakeCapInHand(cap);
        }
        internal bool TryCollectDockedCap(BottleCap cap)
        {
            return cap != null && !isOpening && (tools == null || !tools.BlocksContainerInput) && TakeCapInHand(cap);
        }
        private bool TakeCapInHand(BottleCap cap)
        {
            if (heldCap != null || Count >= capacity)
            {
                Feedback = "Hands full. Drop an item [G] to pick up this cap.";
                return false;
            }
            heldCap = cap;
            cap.Hold(hand, viewCamera.transform.rotation);
            RefreshHeldItemVisibility();
            if (cap.IsRevealed)
            {
                InspectCap(cap.ReadableCode);
            }
            return true;
        }
        internal BottleCap RemoveHeldCap()
        {
            if (tools != null && tools.BlocksContainerInput)
            {
                return null;
            }
            BottleCap removedCap = heldCap;
            heldCap = null;
            RefreshHeldItemVisibility();
            return removedCap;
        }
        public void RefreshHeldItemVisibility()
        {
            bool showHeldItem = tools == null || !tools.OccupiesHands;
            if (SelectedBottle != null)
            {
                SelectedBottle.gameObject.SetActive(showHeldItem && heldCap == null);
            }
            if (heldCap != null)
            {
                heldCap.gameObject.SetActive(showHeldItem);
            }
        }
        public void InspectCap(string code)
        {
            LastInspectedCode = code;
            Feedback = "CAP CODE: " + code + "  |  Enter this at the terminal.";
        }
        public bool BeginOpening()
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput || isOpening || ActiveBottle == null || ActiveBottle.IsOpened)
            {
                return false;
            }
            if (ActiveBottle.ContainerType == ContainerType.TinCan)
            {
                bool opened = ActiveBottle.Open();
                if (opened)
                {
                    OnBottleOpened?.Invoke();
                }
                return opened;
            }
            isOpening = true;
            openingElapsed = 0f;
            OnOpeningProgressChanged?.Invoke(ActiveBottle, 0f);
            return true;
        }
        public void CancelOpening()
        {
            if (!isOpening)
            {
                return;
            }
            isOpening = false;
            openingElapsed = 0f;
            OnOpeningProgressChanged?.Invoke(ActiveBottle, 0f);
        }
        public bool DropActive()
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput || isOpening)
            {
                return false;
            }
            Vector3 dropPosition = viewCamera.transform.position + viewCamera.transform.forward * .65f;
            if (heldCap != null)
            {
                BottleCap droppedCap = RemoveHeldCap();
                droppedCap.Drop(dropPosition);
                Feedback = "Cap dropped. Use E to pick it up again.";
                return true;
            }
            if (ActiveBottle == null)
            {
                return false;
            }
            Bottle droppedBottle = RemoveActive();
            droppedBottle.Drop(dropPosition);
            Feedback = "Container dropped. Use E to pick it up again.";
            return true;
        }
        public Bottle RemoveActive()
        {
            Bottle removedBottle = ActiveBottle;
            if (removedBottle == null)
            {
                return null;
            }
            CancelOpening();
            bottles.RemoveAt(activeIndex);
            activeIndex = 0;
            RefreshHeldItemVisibility();
            Feedback = ActiveBottle == null ? "Hands empty. Press E to interact with stock or a station." :
                ActiveBottle.IsOpened ? "Empty container held. Scan its code or recycle it." :
                ActiveBottle.ContainerType == ContainerType.TinCan ? "Sealed can held. Click LMB to pop the tab." :
                "Sealed bottle held. Hold LMB to twist off the cap.";
            return removedBottle;
        }
        public Bottle RemoveFirstUnopened()
        {
            if (isOpening || heldCap != null) { return null; }
            for (int i = 0; i < bottles.Count; i++)
            {
                if (bottles[i].IsOpened) { continue; }
                if (ActiveBottle != null) { ActiveBottle.gameObject.SetActive(false); }
                activeIndex = i;
                return RemoveActive();
            }
            return null;
        }
        public void SetCapacity(int value)
        {
            capacity = Mathf.Max(1, value);
        }
        public void SetOpeningDuration(float duration)
        {
            openingDuration = Mathf.Max(.15f, duration);
        }
        private void Cycle()
        {
            if (isOpening || heldCap != null || bottles.Count < 2)
            {
                return;
            }
            ActiveBottle.gameObject.SetActive(false);
            activeIndex = (activeIndex + 1) % bottles.Count;
            ActiveBottle.gameObject.SetActive(true);
        }
        private void Update()
        {
            if (!movement.CanAct || tools != null && tools.BlocksContainerInput)
            {
                CancelOpening();
                return;
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.gKey.wasPressedThisFrame)
                {
                    DropActive();
                }
                if (Keyboard.current.tabKey.wasPressedThisFrame)
                {
                    Cycle();
                }
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                BeginOpening();
            }
            if (!isOpening)
            {
                return;
            }
            if (Mouse.current == null || !Mouse.current.leftButton.isPressed)
            {
                CancelOpening();
                return;
            }
            openingElapsed += Time.deltaTime;
            OnOpeningProgressChanged?.Invoke(ActiveBottle, Mathf.Clamp01(OpeningProgress));
            if (openingElapsed < openingDuration)
            {
                return;
            }
            isOpening = false;
            if (ActiveBottle != null && ActiveBottle.Open())
            {
                OnBottleOpened?.Invoke();
            }
        }
        private void OnDisable()
        {
            CancelOpening();
        }
    }
}



