using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace PopAndProfit
{
    public sealed class BuildMenu : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRoot;
        [SerializeField] private EquipmentShop shop;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private PlayerMovement movement;
        private GameObject panel;
        private readonly List<Button> buttons = new List<Button>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();
        private int openedFrame;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void Start()
        {
            panel = PrototypePanelLayout.Panel(canvasRoot, "Build inventory", new Vector2(760, 530)).gameObject;
            PrototypePanelLayout.Text(panel.transform, "BUILD INVENTORY", new Vector2(0, 220), new Vector2(680, 40), 28);
            PrototypePanelLayout.Text(panel.transform, "Select an owned structure. Buy more at the terminal.", new Vector2(0, 178), new Vector2(680, 30), 18);
            for (int i = 0; i < shop.Definitions.Count; i++)
            {
                EquipmentDefinition definition = shop.Definitions[i];
                float vertical = 125 - i * 49;
                labels.Add(PrototypePanelLayout.Text(panel.transform, "", new Vector2(-100, vertical), new Vector2(450, 45), 20));
                buttons.Add(PrototypePanelLayout.Button(panel.transform, "Place 1", new Vector2(250, vertical), new Vector2(150, 44), () => Place(definition)));
            }
            PrototypePanelLayout.Button(panel.transform, "Close / B / Escape", new Vector2(0, -220), new Vector2(300, 42), () => SetOpen(false));
            panel.SetActive(false);
            shop.OnChanged += Refresh;
        }

        public void SetOpen(bool open)
        {
            if (panel == null || open == IsOpen || open && movement.IsBlocked) { return; }
            if (open) { placement.CancelPlacement(); openedFrame = Time.frameCount; Refresh(); panel.transform.SetAsLastSibling(); }
            panel.SetActive(open);
            movement.SetBlocked(open);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        public bool Place(EquipmentDefinition definition)
        {
            if (!IsOpen || shop.GetPendingCount(definition) <= 0) { return false; }
            SetOpen(false);
            return shop.ResumePlacement(definition);
        }

        private void Update()
        {
            if (IsOpen && Time.frameCount > openedFrame && Keyboard.current != null &&
                (Keyboard.current.bKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)) { SetOpen(false); }
        }

        private void Refresh()
        {
            for (int i = 0; i < labels.Count; i++)
            {
                int count = shop.GetPendingCount(shop.Definitions[i]);
                labels[i].text = shop.Definitions[i].DisplayName + "  /  Owned: " + count;
                buttons[i].interactable = count > 0;
            }
        }

        private void OnDestroy() { if (shop != null) { shop.OnChanged -= Refresh; } }
    }
}
