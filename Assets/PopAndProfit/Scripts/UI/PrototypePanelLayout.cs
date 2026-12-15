using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PopAndProfit
{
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
