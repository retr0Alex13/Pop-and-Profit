using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

using static PopAndProfit.SodaHudGraphic;

namespace PopAndProfit
{
    internal static class SodaUI
    {
        internal static readonly Color Card = new Color32(32,51,75,255);
        internal static readonly Color Base = new Color32(20,35,57,255);
        internal static readonly Color Rail = new Color32(16,30,49,255);
        internal static readonly Color Soft = new Color32(49,68,91,255);

        internal static RectTransform Surface(Transform parent, string title, float x, float y, float w, float h, Color tint, float radius = 14)
            => Plate(parent, title, x, y, w, h, tint, radius).rectTransform;

        internal static TMP_Text Left(Transform parent, string text, float x, float y, float width, int size, Color tint, float height = 32)
            => Label(parent, text, x, y, width, height, size, tint, TextAlignmentOptions.Left);

        internal static Button Action(Transform parent, string title, float x, float y, float w, float h,
            UnityAction click, Color? tint = null)
        {
            var rect = Surface(parent, title, x, y, w, h, tint ?? Soft, 10);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<SodaHudGraphic>();
            button.targetGraphic.raycastTarget = true;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.18f,1.18f,1.18f);
            colors.pressedColor = new Color(.78f,.78f,.78f);
            colors.disabledColor = new Color(.85f,.88f,.94f,.58f);
            button.colors = colors;
            Label(rect, title, 0, 0, w-14, h-4, 14, Color.white);
            Paint(button, tint ?? Soft);
            button.onClick.AddListener(click);
            return button;
        }

        internal static void Paint(Button button, Color tint)
        {
            button.targetGraphic.color = tint == Mint ? new Color32(115,235,173,255) : tint;
            var icon = button.GetComponentInChildren<TerminalArt>(true);
            if (icon != null) icon.color = tint == Amber ? Rail : Muted;
            button.GetComponentInChildren<TMP_Text>(true).color = tint == Mint || tint == Amber ? Rail : tint == Rail ? Muted : Color.white;
        }

        internal static RectTransform ProgressBar(Transform parent,float x,float y,float width)
        {
            var track = Surface(parent,"Шкала",x,y,width,6,Soft,3);
            var fill = Surface(track,"Заповнення",0,0,width,6,Amber,3);
            fill.anchorMin = new Vector2(0,0);
            fill.anchorMax = new Vector2(1,1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            return fill;
        }

        internal static void FillProgress(RectTransform fill,float ratio,bool completed = false)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(ratio),1);
            fill.GetComponent<SodaHudGraphic>().color = completed ? Mint : Amber;
        }

        internal static void Fit(RectTransform rect, float w, float h)
        {
            var bounds = ((RectTransform)rect.parent).rect;
            rect.localScale = Vector3.one * Mathf.Min(1, bounds.width * .94f / w, bounds.height * .91f / h);
        }
    }

    public static class PrototypePanelLayout
    {
        public static RectTransform Panel(Transform parent, string title, Vector2 size)
        {
            var root = new GameObject(title, typeof(RectTransform), typeof(Image));
            var rectangle = (RectTransform)root.transform;
            rectangle.SetParent(parent, false);
            rectangle.sizeDelta = size;
            root.GetComponent<Image>().color = new Color(.035f, .075f, .11f, .98f);
            return rectangle;
        }

        public static TMP_Text Text(Transform parent, string value, Vector2 position, Vector2 size, float fontSize = 20)
        {
            var root = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var label = root.GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(parent, false);
            label.rectTransform.sizeDelta = size;
            label.rectTransform.anchoredPosition = position;
            label.font = Face();
            label.text = value;
            label.fontSize = fontSize;
            label.color = new Color(.9f, .96f, 1f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            return label;
        }

        public static Button Button(Transform parent, string title, Vector2 position, Vector2 size, UnityAction action)
        {
            RectTransform rectangle = Panel(parent, title, size);
            rectangle.anchoredPosition = position;
            rectangle.GetComponent<Image>().color = new Color(.1f, .31f, .4f);
            var button = rectangle.gameObject.AddComponent<Button>();
            button.targetGraphic = rectangle.GetComponent<Image>();
            TMP_Text label = Text(rectangle, title, Vector2.zero, size - new Vector2(12, 4), 18);
            label.alignment = TextAlignmentOptions.Center;
            button.onClick.AddListener(action);
            return button;
        }
    }
}
