// Wickwood - the shared frame for every full-screen menu, so the Journal, Friends of Wickwood, World Map,
// Case Board and Pause all read as pages of the same felt storybook as the title screen:
//     WICKWOOD logo (top-left)  •  title plaque with leaves (top-centre)  •  chapter pill (top-right)
//     felt Close button (bottom-right)  •  key hint tag (bottom-centre)
// Everything sits inside a 1920 x 1080 "Spread" that WWFitInside scales to fit any screen shape.
// Fonts: Display (hand-lettered, as on the title screen) for headings and buttons, Poppins for reading text.
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Wickwood.EditorTools
{
    public static partial class WWUI
    {
        /// Same positions on every screen.
        public static readonly Vector2 FrameTitlePos = new Vector2(-96, 462), FrameChapterPos = new Vector2(548, 470),
            FrameHomePos = new Vector2(880, 470), FrameClosePos = new Vector2(780, -488), FrameHintPos = new Vector2(40, -488);

        static TextMeshProUGUI FrameText(Transform p, string n, string text, TMP_FontAsset f, float size, Color c, Vector2 pos, Vector2 box, float min)
        {
            var t = T(p, n, text, f, size, c, pos, box);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = min;
            t.overflowMode = TextOverflowModes.Ellipsis; return t;
        }

        /// The design area of a full-screen menu (scaled to fit by WWFitInside).
        public static RectTransform Spread(Transform screenRoot)
        {
            var f = R(screenRoot, "Spread", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            f.gameObject.AddComponent<Wickwood.WWFitInside>(); return f;
        }

        /// The fluffy WICKWOOD title on a felt plaque, as on the title screen.
        public static Image Branding(Transform f)
        {
            var brand = Img(f, "Branding", "UI_FeltPanelDark", new Vector2(0.5f, 0.5f), new Vector2(-714, 466), new Vector2(460, 118), new Color(0.86f, 0.66f, 0.5f));
            Img(brand.transform, "Title", "UI_Title", new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(380, 62));
            Img(brand.transform, "Flower", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(-214, 36), new Vector2(50, 50));
            Img(brand.transform, "Flower2", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(214, -34), new Vector2(42, 42));
            return brand;
        }

        /// Title plaque with a leaf either side and a one-line subtitle. Returns (title, subtitle).
        public static (TextMeshProUGUI title, TextMeshProUGUI sub) TitlePlaque(Transform f, string title, string subtitle, Vector2? pos = null, float width = 620)
        {
            var plaque = Img(f, "TitlePlaque", "UI_MapTag", new Vector2(0.5f, 0.5f), pos ?? FrameTitlePos, new Vector2(width, 138));
            Img(plaque.transform, "LeafL", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(-width * 0.5f + 54, 10), new Vector2(52, 52)).rectTransform.localEulerAngles = new Vector3(0, 0, 150);
            Img(plaque.transform, "LeafR", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(width * 0.5f - 54, 10), new Vector2(52, 52));
            var t = FrameText(plaque.transform, "Title", title, Display, 48, InkC, new Vector2(0, 20), new Vector2(width - 180, 62), 26);
            var s = FrameText(plaque.transform, "Subtitle", subtitle, Display, 23, PlumC, new Vector2(0, -26), new Vector2(width - 160, 36), 14);
            return (t, s);
        }

        /// "Glow One • Threadwell Green" pill with a star. Keeps itself up to date (WWChapterLabel).
        public static TextMeshProUGUI ChapterPill(Transform f, Vector2? pos = null)
        {
            var chap = Img(f, "Chapter", "UI_MapTag", new Vector2(0.5f, 0.5f), pos ?? FrameChapterPos, new Vector2(560, 96));
            Img(chap.transform, "Star", "Journal/Icon_JStar", new Vector2(0.5f, 0.5f), new Vector2(-232, 2), new Vector2(58, 58));
            var t = FrameText(chap.transform, "Text", "Glow One • Threadwell Green", Display, 30, InkC, new Vector2(30, 2), new Vector2(430, 60), 16);
            chap.gameObject.AddComponent<Wickwood.WWChapterLabel>().text = t;
            return t;
        }

        /// Felt "Close" button with a stitched X. The action may be null when the screen wires it itself.
        public static Button CloseButton(Transform f, string label, UnityAction action, Vector2? pos = null, float width = 300)
        {
            var img = Img(f, "CloseButton", "UI_FeltButton", new Vector2(0.5f, 0.5f), pos ?? FrameClosePos, new Vector2(width, 96), Color.white, true);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1f, 0.94f, 0.82f); cb.selectedColor = new Color(1f, 0.9f, 0.74f); cb.pressedColor = new Color(0.88f, 0.8f, 0.7f); cb.fadeDuration = 0.08f; b.colors = cb;
            img.gameObject.AddComponent<Wickwood.WWButtonFX>().grow = 1.05f;
            Img(img.transform, "Icon", "Journal/Icon_JClose", new Vector2(0.5f, 0.5f), new Vector2(-width * 0.5f + 50, 2), new Vector2(46, 46));
            FrameText(img.transform, "Text", label, Display, 32, InkC, new Vector2(26, 2), new Vector2(width - 120, 56), 16);
            if (action != null) UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }

        /// Small cream tag at the bottom with the keys for this screen.
        public static TextMeshProUGUI KeyHint(Transform f, string text, Vector2? pos = null, float width = 560)
        {
            var hint = Img(f, "KeyHint", "UI_MapTag", new Vector2(0.5f, 0.5f), pos ?? FrameHintPos, new Vector2(width, 70));
            return FrameText(hint.transform, "Text", text, Poppins, 21, PlumC, new Vector2(0, 2), new Vector2(width - 40, 50), 13);
        }
    }
}
