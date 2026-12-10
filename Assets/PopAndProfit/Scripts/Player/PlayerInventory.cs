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
        public event Action OnBottleOpened;
        public event Action<Bottle, float> OnOpeningProgressChanged;
        public Bottle ActiveBottle => bottles.Count == 0 ? null : bottles[activeIndex];
        public int Count => bottles.Count;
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
            if (bottles.Count >= capacity)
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
            bottle.gameObject.SetActive(tools == null || !tools.OccupiesHands);
            Feedback = bottle.IsOpened ? $"Empty {bottle.DisplayName} collected. Take it to the recycling bin." : (bottle.ContainerType == ContainerType.TinCan ? "Sealed can held. Click LMB to pop the tab." : "Sealed bottle held. Hold LMB to twist off the cap.");
            return true;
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
            if (tools != null && tools.BlocksContainerInput || isOpening || ActiveBottle == null)
            {
                return false;
            }
            Bottle droppedBottle = RemoveActive();
            droppedBottle.Drop(viewCamera.transform.position + viewCamera.transform.forward * .65f);
            Feedback = "Container dropped. Use E to pick it up again.";
            return true;
        }
        public Bottle RemoveActive()
        {
            CancelOpening();
            Bottle removedBottle = ActiveBottle;
            bottles.RemoveAt(activeIndex);
            activeIndex = 0;
            if (ActiveBottle != null)
            {
                ActiveBottle.gameObject.SetActive(tools == null || !tools.OccupiesHands);
            }
            Feedback = ActiveBottle == null ? "Hands empty. Press E to interact with stock or a station." :
                ActiveBottle.IsOpened ? "Empty container held. Scan its code or recycle it." :
                ActiveBottle.ContainerType == ContainerType.TinCan ? "Sealed can held. Click LMB to pop the tab." :
                "Sealed bottle held. Hold LMB to twist off the cap.";
            return removedBottle;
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
            if (isOpening || bottles.Count < 2)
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



