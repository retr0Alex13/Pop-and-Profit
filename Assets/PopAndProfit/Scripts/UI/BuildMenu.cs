using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

using static PopAndProfit.SodaUI;
using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    public sealed class BuildMenu : MonoBehaviour
    {
        [SerializeField] private EquipmentShop shop;
        [SerializeField] private EquipmentPlacement placement;
        [SerializeField] private PlayerMovement movement;
        private RectTransform page;
        private TerminalScreen terminal;
        private TerminalAutomationPanel navigation;
        private readonly List<Button> buttons = new List<Button>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();
        private int openedFrame;
        public bool IsOpen => page != null && page.gameObject.activeInHierarchy;

        internal void Layout(RectTransform root, TerminalScreen screen, TerminalAutomationPanel menu)
        {
            page = root;
            terminal = screen;
            navigation = menu;
            const float step = 94;
            var viewport = Surface(page, "Список обладнання",0,5,900,454,Base);
            viewport.GetComponent<SodaHudGraphic>().raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var list = Surface(viewport,"Обладнання",0,0,894,(shop.Definitions.Count+1)*step,Base);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f,1);
            list.anchoredPosition = Vector2.zero;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42;
            for (int i=0;i<shop.Definitions.Count;i++)
            {
                var definition = shop.Definitions[i];
                var row = Surface(list,definition.DisplayName,0,-40-i*step,894,80,Card);
                row.anchorMin = row.anchorMax = new Vector2(.5f,1);
                Left(row,definition.DisplayName,-140,13,580,17,Color.white);
                labels.Add(Left(row,"",-140,-14,580,13,Muted));
                buttons.Add(Action(row,"Розмістити",361,0,135,40,()=>Place(definition),Mint));
            }
            var market = Surface(list,"Магазин",0,-40-shop.Definitions.Count*step,894,80,Card);
            market.anchorMin = market.anchorMax = new Vector2(.5f,1);
            Left(market,"Придбати обладнання", -140,0,580,17,Color.white);
            Action(market,"Магазин",361,0,135,40,()=>navigation.ShowCategory(1));
            shop.OnChanged += Refresh;
            Refresh();
        }

        public void SetOpen(bool open)
        {
            if (page == null || open == IsOpen) return;
            if (!open) { terminal.Close(); return; }
            if (movement.IsBlocked || movement.IsOpening || movement.IsPaused) return;
            placement.CancelPlacement();
            openedFrame = Time.frameCount;
            Refresh();
            terminal.Open();
            navigation.ShowCategory(TerminalAutomationPanel.BuildPage);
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
                (Keyboard.current.bKey.wasPressedThisFrame)) { SetOpen(false); }
        }

        private void Refresh()
        {
            for (int i = 0; i < labels.Count; i++)
            {
                int count = shop.GetPendingCount(shop.Definitions[i]);
                labels[i].text = "В інвентарі · " + count;
                buttons[i].interactable = count > 0;
            }
        }

        private void OnDestroy() { if (shop != null) { shop.OnChanged -= Refresh; } }
    }
}
