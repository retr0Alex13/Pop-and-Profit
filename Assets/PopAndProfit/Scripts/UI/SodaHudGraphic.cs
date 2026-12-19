using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopAndProfit
{
    // Lightweight non-interactive HUD geometry. The reticle has no filled centre.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SodaHudGraphic : MaskableGraphic
    {
        public static readonly Color Navy = new Color32(16, 33, 56, 243);
        public static readonly Color Amber = new Color32(255, 179, 71, 255);
        public static readonly Color Mint = new Color32(133, 243, 189, 255);
        public static readonly Color Muted = new Color32(184, 201, 221, 255);
        private static TMP_FontAsset normal, bold, black;
        internal static TMP_FontAsset Face(int weight = 600)
        {
            if (normal == null)
            {
                normal = TMP_FontAsset.CreateFontAsset("Segoe UI", "Semibold");
                if (normal == null) normal = TMP_Settings.defaultFontAsset;
                bold = TMP_FontAsset.CreateFontAsset("Segoe UI","Bold");
                if (bold == null) bold = normal;
                black = TMP_FontAsset.CreateFontAsset("Segoe UI","Black");
                if (black == null) black = bold;
                foreach (var font in new[] {normal,bold,black})
                    if (font != TMP_Settings.defaultFontAsset)
                        font.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            }
            return weight >= 800 ? black : weight >= 700 ? bold : normal;
        }

        private float radius;
        private float progress = -1f;

        public static void Place(RectTransform rect, float ax, float ay, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(ax, ay);
            rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
        }

        public static SodaHudGraphic Plate(Transform parent, string title, float x, float y, float w, float h,
            Color tint, float corners = 12, float ax = .5f, float ay = .5f)
        {
            var plate = new GameObject(title, typeof(RectTransform), typeof(SodaHudGraphic)).GetComponent<SodaHudGraphic>();
            plate.transform.SetParent(parent, false);
            Place(plate.rectTransform, ax, ay, x, y, w, h);
            plate.color = tint;
            plate.raycastTarget = false;
            plate.radius = corners;
            return plate;
        }

        public static void Restyle(RectTransform panel, float ax, float ay, float x, float y, float w, float h)
        {
            Place(panel, ax, ay, x, y, w, h);
            foreach (var effect in panel.GetComponents<BaseMeshEffect>()) effect.enabled = false;
            if (panel.TryGetComponent(out Image image)) image.enabled = false;
            var backing = Plate(panel, "Surface", 0, 0, w, h, Navy);
            backing.transform.SetAsFirstSibling();
        }

        public static TMP_Text Style(TMP_Text label, float x, float y, float w, float h, int size,
            Color tint, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            Place(label.rectTransform, .5f, .5f, x, y, w, h);
            label.color = tint;
            label.alignment = alignment;
            label.font = Face(size>=24 ? 800 : size>=17 ? 700 : 600);
            label.fontStyle = FontStyles.Normal;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Max(9, size - 5);
            label.enableAutoSizing = true;
            label.raycastTarget = false;
            return label;
        }

        public static TMP_Text Label(Transform parent, string text, float x, float y, float w, float h,
            int size, Color tint, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            return Style(PrototypePanelLayout.Text(parent, text, Vector2.zero, Vector2.zero), x, y, w, h, size, tint, alignment);
        }

        public static TerminalArt Icon(Transform parent, TerminalArt.Design design, float x, float size)
        {
            var icon = new GameObject(design.ToString(), typeof(RectTransform), typeof(TerminalArt)).GetComponent<TerminalArt>();
            icon.transform.SetParent(parent, false);
            Place(icon.rectTransform, .5f, .5f, x, 0, 180, 180);
            icon.transform.localScale = Vector3.one * (size / 180f);
            icon.design = design;
            if (design == TerminalArt.Design.Cash) icon.color = Mint;
            icon.raycastTarget = false;
            return icon;
        }
        public void SetProgress(float fraction)
        {
            progress = Mathf.Clamp01(fraction);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var half = rectTransform.rect.size * .5f;
            if (progress >= 0)
            {
                Arc(mesh, half.x, 1, new Color32(10, 22, 40, 202));
                Arc(mesh, half.x, progress, color);
                return;
            }
            float r = Mathf.Min(radius, Mathf.Min(half.x, half.y));
            Vector2 origin = rectTransform.rect.center;
            mesh.AddVert(origin, color, Vector2.zero);
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2((corner == 0 || corner == 3 ? 1 : -1) * (half.x - r),
                    (corner < 2 ? 1 : -1) * (half.y - r));
                for (int j = 0; j <= 8; j++)
                {
                    float a = (corner + j / 8f) * Mathf.PI * .5f;
                    mesh.AddVert(origin + center + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), color, Vector2.zero);
                    int i = mesh.currentVertCount - 1;
                    if (i > 1) mesh.AddTriangle(0, i, i - 1);
                }
            }
            mesh.AddTriangle(0, 1, mesh.currentVertCount - 1);
        }

        private static void Arc(VertexHelper mesh, float outer, float fraction, Color tint)
        {
            int steps = Mathf.CeilToInt(96 * fraction);
            if (steps == 0) return;
            for (int i = 0; i <= steps; i++)
            {
                float a = 2 * Mathf.PI * fraction * i / steps;
                var unit = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                int n = mesh.currentVertCount;
                mesh.AddVert(unit * outer, tint, Vector2.zero);
                mesh.AddVert(unit * (outer - 4), tint, Vector2.zero);
                if (i == 0) continue;
                mesh.AddTriangle(n - 2, n, n - 1);
                mesh.AddTriangle(n, n + 1, n - 1);
            }
        }
    }
}
