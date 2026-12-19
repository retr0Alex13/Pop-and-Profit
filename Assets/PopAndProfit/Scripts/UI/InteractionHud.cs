using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class InteractionHud : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject promptContainer;
        private TMP_Text key;
        private RectTransform surface;
        private string last;
        private void Awake()
        {
            SodaHudGraphic.Restyle((RectTransform)promptContainer.transform, .5f, .5f, 0, -62, 408, 44);
            surface = (RectTransform)promptContainer.transform.GetChild(0);
            var badge = SodaHudGraphic.Plate(promptContainer.transform,"Key",0,0,32,29,Color.white,6);
            key = SodaHudGraphic.Label(badge.transform,"",0,0,29,26,15,SodaHudGraphic.Navy);
            SodaHudGraphic.Style(prompt, 0, 0, 386, 40, 17, Color.white);
        }

        private void LateUpdate()
        {
            string text = interaction.Prompt ?? "";
            if (last == text) return;
            last = text;
            promptContainer.SetActive(text.Length > 0);
            if (text.Length == 0) return;
            int split = text.StartsWith("[") ? text.IndexOf(']') : -1;
            key.transform.parent.gameObject.SetActive(split > 0);
            key.text = split > 0 ? text.Substring(1,split-1) : "";
            prompt.text = text.Substring(split+1).Trim();
            float width = Mathf.Clamp(prompt.GetPreferredValues(prompt.text,1000,40).x+8,70,480);
            float offset = split > 0 ? 44 : 0;
            surface.sizeDelta = new Vector2(width+offset+28,46);
            prompt.rectTransform.sizeDelta = new Vector2(width,40);
            prompt.rectTransform.anchoredPosition = new Vector2(offset/2,0);
            ((RectTransform)key.transform.parent).anchoredPosition = new Vector2(-width/2-4,0);
        }
    }
}
