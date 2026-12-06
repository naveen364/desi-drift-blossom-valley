using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DesiDrift.UI
{
    /// <summary>
    /// Desi-pop style guide. Marigold orange, blossom pink, deep mountain
    /// blue, leaf green, gold. Truck-art pattern spec: a repeating border
    /// of alternating marigold / pink / blue diamonds and dots, 8px thick,
    /// drawn with UIStyleGuide.CreateTruckArtBorder() on panel edges.
    /// Fonts: use a bold rounded sans for headings (assign in inspector
    /// via HeadingFont) and the same family regular for body.
    /// </summary>
    public static class UIStyleGuide
    {
        public static readonly Color MarigoldOrange = new Color(0.95f, 0.62f, 0.10f);
        public static readonly Color BlossomPink = new Color(0.96f, 0.45f, 0.65f);
        public static readonly Color DeepMountainBlue = new Color(0.10f, 0.18f, 0.38f);
        public static readonly Color SkyBlue = new Color(0.35f, 0.65f, 0.95f);
        public static readonly Color LeafGreen = new Color(0.20f, 0.70f, 0.35f);
        public static readonly Color Gold = new Color(0.95f, 0.80f, 0.15f);
        public static readonly Color Cream = new Color(0.99f, 0.96f, 0.90f);
        public static readonly Color Ink = new Color(0.12f, 0.10f, 0.14f);
        public static readonly Color PanelDark = new Color(0.10f, 0.14f, 0.30f, 0.92f);
        public static readonly Color PanelLight = new Color(1f, 1f, 1f, 0.95f);

        public const float HeadingFontSize = 40f;
        public const float TitleFontSize = 32f;
        public const float BodyFontSize = 24f;
        public const float SmallFontSize = 18f;
        public const float CornerRadius = 18f;
        public const float ButtonHeight = 96f;
        public const float TruckArtBorderThickness = 8f;

        public static TMP_FontAsset HeadingFont { get; set; }
        public static TMP_FontAsset BodyFont { get; set; }

        public static void StylePrimaryButton(Button button, TextMeshProUGUI label)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            if (image != null) image.color = MarigoldOrange;
            var colours = button.colors;
            colours.normalColor = MarigoldOrange;
            colours.highlightedColor = new Color(1f, 0.72f, 0.25f);
            colours.pressedColor = new Color(0.80f, 0.50f, 0.05f);
            colours.selectedColor = MarigoldOrange;
            button.colors = colours;
            if (label != null)
            {
                label.color = Color.white;
                label.fontSize = TitleFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
            }
        }

        public static void StyleSecondaryButton(Button button, TextMeshProUGUI label)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            if (image != null) image.color = DeepMountainBlue;
            if (label != null)
            {
                label.color = Color.white;
                label.fontSize = BodyFontSize;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
            }
        }

        public static void StylePanel(Image panel, bool dark = true)
        {
            if (panel != null) panel.color = dark ? PanelDark : PanelLight;
        }

        public static void StyleHeading(TextMeshProUGUI text)
        {
            if (text == null) return;
            text.fontSize = HeadingFontSize;
            text.fontStyle = FontStyles.Bold;
            text.color = Color.white;
            if (HeadingFont != null) text.font = HeadingFont;
        }

        public static void StyleBody(TextMeshProUGUI text)
        {
            if (text == null) return;
            text.fontSize = BodyFontSize;
            text.color = Cream;
            if (BodyFont != null) text.font = BodyFont;
        }

        /// <summary>
        /// Truck-art border: a horizontal strip of alternating coloured
        /// diamonds. Call once per panel edge; pass the parent transform,
        /// the strip height and the width in pixels.
        /// </summary>
        public static GameObject CreateTruckArtBorder(Transform parent, float width, float height = TruckArtBorderThickness)
        {
            var strip = new GameObject("TruckArtBorder");
            strip.transform.SetParent(parent, false);
            var rt = strip.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.sizeDelta = new Vector2(0, height);
            rt.anchoredPosition = new Vector2(0, -height / 2f);
            var colours = new[] { MarigoldOrange, BlossomPink, DeepMountainBlue, LeafGreen, Gold };
            int count = Mathf.Max(4, (int)(width / 32f));
            for (int i = 0; i < count; i++)
            {
                var diamond = new GameObject($"Diamond_{i}");
                diamond.transform.SetParent(strip.transform, false);
                var img = diamond.AddComponent<Image>();
                img.color = colours[i % colours.Length];
                var drt = diamond.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2((float)i / count, 0);
                drt.anchorMax = new Vector2((float)(i + 1) / count, 1);
                drt.offsetMin = new Vector2(4, 2);
                drt.offsetMax = new Vector2(-4, -2);
                diamond.transform.rotation = Quaternion.Euler(0, 0, 45f);
            }
            return strip;
        }
    }
}
