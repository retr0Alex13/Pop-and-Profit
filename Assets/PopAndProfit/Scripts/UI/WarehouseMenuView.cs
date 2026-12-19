using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using static PopAndProfit.SodaHudGraphic;
using static PopAndProfit.SodaUI;

namespace PopAndProfit
{
    internal sealed class WarehouseMenuView
    {
        private const int CARD_WIDTH = 680;
        private const int CARD_HEIGHT = 576;
        private static readonly Color Backdrop = new Color32(9, 18, 31, 246);
        private readonly GameObject canvasRoot;
        private readonly RectTransform backdrop;
        private readonly List<Button> controls = new List<Button>();
        private RectTransform card;
        private TMP_Text status;
        private float nextRow;
        private string observedError;
        private bool selectInitialControl;

        internal WarehouseMenuView(Transform parent)
        {
            canvasRoot = new GameObject("Warehouse Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(parent, false);
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var background = Plate(canvasRoot.transform, "Menu background", 0, 0, 0, 0, Backdrop, 0);
            background.raycastTarget = true;
            backdrop = background.rectTransform;
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        }

        internal void Begin(string title, string subtitle = "SodaOS")
        {
            ClearSelection();
            controls.Clear();
            selectInitialControl = true;
            if (card != null)
            {
                card.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(card.gameObject);
            }

            canvasRoot.SetActive(true);
            observedError = null;
            card = Surface(backdrop, title, 0, 0, CARD_WIDTH, CARD_HEIGHT, Base, 20);
            Left(card, subtitle, 0, 239, 584, 17, Amber);
            Left(card, title, 0, 187, 584, 40, Color.white, 62);
            Surface(card, "Divider", 0, 138, 584, 1, Soft, 0);
            status = Left(card, "", 0, -248, 584, 16, Muted, 42);
            nextRow = 102f;
        }

        internal void Hide()
        {
            ClearSelection();
            selectInitialControl = false;
            canvasRoot.SetActive(false);
        }

        internal void Paragraph(string text)
        {
            Label(card, text, 0, 32, 584, 176, 21, Muted, TextAlignmentOptions.TopLeft);
            nextRow = -100;
        }

        internal Button MenuButton(string label, UnityAction click, Color? tint = null)
        {
            var button = SodaUI.Action(card, label, 0, nextRow, 584, 44, click, tint);
            controls.Add(button);
            var caption = button.GetComponentInChildren<TMP_Text>();
            caption.fontSize = caption.fontSizeMax = 18;
            nextRow -= 55;
            return button;
        }

        internal void Setting(string label, Func<string> value, UnityAction next, UnityAction previous = null)
        {
            var row = Surface(card, label, 0, nextRow, 584, 56, Card, 10);
            Left(row, label, -144, 0, 252, 18, Color.white);
            var currentValue = Label(row, value(), 108, 0, 138, 38, 17, Muted);
            void RefreshValue(UnityAction change)
            {
                change();
                currentValue.text = value();
            }
            if (previous != null)
            {
                controls.Add(SodaUI.Action(row, "−", 19, 0, 46, 38, () => RefreshValue(previous)));
                controls.Add(SodaUI.Action(row, "+", 242, 0, 46, 38, () => RefreshValue(next)));
            }
            else
            {
                controls.Add(SodaUI.Action(row, "Змінити", 226, 0, 86, 38, () => RefreshValue(next)));
            }
            nextRow -= 72;
        }

        internal void Ending(WarehouseEndingResults ending, string prize)
        {
            Left(card, prize, 0, 91, 584, 39, Mint, 54);
            Left(card, "Переможний код · " + ending.winningCode, 0, 43, 584, 21, Color.white);
            TimeSpan duration = TimeSpan.FromSeconds(ending.activeSeconds);
            string elapsed = $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
            Left(card, $"Активний час · {elapsed}", -149, -13, 286, 17, Muted);
            Left(card, $"Відкрито напоїв · {ending.opened:N0}", -149, -40, 286, 17, Muted);
            Left(card, $"Перевірено кодів · {ending.checkedCodes:N0}", -149, -67, 286, 17, Muted);
            Left(card, $"Розміщено обладнання · {ending.machineCount:N0}", -149, -94, 286, 17, Muted);
            Left(card, $"Етапи · {ending.milestonesCompleted:N0} / {ending.milestoneCount:N0}", 149, -13, 286, 17, Muted);
            Left(card, $"Відкрито за 60 с · {ending.recentOpenings:N0}", 149, -40, 286, 17, Muted);
            Left(card, $"Перевірено за 60 с · {ending.recentChecked:N0}", 149, -67, 286, 17, Muted);
            Left(card, $"Рекорд відкриттів за 60 с · {ending.peakOpenings:N0}", 149, -94, 286, 17, Muted);
            nextRow = -136;
        }

        internal void SetStatus(string text, Color color)
        {
            status.text = text ?? string.Empty;
            status.color = color;
        }

        internal void ObserveSaveError(string error)
        {
            if (!string.IsNullOrEmpty(error) && error != observedError)
            {
                SetStatus(error, Amber);
            }
            observedError = error;
        }

        internal void SelectInitialControl()
        {
            if (!selectInitialControl || EventSystem.current == null)
            {
                return;
            }

            selectInitialControl = false;
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                return;
            }

            foreach (Button control in controls)
            {
                if (control.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(control.gameObject);
                    return;
                }
            }
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }
}
